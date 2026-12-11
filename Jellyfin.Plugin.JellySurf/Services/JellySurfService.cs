using System.Collections.Concurrent;
using Jellyfin.Data;
using Jellyfin.Data.Enums;
using Jellyfin.Database.Implementations.Entities;
using Jellyfin.Database.Implementations.Enums;
using Jellyfin.Plugin.JellySurf.Api.Models;
using Jellyfin.Plugin.JellySurf.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Session;
using MediaBrowser.Model.Session;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.JellySurf.Services;

/// <summary>
/// Core service for querying media candidates, tracking per-user surf history,
/// selecting start-biased playback positions, and dispatching play commands.
/// </summary>
public class JellySurfService
{
    private readonly ILibraryManager _libraryManager;
    private readonly IUserManager _userManager;
    private readonly ISessionManager _sessionManager;
    private readonly StartTimeCalculator _startTimeCalculator;
    private readonly ILogger<JellySurfService> _logger;
    private readonly ConcurrentDictionary<Guid, UserHistoryBuffer> _recentHistory = new();

    public JellySurfService(
        ILibraryManager libraryManager,
        IUserManager userManager,
        ISessionManager sessionManager,
        StartTimeCalculator startTimeCalculator,
        ILogger<JellySurfService> logger)
    {
        _libraryManager = libraryManager;
        _userManager = userManager;
        _sessionManager = sessionManager;
        _startTimeCalculator = startTimeCalculator;
        _logger = logger;
    }

    public SurfOptionsResponse GetOptions(Guid userId)
    {
        var config = GetConfig();
        var user = _userManager.GetUserById(userId);
        var libraries = new List<SurfLibraryDto>();

        if (user is not null)
        {
            var rootChildren = _libraryManager.GetUserRootFolder()
                .GetChildren(user, true)
                .OfType<CollectionFolder>();

            foreach (var folder in rootChildren)
            {
                var collectionType = folder.CollectionType?.ToString()?.ToLowerInvariant();
                if (collectionType is not ("movies" or "tvshows" or "mixed" or null))
                {
                    continue;
                }

                libraries.Add(new SurfLibraryDto
                {
                    Id = folder.Id,
                    Name = folder.Name,
                    CollectionType = collectionType
                });
            }
        }

        var effectiveDefaultWatchFilter = ResolveDefaultWatchFilter(config);

        return new SurfOptionsResponse
        {
            DefaultMediaType = config.DefaultMediaType,
            DefaultWatchFilter = effectiveDefaultWatchFilter.ToString(),
            UnwatchedOnlyByDefault = effectiveDefaultWatchFilter == WatchStatusFilter.Unwatched || config.UnwatchedOnlyByDefault,
            MinStartPercent = config.MinStartPercent,
            MaxStartPercent = config.MaxStartPercent,
            BiasExponent = config.BiasExponent,
            MinRemainingMinutesMovies = config.MinRemainingMinutesMovies,
            MinRemainingMinutesEpisodes = config.MinRemainingMinutesEpisodes,
            Libraries = libraries.OrderBy(l => l.Name, StringComparer.OrdinalIgnoreCase).ToList(),
            IncludedLibraryIds = config.IncludedLibraryIds ?? Array.Empty<string>(),
            IncludedGenres = config.IncludedGenres ?? Array.Empty<string>()
        };
    }

