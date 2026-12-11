using System.Text.RegularExpressions;
using Jellyfin.Plugin.JellySurf.Configuration;

namespace Jellyfin.Plugin.JellySurf.Channel;

/// <summary>
/// Definition of a selectable JellySurf preset exposed through Jellyfin's native channel UI.
/// </summary>
public sealed record JellySurfPreset(
    string Key,
    string ItemId,
    string MediaSourceId,
    string Name,
    SurfMediaType MediaType,
    WatchStatusFilter WatchFilter,
    string Overview,
    IReadOnlyList<string>? Genres = null)
{
    public IReadOnlyList<string> GenreFilter => Genres ?? Array.Empty<string>();
}

/// <summary>
/// Built-in JellySurf presets for Google TV / Android TV and other native Jellyfin clients.
/// </summary>
public static partial class JellySurfPresets
{
    public static IReadOnlyList<JellySurfPreset> All { get; } =
    [
        new(
            Key: "movies-watched",
            ItemId: "jellysurf:v3:movies-watched",
            MediaSourceId: "jellysurf-src:movies-watched",
            Name: "Surf Watched Movie",
            MediaType: SurfMediaType.Movies,
            WatchFilter: WatchStatusFilter.Watched,
            Overview: "Jump into a random movie you've already watched (comfort rewatch)."),
        new(
            Key: "movies-all",
            ItemId: "jellysurf:v3:movies-all",
            MediaSourceId: "jellysurf-src:movies-all",
            Name: "Surf Random Movie",
            MediaType: SurfMediaType.Movies,
            WatchFilter: WatchStatusFilter.All,
            Overview: "Jump into a random movie from your library at a start-biased timestamp."),
        new(
            Key: "movies-unwatched",
            ItemId: "jellysurf:v3:movies-unwatched",
            MediaSourceId: "jellysurf-src:movies-unwatched",
            Name: "Surf Unwatched Movie",
            MediaType: SurfMediaType.Movies,
            WatchFilter: WatchStatusFilter.Unwatched,
            Overview: "Jump into a random unwatched movie from your library."),
        new(
            Key: "episodes-all",
            ItemId: "jellysurf:v3:episodes-all",
            MediaSourceId: "jellysurf-src:episodes-all",
            Name: "Surf Random Episode",
            MediaType: SurfMediaType.Episodes,
            WatchFilter: WatchStatusFilter.All,
            Overview: "Jump into a random TV episode at a start-biased timestamp."),
        new(
            Key: "both-all",
            ItemId: "jellysurf:v3:both-all",
            MediaSourceId: "jellysurf-src:both-all",
            Name: "Surf Anything",
            MediaType: SurfMediaType.Both,
            WatchFilter: WatchStatusFilter.All,
            Overview: "Jump into any random movie or TV episode from your library."),
        new(
            Key: "movies-comedy",
            ItemId: "jellysurf:v3:movies-comedy",
            MediaSourceId: "jellysurf-src:movies-comedy",
            Name: "Surf Comedy",
            MediaType: SurfMediaType.Movies,
            WatchFilter: WatchStatusFilter.All,
            Overview: "Jump into a random comedy from your movie library.",
            Genres: ["Comedy"]),
        new(
            Key: "movies-action",
            ItemId: "jellysurf:v3:movies-action",
            MediaSourceId: "jellysurf-src:movies-action",
            Name: "Surf Action",
            MediaType: SurfMediaType.Movies,
            WatchFilter: WatchStatusFilter.All,
            Overview: "Jump into a random action movie from your library.",
            Genres: ["Action"]),
        new(
            Key: "movies-scifi",
            ItemId: "jellysurf:v3:movies-scifi",
            MediaSourceId: "jellysurf-src:movies-scifi",
            Name: "Surf Sci-Fi",
            MediaType: SurfMediaType.Movies,
            WatchFilter: WatchStatusFilter.All,
            Overview: "Jump into a random sci-fi movie from your library.",
            Genres: ["Science Fiction", "Sci-Fi"]),
        new(
            Key: "movies-horror",
            ItemId: "jellysurf:v3:movies-horror",
            MediaSourceId: "jellysurf-src:movies-horror",
            Name: "Surf Horror",
            MediaType: SurfMediaType.Movies,
            WatchFilter: WatchStatusFilter.All,
            Overview: "Jump into a random horror movie from your library.",
            Genres: ["Horror"]),
        new(
            Key: "movies-thriller",
            ItemId: "jellysurf:v3:movies-thriller",
            MediaSourceId: "jellysurf-src:movies-thriller",
            Name: "Surf Thriller",
            MediaType: SurfMediaType.Movies,
            WatchFilter: WatchStatusFilter.All,
            Overview: "Jump into a random thriller from your library.",
            Genres: ["Thriller"]),
        new(
            Key: "movies-drama",
            ItemId: "jellysurf:v3:movies-drama",
            MediaSourceId: "jellysurf-src:movies-drama",
            Name: "Surf Drama",
            MediaType: SurfMediaType.Movies,
            WatchFilter: WatchStatusFilter.All,
            Overview: "Jump into a random drama from your library.",
            Genres: ["Drama"])
    ];

