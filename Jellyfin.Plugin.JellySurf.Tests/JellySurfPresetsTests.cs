using Jellyfin.Plugin.JellySurf.Channel;
using Jellyfin.Plugin.JellySurf.Configuration;
using Xunit;

namespace Jellyfin.Plugin.JellySurf.Tests;

public class JellySurfPresetsTests
{
    [Fact]
    public void AllPresets_HaveUniqueKeysItemIdsAndMediaSourceIds_WithWatchedMoviesFirst()
    {
        Assert.Equal(11, JellySurfPresets.All.Count);
        Assert.Equal("movies-watched", JellySurfPresets.All[0].Key);
        Assert.Equal(11, JellySurfPresets.All.Select(p => p.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(11, JellySurfPresets.All.Select(p => p.ItemId).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(11, JellySurfPresets.All.Select(p => p.MediaSourceId).Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void GenrePresets_AreMovieOnly_AndCarryGenreFilters()
    {
        var genres = JellySurfPresets.All.Where(p => p.GenreFilter.Count > 0).ToList();

        Assert.Equal(
            new[] { "movies-comedy", "movies-action", "movies-scifi", "movies-horror", "movies-thriller", "movies-drama" },
            genres.Select(p => p.Key).ToArray());
        Assert.All(genres, p =>
        {
            Assert.Equal(SurfMediaType.Movies, p.MediaType);
            Assert.Equal(WatchStatusFilter.All, p.WatchFilter);
        });
        Assert.Equal(new[] { "Comedy" }, JellySurfPresets.All.Single(p => p.Key == "movies-comedy").GenreFilter);
        Assert.Equal(
            new[] { "Science Fiction", "Sci-Fi" },
            JellySurfPresets.All.Single(p => p.Key == "movies-scifi").GenreFilter);
        Assert.All(JellySurfPresets.All.Where(p => p.GenreFilter.Count == 0), p => Assert.Empty(p.GenreFilter));
    }

    [Theory]
    [InlineData("jellysurf:v3:movies-all", SurfMediaType.Movies, WatchStatusFilter.All)]
    [InlineData("jellysurf:v3:movies-watched", SurfMediaType.Movies, WatchStatusFilter.Watched)]
    [InlineData("jellysurf:v3:movies-unwatched", SurfMediaType.Movies, WatchStatusFilter.Unwatched)]
    [InlineData("jellysurf:v3:episodes-all", SurfMediaType.Episodes, WatchStatusFilter.All)]
    [InlineData("jellysurf:v3:both-all", SurfMediaType.Both, WatchStatusFilter.All)]
    [InlineData("jellysurf:v3:movies-comedy", SurfMediaType.Movies, WatchStatusFilter.All)]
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

    private static readonly string[] DefaultKeyOrder =
    [
        "movies-watched", "movies-all", "movies-unwatched", "episodes-all", "both-all",
        "movies-comedy", "movies-action", "movies-scifi", "movies-horror", "movies-thriller", "movies-drama"
    ];

    [Fact]
    public void GetOrdered_NullOrEmpty_PutsWatchedMoviesFirst()
    {
        var fromNull = JellySurfPresets.GetOrdered(null);
        var fromEmpty = JellySurfPresets.GetOrdered(Array.Empty<string>());

        Assert.Equal(DefaultKeyOrder, fromNull.Select(p => p.Key).ToArray());
        Assert.Equal(DefaultKeyOrder, fromEmpty.Select(p => p.Key).ToArray());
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
            new[] { "episodes-all", "both-all" }.Concat(DefaultKeyOrder.Except(new[] { "episodes-all", "both-all" })),
            ordered.Select(p => p.Key).ToArray());
    }

    [Fact]
    public void GetOrdered_HiddenKeys_AreExcludedAndDoNotConsumeOrderSlots()
    {
        var hidden = new[] { "movies-watched", "movies-drama", "MOVIES-ACTION" };

        var fromDefaults = JellySurfPresets.GetOrdered(null, hidden);
        var fromCustomOrder = JellySurfPresets.GetOrdered(new[] { "movies-drama", "movies-all", "movies-comedy" }, hidden);

        Assert.Equal(
            DefaultKeyOrder.Except(new[] { "movies-watched", "movies-drama", "movies-action" }),
            fromDefaults.Select(p => p.Key).ToArray());
        Assert.Equal(
            new[] { "movies-all", "movies-comedy" }.Concat(
                DefaultKeyOrder.Except(new[] { "movies-all", "movies-comedy", "movies-watched", "movies-drama", "movies-action" })),
            fromCustomOrder.Select(p => p.Key).ToArray());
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
    public void MatchPlayback_MatchesGenrePresetByMediaSourceId()
    {
        var preset = JellySurfPresets.MatchPlayback("jellysurf-src:movies-comedy", null, null, null);

        Assert.NotNull(preset);
        Assert.Equal("movies-comedy", preset!.Key);
        Assert.Equal(new[] { "Comedy" }, preset.GenreFilter);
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