    public IReadOnlyList<SurfSessionDto> GetControllableSessions(Guid userId)
    {
        var user = _userManager.GetUserById(userId);
        if (user is null)
        {
            return Array.Empty<SurfSessionDto>();
        }

        var canControlOthers = user.HasPermission(PermissionKind.EnableRemoteControlOfOtherUsers);

        return _sessionManager.Sessions
            .Where(s => s.SupportsRemoteControl && IsSessionControllableByUser(s, userId, canControlOthers))
            .OrderByDescending(s => s.UserId == userId)
            .ThenBy(s => s.DeviceName, StringComparer.OrdinalIgnoreCase)
            .Select(s => new SurfSessionDto
            {
                Id = s.Id,
                DeviceId = s.DeviceId ?? string.Empty,
                DeviceName = string.IsNullOrWhiteSpace(s.DeviceName) ? s.Client ?? "Unknown Device" : s.DeviceName,
                Client = s.Client ?? string.Empty,
                UserName = s.UserName,
                IsSameUser = s.UserId == userId || (s.AdditionalUsers?.Any(u => u.UserId == userId) ?? false)
            })
            .ToList();
    }

    public SurfPickResponse? PickRandom(Guid userId, SurfRequest? request)
    {
        var user = _userManager.GetUserById(userId);
        if (user is null)
        {
            _logger.LogWarning("JellySurf PickRandom called for unknown user {UserId}", userId);
            return null;
        }

        var config = GetConfig();
        var mediaType = request?.MediaType ?? config.DefaultMediaType;
        var watchFilter = ResolveWatchFilter(request, config);
        bool? isPlayed = watchFilter switch
        {
            WatchStatusFilter.Unwatched => false,
            WatchStatusFilter.Watched => true,
            _ => null
        };

        var rawLibraries = request?.LibraryIds is { Length: > 0 }
            ? request.LibraryIds
            : config.IncludedLibraryIds;
        var ancestorIds = ParseGuidArray(rawLibraries);

        var rawGenres = request?.Genres is { Length: > 0 }
            ? request.Genres
            : config.IncludedGenres;
        var genres = (rawGenres ?? Array.Empty<string>())
            .Select(g => g?.Trim())
            .Where(g => !string.IsNullOrWhiteSpace(g))
            .Select(g => g!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var includeTypes = mediaType switch
        {
            SurfMediaType.Movies => new[] { BaseItemKind.Movie },
            SurfMediaType.Episodes => new[] { BaseItemKind.Episode },
            _ => new[] { BaseItemKind.Movie, BaseItemKind.Episode }
        };

        var query = new InternalItemsQuery
        {
            User = user,
            IncludeItemTypes = includeTypes,
            Recursive = true,
            IsVirtualItem = false,
            MediaTypes = [MediaType.Video],
            IsPlayed = isPlayed,
            AncestorIds = ancestorIds.Length > 0 ? ancestorIds : Array.Empty<Guid>(),
            Genres = genres.Length > 0 ? genres : Array.Empty<string>()
        };

        var items = _libraryManager.GetItemList(query);
        var candidates = items
            .Where(item => item.RunTimeTicks is > 0)
            .ToList();

        if (candidates.Count == 0)
        {
            _logger.LogInformation(
                "JellySurf found no matching playable items for user {UserId} (MediaType={MediaType}, WatchFilter={WatchFilter})",
                userId,
                mediaType,
                watchFilter);
            return null;
        }

        var historySize = Math.Max(0, config.RecentHistorySize);
        var history = _recentHistory.GetOrAdd(userId, _ => new UserHistoryBuffer());

        List<BaseItem> pool;
        if (historySize > 0)
        {
            var recentSet = history.Snapshot();
            pool = candidates.Where(c => !recentSet.Contains(c.Id)).ToList();
            if (pool.Count == 0)
            {
                // All candidates were recently picked; fall back to full set (avoiding immediate repeat if possible).
                var lastId = history.LastId;
                pool = candidates.Count > 1 && lastId.HasValue
                    ? candidates.Where(c => c.Id != lastId.Value).ToList()
                    : candidates;
            }
        }
        else
        {
            pool = candidates;
        }

        var chosen = pool[Random.Shared.Next(pool.Count)];
        if (historySize > 0)
        {
            history.Record(chosen.Id, historySize);
        }

        var runTimeTicks = chosen.RunTimeTicks ?? 0;
        var isEpisode = chosen is Episode;
        var minRemainingMinutes = isEpisode
            ? config.MinRemainingMinutesEpisodes
            : config.MinRemainingMinutesMovies;

        var startResult = _startTimeCalculator.Calculate(
            runTimeTicks,
            new StartTimeOptions(
                config.MinStartPercent,
                config.MaxStartPercent,
                config.BiasExponent,
                minRemainingMinutes));

        var episode = chosen as Episode;
        var runtimeSpan = TimeSpan.FromTicks(runTimeTicks);

        return new SurfPickResponse
        {
            ItemId = chosen.Id,
            Title = chosen.Name,
            MediaType = isEpisode ? "Episode" : "Movie",
            SeriesName = episode?.SeriesName,
            SeasonNumber = episode?.ParentIndexNumber,
            EpisodeNumber = episode?.IndexNumber,
            ProductionYear = chosen.ProductionYear,
            RunTimeTicks = runTimeTicks,
            StartPositionTicks = startResult.StartPositionTicks,
            PercentOfRuntime = startResult.PercentOfRuntime,
            StartOffsetFormatted = FormatTimeSpan(startResult.StartOffset),
            RuntimeFormatted = FormatTimeSpan(runtimeSpan)
        };
    }

    public async Task<(SurfPlayResponse? Response, string? ErrorReason)> PlayRandomAsync(
        Guid userId,
        string? callerSessionId,
        SurfRequest? request,
        CancellationToken ct)
    {
        var user = _userManager.GetUserById(userId);
        if (user is null)
        {
            return (null, "User not found.");
        }

        var canControlOthers = user.HasPermission(PermissionKind.EnableRemoteControlOfOtherUsers);
        var targetSession = ResolveTargetSession(userId, callerSessionId, request?.TargetSessionId, canControlOthers);
        if (targetSession is null)
        {
            return (null, "No active controllable playback session was found.");
        }

        var pick = PickRandom(userId, request);
        if (pick is null)
        {
            return (null, "No matching movies or episodes were found for the selected filters.");
        }

        var controllingSessionId = string.IsNullOrWhiteSpace(callerSessionId)
            ? targetSession.Id
            : callerSessionId;

        var playRequest = new PlayRequest
        {
            PlayCommand = PlayCommand.PlayNow,
            ItemIds = [pick.ItemId],
            StartPositionTicks = pick.StartPositionTicks,
            ControllingUserId = userId
        };

        await _sessionManager.SendPlayCommand(controllingSessionId, targetSession.Id, playRequest, ct)
            .ConfigureAwait(false);

        _logger.LogInformation(
            "JellySurf started {MediaType} '{Title}' ({ItemId}) at {Offset} ({Percent}%) on session {SessionId} for user {UserId}",
            pick.MediaType,
            pick.Title,
            pick.ItemId,
            pick.StartOffsetFormatted,
            pick.PercentOfRuntime,
            targetSession.Id,
            userId);

        var response = new SurfPlayResponse
        {
            Pick = pick,
            SessionId = targetSession.Id,
            DeviceName = targetSession.DeviceName,
            ClientName = targetSession.Client
        };

        return (response, null);
    }

    public string? ResolveSessionIdByDeviceOrToken(Guid userId, string? deviceId)
    {
        if (string.IsNullOrWhiteSpace(deviceId))
        {
            return null;
        }

        return _sessionManager.Sessions
            .FirstOrDefault(s =>
                string.Equals(s.DeviceId, deviceId, StringComparison.OrdinalIgnoreCase)
                && (s.UserId == userId || s.UserId == Guid.Empty || (s.AdditionalUsers?.Any(u => u.UserId == userId) ?? false)))
            ?.Id;
    }

    private SessionInfo? ResolveTargetSession(
        Guid userId,
        string? callerSessionId,
        string? requestedTargetSessionId,
        bool canControlOthers)
    {
        var controllable = _sessionManager.Sessions
            .Where(s => s.SupportsRemoteControl && IsSessionControllableByUser(s, userId, canControlOthers))
            .ToList();

        if (!string.IsNullOrWhiteSpace(requestedTargetSessionId))
        {
            return controllable.FirstOrDefault(s =>
                string.Equals(s.Id, requestedTargetSessionId, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(callerSessionId))
        {
            var callerMatch = controllable.FirstOrDefault(s =>
                string.Equals(s.Id, callerSessionId, StringComparison.OrdinalIgnoreCase));
            if (callerMatch is not null)
            {
                return callerMatch;
            }
        }

        return controllable.FirstOrDefault(s => s.UserId == userId)
            ?? controllable.FirstOrDefault();
    }

    private static bool IsSessionControllableByUser(SessionInfo session, Guid userId, bool canControlOthers)
    {
        if (canControlOthers || session.UserId == Guid.Empty)
        {
            return true;
        }

        return session.UserId == userId
            || (session.AdditionalUsers?.Any(u => u.UserId == userId) ?? false);
    }

    private static Guid[] ParseGuidArray(string[]? rawIds)
    {
        if (rawIds is null || rawIds.Length == 0)
        {
            return Array.Empty<Guid>();
        }

        var list = new List<Guid>(rawIds.Length);
        foreach (var raw in rawIds)
        {
            if (Guid.TryParse(raw?.Trim(), out var parsed) && parsed != Guid.Empty)
            {
                list.Add(parsed);
            }
        }

        return list.ToArray();
    }

    private static PluginConfiguration GetConfig()
    {
        return Plugin.Instance?.Configuration ?? new PluginConfiguration();
    }

    private static WatchStatusFilter ResolveDefaultWatchFilter(PluginConfiguration config)
    {
        if (config.DefaultWatchFilter == WatchStatusFilter.All && config.UnwatchedOnlyByDefault)
        {
            return WatchStatusFilter.Unwatched;
        }

        return config.DefaultWatchFilter;
    }

    private static WatchStatusFilter ResolveWatchFilter(SurfRequest? request, PluginConfiguration config)
    {
        if (!string.IsNullOrWhiteSpace(request?.WatchFilter)
            && Enum.TryParse<WatchStatusFilter>(request.WatchFilter.Trim(), ignoreCase: true, out var parsed)
            && Enum.IsDefined(parsed))
        {
            return parsed;
        }

        if (request?.UnwatchedOnly == true)
        {
            return WatchStatusFilter.Unwatched;
        }

        if (request?.UnwatchedOnly == false)
        {
            return WatchStatusFilter.All;
        }

        return ResolveDefaultWatchFilter(config);
    }

    private static string FormatTimeSpan(TimeSpan span)
    {
        if (span.TotalHours >= 1.0)
        {
            return $"{(int)span.TotalHours}:{span.Minutes:D2}:{span.Seconds:D2}";
        }

        return $"{span.Minutes:D2}:{span.Seconds:D2}";
    }

    private sealed class UserHistoryBuffer
    {
        private readonly object _gate = new();
        private readonly Queue<Guid> _queue = new();
        private readonly HashSet<Guid> _set = new();

        public Guid? LastId
        {
            get
            {
                lock (_gate)
                {
                    return _lastId;
                }
            }
        }

        private Guid? _lastId;

        public HashSet<Guid> Snapshot()
        {
            lock (_gate)
            {
                return new HashSet<Guid>(_set);
            }
        }

        public void Record(Guid itemId, int maxSize)
        {
            lock (_gate)
            {
                _lastId = itemId;

                if (maxSize <= 0)
                {
                    _queue.Clear();
                    _set.Clear();
                    return;
                }

                if (_set.Add(itemId))
                {
                    _queue.Enqueue(itemId);
                }

                while (_queue.Count > maxSize)
                {
                    var removed = _queue.Dequeue();
                    _set.Remove(removed);
                }
            }
        }
    }
}
