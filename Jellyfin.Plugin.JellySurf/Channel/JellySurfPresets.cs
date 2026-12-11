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
    string Overview);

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
            Overview: "Jump into any random movie or TV episode from your library.")
    ];

    public static IReadOnlyList<JellySurfPreset> GetOrdered(IEnumerable<string>? configuredOrder)
    {
        if (configuredOrder is null)
        {
            return All;
        }

        var ordered = new List<JellySurfPreset>(All.Count);
        var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var rawKey in configuredOrder)
        {
            if (string.IsNullOrWhiteSpace(rawKey))
            {
                continue;
            }

            var preset = All.FirstOrDefault(p => string.Equals(p.Key, rawKey.Trim(), StringComparison.OrdinalIgnoreCase));
            if (preset is not null && seenKeys.Add(preset.Key))
            {
                ordered.Add(preset);
            }
        }

        foreach (var preset in All)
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
