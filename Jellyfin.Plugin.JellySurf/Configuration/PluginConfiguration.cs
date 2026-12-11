using System.Text.Json.Serialization;
using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.JellySurf.Configuration;

/// <summary>
/// Media categories supported when channel surfing.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SurfMediaType
{
    Movies,
    Episodes,
    Both
}

/// <summary>
/// Watch status filter options for channel surfing.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum WatchStatusFilter
{
    All,
    Unwatched,
    Watched
}

/// <summary>
/// Configuration settings for the JellySurf plugin.
/// </summary>
public class PluginConfiguration : BasePluginConfiguration
{
    public SurfMediaType DefaultMediaType { get; set; } = SurfMediaType.Movies;

    public WatchStatusFilter DefaultWatchFilter { get; set; } = WatchStatusFilter.All;

    public double MinStartPercent { get; set; } = 0.0;

    public double MaxStartPercent { get; set; } = 75.0;

    public double BiasExponent { get; set; } = 2.2;

    public int MinRemainingMinutesMovies { get; set; } = 15;

    public int MinRemainingMinutesEpisodes { get; set; } = 5;

    public bool UnwatchedOnlyByDefault { get; set; } = false;

    public int RecentHistorySize { get; set; } = 15;

    public string[] IncludedLibraryIds { get; set; } = Array.Empty<string>();

    public string[] IncludedGenres { get; set; } = Array.Empty<string>();

    public string[] ChannelPresetOrder { get; set; } =
    [
        "movies-watched",
        "movies-all",
        "movies-unwatched",
        "episodes-all",
        "both-all",
        "movies-comedy",
        "movies-action",
        "movies-scifi",
        "movies-horror",
        "movies-thriller",
        "movies-drama"
    ];

    public string[] HiddenChannelPresets { get; set; } = Array.Empty<string>();
}
