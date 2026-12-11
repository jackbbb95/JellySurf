using Jellyfin.Plugin.JellySurf.Channel;
using Jellyfin.Plugin.JellySurf.Configuration;
using Xunit;

namespace Jellyfin.Plugin.JellySurf.Tests;

public class JellySurfPresetsTests
{
    [Fact]
    public void AllPresets_HaveUniqueKeysItemIdsAndMediaSourceIds_WithWatchedMoviesFirst()
    {
        Assert.Equal(5, JellySurfPresets.All.Count);
        Assert.Equal("movies-watched", JellySurfPresets.All[0].Key);
        Assert.Equal(5, JellySurfPresets.All.Select(p => p.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(5, JellySurfPresets.All.Select(p => p.ItemId).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(5, JellySurfPresets.All.Select(p => p.MediaSourceId).Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Theory]
    [InlineData("jellysurf:v3:movies-all", SurfMediaType.Movies, WatchStatusFilter.All)]
    [InlineData("jellysurf:v3:movies-watched", SurfMediaType.Movies, WatchStatusFilter.Watched)]
    [InlineData("jellysurf:v3:movies-unwatched", SurfMediaType.Movies, WatchStatusFilter.Unwatched)]
    [InlineData("jellysurf:v3:episodes-all", SurfMediaType.Episodes, WatchStatusFilter.All)]
    [InlineData("jellysurf:v3:both-all", SurfMediaType.Both, WatchStatusFilter.All)]
    [InlineData("jellysurf:v2:movies-all", SurfMediaType.Movies, WatchStatusFilter.All)]
    [InlineData("jellysurf:v2:movies-watched", SurfMediaType.Movies, WatchStatusFilter.Watched)]
    [InlineData("jellysurf:v2:movies-unwatched", SurfMediaType.Movies, WatchStatusFilter.Unwatched)]
    [InlineData("jellysurf:v2:episodes-all", SurfMediaType.Episodes, WatchStatusFilter.All)]
    [InlineData("jellysurf:v2:both-all", SurfMediaType.Both, WatchStatusFilter.All)]
    [InlineData("jellysurf:movies-all", SurfMediaType.Movies, WatchStatusFilter.All)]
    [InlineData("jellysurf:movies-watched", SurfMediaType.Movies, WatchStatusFilter.Watched)]
    [InlineData("jellysurf:movies-unwatched", SurfMediaType.Movies, WatchStatusFilter.Unwatched)]
    [InlineData("jellysurf:episodes-all", SurfMediaType.Episodes, WatchStatusFilter.All)]
    [InlineData("jellysurf:both-all", SurfMediaType.Both, WatchStatusFilter.All)]
    public void FindByItemId_ReturnsExpectedPreset(
        string itemId,
        SurfMediaType expectedMediaType,
        WatchStatusFilter expectedWatchFilter)
    {
        var preset = JellySurfPresets.FindByItemId(itemId);

        Assert.NotNull(preset);
        Assert.Equal(expectedMediaType, preset!.MediaType);
        Assert.Equal(expectedWatchFilter, preset.WatchFilter);
    }

    [Fact]
    public void GetOrdered_NullOrEmpty_PutsWatchedMoviesFirst()
    {
        var fromNull = JellySurfPresets.GetOrdered(null);
        var fromEmpty = JellySurfPresets.GetOrdered(Array.Empty<string>());

        Assert.Equal(
            new[] { "movies-watched", "movies-all", "movies-unwatched", "episodes-all", "both-all" },
            fromNull.Select(p => p.Key).ToArray());
        Assert.Equal(
            new[] { "movies-watched", "movies-all", "movies-unwatched", "episodes-all", "both-all" },
            fromEmpty.Select(p => p.Key).ToArray());
    }

    [Fact]
    public void GetOrdered_RespectsCustomOrderAndHandlesUnknownDuplicateAndMissingKeys()
    {
        var ordered = JellySurfPresets.GetOrdered(new[]
        {
            "episodes-all",
            "unknown-key",
            "both-all",
            "EPISODES-ALL",
            ""
        });

        Assert.Equal(
            new[] { "episodes-all", "both-all", "movies-watched", "movies-all", "movies-unwatched" },
            ordered.Select(p => p.Key).ToArray());
    }

    [Fact]
    public void MatchPlayback_MatchesByMediaSourceId()
    {
        var preset = JellySurfPresets.MatchPlayback("jellysurf-src:movies-watched", null, null, null);

        Assert.NotNull(preset);
        Assert.Equal("movies-watched", preset!.Key);
        Assert.Equal(WatchStatusFilter.Watched, preset.WatchFilter);
    }

    [Fact]
    public void MatchPlayback_MatchesByExternalIdCaseInsensitively()
    {
        var v3Preset = JellySurfPresets.MatchPlayback(null, "JELLYSURF:V3:EPISODES-ALL", null, null);
        var v2Preset = JellySurfPresets.MatchPlayback(null, "JELLYSURF:V2:EPISODES-ALL", null, null);
        var legacyPreset = JellySurfPresets.MatchPlayback(null, "JELLYSURF:EPISODES-ALL", null, null);

        Assert.NotNull(v3Preset);
        Assert.Equal("episodes-all", v3Preset!.Key);
        Assert.Equal(SurfMediaType.Episodes, v3Preset.MediaType);

        Assert.NotNull(v2Preset);
        Assert.Equal("episodes-all", v2Preset!.Key);

        Assert.NotNull(legacyPreset);
        Assert.Equal("episodes-all", legacyPreset!.Key);
    }

    [Fact]
    public void MatchPlayback_MatchesByNameAndTriggerPath()
    {
        var preset = JellySurfPresets.MatchPlayback(
            null,
            null,
            "Surf Anything",
            "/config/cache/JellySurf/trigger.mp4");

        Assert.NotNull(preset);
        Assert.Equal("both-all", preset!.Key);
        Assert.Equal(SurfMediaType.Both, preset.MediaType);
    }

    [Fact]
    public void MatchPlayback_MatchesNumberedDisplayNameWithTriggerPath()
    {
        var preset = JellySurfPresets.MatchPlayback(
            null,
            null,
            "01 - Surf Watched Movie",
            "/config/cache/JellySurf/trigger.mp4");

        Assert.NotNull(preset);
        Assert.Equal("movies-watched", preset!.Key);
        Assert.Equal(WatchStatusFilter.Watched, preset.WatchFilter);
    }

    [Fact]
    public void MatchPlayback_DoesNotMatchRegularLibraryMovieWithSameName()
    {
        var preset = JellySurfPresets.MatchPlayback(
            "regular-media-source-id",
            "tt1234567",
            "Surf Anything",
            "/media/movies/Surf Anything (2024)/Surf Anything.mkv");

        Assert.Null(preset);
    }

    [Fact]
    public void MatchPlayback_ReturnsNullWhenNothingMatches()
    {
        var preset = JellySurfPresets.MatchPlayback(null, null, null, null);
        Assert.Null(preset);
    }
}
