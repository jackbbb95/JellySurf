using System.Collections.Concurrent;
using Jellyfin.Plugin.JellySurf.Api.Models;
using Jellyfin.Plugin.JellySurf.Services;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Session;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.JellySurf.Channel;

/// <summary>
/// Listens for playback of JellySurf trigger items and immediately redirects the session to a random surf pick.
/// </summary>
public class JellySurfTriggerListener : IHostedService
{
    private static readonly TimeSpan DebounceWindow = TimeSpan.FromSeconds(3);

    private readonly ISessionManager _sessionManager;
    private readonly JellySurfService _surfService;
    private readonly TriggerMediaProvider _triggerMediaProvider;
    private readonly ILogger<JellySurfTriggerListener> _logger;
    private readonly ConcurrentDictionary<string, DateTimeOffset> _lastTriggerBySession = new();

    public JellySurfTriggerListener(
        ISessionManager sessionManager,
        JellySurfService surfService,
        TriggerMediaProvider triggerMediaProvider,
        ILogger<JellySurfTriggerListener> logger)
    {
        _sessionManager = sessionManager;
        _surfService = surfService;
        _triggerMediaProvider = triggerMediaProvider;
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            _triggerMediaProvider.GetTriggerFilePath();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to pre-extract JellySurf trigger.mp4 during startup");
        }

        _sessionManager.PlaybackStart += OnPlaybackStart;
        _logger.LogInformation("JellySurfTriggerListener started and subscribed to PlaybackStart.");
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _sessionManager.PlaybackStart -= OnPlaybackStart;
        return Task.CompletedTask;
    }

    private void OnPlaybackStart(object? sender, PlaybackProgressEventArgs e)
    {
        if (e.Session is null)
        {
            return;
        }

        var preset = JellySurfPresets.MatchPlayback(
            e.MediaSourceId,
            e.Item?.ExternalId,
            e.Item?.Name,
            e.Item?.Path);

        if (preset is null)
        {
            return;
        }

        var sessionId = e.Session.Id;
        var now = DateTimeOffset.UtcNow;
        if (_lastTriggerBySession.TryGetValue(sessionId, out var lastTriggered)
            && (now - lastTriggered) < DebounceWindow)
        {
            _logger.LogDebug("Ignoring duplicate JellySurf trigger for session {SessionId}", sessionId);
            return;
        }

        _lastTriggerBySession[sessionId] = now;

        var userId = e.Session.UserId != Guid.Empty
            ? e.Session.UserId
            : (e.Users?.FirstOrDefault()?.Id ?? Guid.Empty);

        if (userId == Guid.Empty)
        {
            _logger.LogWarning(
                "JellySurf trigger '{Preset}' on session {SessionId} had no associated user ID",
                preset.Name,
                sessionId);
            return;
        }

        var deviceName = string.IsNullOrWhiteSpace(e.Session.DeviceName)
            ? e.Session.Client ?? sessionId
            : e.Session.DeviceName;

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(250).ConfigureAwait(false);

                var request = new SurfRequest
                {
                    MediaType = preset.MediaType,
                    WatchFilter = preset.WatchFilter.ToString(),
                    Genres = preset.GenreFilter.ToArray(),
                    TargetSessionId = sessionId
                };

                var (response, errorReason) = await _surfService
                    .PlayRandomAsync(userId, sessionId, request, CancellationToken.None)
                    .ConfigureAwait(false);

                if (response is null)
                {
                    _logger.LogWarning(
                        "JellySurf trigger '{Preset}' failed on {DeviceName} ({SessionId}): {Reason}",
                        preset.Name,
                        deviceName,
                        sessionId,
                        errorReason);
                    return;
                }

                _logger.LogInformation(
                    "JellySurf trigger '{Preset}' on {DeviceName}: playing '{Title}' at {Offset} ({Percent}%)",
                    preset.Name,
                    deviceName,
                    response.Pick.Title,
                    response.Pick.StartOffsetFormatted,
                    response.Pick.PercentOfRuntime);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Unexpected error handling JellySurf trigger '{Preset}' on session {SessionId}",
                    preset.Name,
                    sessionId);
            }
        });
    }
}