    public static IReadOnlyList<JellySurfPreset> GetOrdered(
        IEnumerable<string>? configuredOrder,
        IEnumerable<string>? hiddenKeys = null)
    {
        var hidden = new HashSet<string>(
            (hiddenKeys ?? Array.Empty<string>())
                .Where(key => !string.IsNullOrWhiteSpace(key))
                .Select(key => key.Trim()),
            StringComparer.OrdinalIgnoreCase);

        var visible = All.Where(preset => !hidden.Contains(preset.Key)).ToList();

        if (configuredOrder is null)
        {
            return visible;
        }

        var ordered = new List<JellySurfPreset>(visible.Count);
        var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var rawKey in configuredOrder)
        {
            if (string.IsNullOrWhiteSpace(rawKey))
            {
                continue;
            }

            var preset = visible.FirstOrDefault(p => string.Equals(p.Key, rawKey.Trim(), StringComparison.OrdinalIgnoreCase));
            if (preset is not null && seenKeys.Add(preset.Key))
            {
                ordered.Add(preset);
            }
        }

        foreach (var preset in visible)
        {
            if (seenKeys.Add(preset.Key))
            {
                ordered.Add(preset);
            }
        }

        return ordered;
    }

    public static JellySurfPreset? FindByItemId(string? itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
        {
            return null;
        }

        return All.FirstOrDefault(p =>
            string.Equals(p.ItemId, itemId, StringComparison.OrdinalIgnoreCase)
            || string.Equals($"jellysurf:v2:{p.Key}", itemId, StringComparison.OrdinalIgnoreCase)
            || string.Equals($"jellysurf:{p.Key}", itemId, StringComparison.OrdinalIgnoreCase));
    }

    public static JellySurfPreset? FindByMediaSourceId(string? mediaSourceId)
    {
        if (string.IsNullOrWhiteSpace(mediaSourceId))
        {
            return null;
        }

        return All.FirstOrDefault(p => string.Equals(p.MediaSourceId, mediaSourceId, StringComparison.OrdinalIgnoreCase));
    }

    public static JellySurfPreset? MatchPlayback(
        string? mediaSourceId,
        string? externalId,
        string? itemName,
        string? itemPath)
    {
        var byMediaSource = FindByMediaSourceId(mediaSourceId);
        if (byMediaSource is not null)
        {
            return byMediaSource;
        }

        var byExternalId = FindByItemId(externalId);
        if (byExternalId is not null)
        {
            return byExternalId;
        }

        if (!string.IsNullOrWhiteSpace(itemName)
            && !string.IsNullOrWhiteSpace(itemPath)
            && itemPath.EndsWith("trigger.mp4", StringComparison.OrdinalIgnoreCase))
        {
            var normalizedName = ChannelNumberPrefixRegex().Replace(itemName.Trim(), string.Empty);
            return All.FirstOrDefault(p =>
                string.Equals(p.Name, itemName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(p.Name, normalizedName, StringComparison.OrdinalIgnoreCase));
        }

        return null;
    }

    [GeneratedRegex(@"^\d+\s*-\s*", RegexOptions.CultureInvariant)]
    private static partial Regex ChannelNumberPrefixRegex();
}
