using Jellyfin.Plugin.JellySurf.Configuration;

namespace Jellyfin.Plugin.JellySurf.Api.Models;

/// <summary>
/// Request payload for picking or playing a random channel-surf item.
/// </summary>
public sealed class SurfRequest
{
    public SurfMediaType? MediaType { get; init; }

    public string? WatchFilter { get; init; }

    public bool? UnwatchedOnly { get; init; }

    public string[]? LibraryIds { get; init; }

    public string[]? Genres { get; init; }

    public string? TargetSessionId { get; init; }
}

/// <summary>
/// Selected media item and start position metadata.
/// </summary>
public sealed class SurfPickResponse
{
    public required Guid ItemId { get; init; }

    public required string Title { get; init; }

    public required string MediaType { get; init; }

    public string? SeriesName { get; init; }

    public int? SeasonNumber { get; init; }

    public int? EpisodeNumber { get; init; }

    public int? ProductionYear { get; init; }

    public long RunTimeTicks { get; init; }

    public long StartPositionTicks { get; init; }

    public double PercentOfRuntime { get; init; }

    public required string StartOffsetFormatted { get; init; }

    public required string RuntimeFormatted { get; init; }
}

/// <summary>
/// Response returned after initiating playback on a target session.
/// </summary>
public sealed class SurfPlayResponse
{
    public required SurfPickResponse Pick { get; init; }

    public required string SessionId { get; init; }

    public string? DeviceName { get; init; }

    public string? ClientName { get; init; }
}

/// <summary>
/// Controllable playback session summary.
/// </summary>
public sealed class SurfSessionDto
{
    public required string Id { get; init; }

    public required string DeviceId { get; init; }

    public required string DeviceName { get; init; }

    public required string Client { get; init; }

    public string? UserName { get; init; }

    public bool IsSameUser { get; init; }
}

/// <summary>
/// Library folder summary available to the requesting user.
/// </summary>
public sealed class SurfLibraryDto
{
    public required Guid Id { get; init; }

    public required string Name { get; init; }

    public string? CollectionType { get; init; }
}

/// <summary>
/// Effective defaults and available libraries for the JellySurf UI.
/// </summary>
public sealed class SurfOptionsResponse
{
    public SurfMediaType DefaultMediaType { get; init; }

    public string DefaultWatchFilter { get; init; } = "All";

    public bool UnwatchedOnlyByDefault { get; init; }

    public double MinStartPercent { get; init; }

    public double MaxStartPercent { get; init; }

    public double BiasExponent { get; init; }

    public int MinRemainingMinutesMovies { get; init; }

    public int MinRemainingMinutesEpisodes { get; init; }

    public required IReadOnlyList<SurfLibraryDto> Libraries { get; init; }

    public required IReadOnlyList<string> IncludedLibraryIds { get; init; }

    public required IReadOnlyList<string> IncludedGenres { get; init; }
}
