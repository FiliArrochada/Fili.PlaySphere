using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;
using Xunit;

namespace Fili.PlaySphere.UnitTests;

/// <summary>The Library screen's chips, search box, drop-downs and sort.</summary>
public class LibraryFilterTests
{
    private static readonly DateTime Now = new(2026, 12, 22, 12, 0, 0);

    private static Game G(string title, string console = "Game Boy", int year = 1995, string[]? genres = null,
        bool favourite = false, bool installed = false, int daysSincePlayed = -1, int playtime = 0, int addedDaysAgo = 0) =>
        new()
        {
            Id = title, Title = title, ConsoleId = console, ConsoleName = console, ReleaseYear = year,
            Developer = "", Publisher = "", Genres = genres ?? new[] { "Puzzle" }, Description = "",
            SizeMb = 1, ColorA = "#000000", ColorB = "#FFFFFF", AddedDate = Now.AddDays(-addedDaysAgo),
            IsFavourite = favourite,
            InstallState = installed ? InstallState.Installed : InstallState.NotInstalled,
            LastPlayed = daysSincePlayed < 0 ? null : Now.AddDays(-daysSincePlayed),
            PlaytimeMinutes = playtime,
        };

    private static string[] Titles(LibraryFilter filter, params Game[] games) =>
        filter.Apply(games, Now).Select(g => g.Title).ToArray();

    [Fact]
    public void WithNothingSetEveryGameShowsInTitleOrder()
    {
        Assert.Equal(new[] { "Apple", "Mango", "Zest" }, Titles(new LibraryFilter(), G("Zest"), G("Apple"), G("Mango")));
    }

    [Fact]
    public void SearchMatchesPartOfTheTitleIgnoringCaseAndSurroundingSpaces()
    {
        Assert.Equal(new[] { "Star Quest" }, Titles(new LibraryFilter { SearchText = "  quEST " }, G("Star Quest"), G("Moon")));
    }

    [Fact]
    public void ConsoleGenreAndDecadeEachNarrowTheList()
    {
        var games = new[]
        {
            G("A", console: "Game Boy", year: 1989, genres: new[] { "Puzzle" }),
            G("B", console: "Game Boy", year: 1990, genres: new[] { "Puzzle", "Action" }),
            G("C", console: "Game Boy Color", year: 1999, genres: new[] { "Action" }),
            G("D", console: "Game Boy", year: 2000, genres: new[] { "Action" }),
        };

        Assert.Equal(new[] { "A", "B", "D" }, Titles(new LibraryFilter { Console = "Game Boy" }, games));
        Assert.Equal(new[] { "B", "C", "D" }, Titles(new LibraryFilter { Genre = "Action" }, games));
        Assert.Equal(new[] { "B", "C" }, Titles(new LibraryFilter { Year = "1990s" }, games));
        Assert.Equal(new[] { "B" }, Titles(new LibraryFilter { Console = "Game Boy", Genre = "Action", Year = "1990s" }, games));
    }

    [Fact]
    public void FavouriteInstalledAndRecentChipsKeepOnlyThoseGames()
    {
        var games = new[]
        {
            G("Fav", favourite: true),
            G("Inst", installed: true),
            G("Recent", daysSincePlayed: 14),
            G("Old", daysSincePlayed: 15),
        };

        Assert.Equal(new[] { "Fav" }, Titles(new LibraryFilter { FavouritesOnly = true }, games));
        Assert.Equal(new[] { "Inst" }, Titles(new LibraryFilter { InstalledOnly = true }, games));
        Assert.Equal(new[] { "Recent" }, Titles(new LibraryFilter { RecentlyPlayedOnly = true }, games));
    }

    [Theory]
    [InlineData("Title Z–A", "C,B,A")]
    [InlineData("Recently played", "B,A,C")]
    [InlineData("Recently added", "C,A,B")]
    [InlineData("Release year", "B,C,A")]
    [InlineData("Most played", "A,C,B")]
    public void EachSortOrdersTheList(string sort, string expected)
    {
        var games = new[]
        {
            G("A", year: 2001, daysSincePlayed: 5, playtime: 90, addedDaysAgo: 3),
            G("B", year: 1989, daysSincePlayed: 1, playtime: 10, addedDaysAgo: 9),
            G("C", year: 1995, playtime: 50, addedDaysAgo: 1),
        };

        Assert.Equal(expected.Split(','), Titles(new LibraryFilter { Sort = sort }, games));
    }

    private static StoreGame S(string title, bool installed = false, bool local = false, bool favourite = false) =>
        new()
        {
            Id = title, Title = title, StoreId = "gog", StoreName = "GOG", ReleaseYear = 0, Developer = "",
            Genres = Array.Empty<string>(), Description = "", SizeMb = 1, ColorA = "#000000", ColorB = "#FFFFFF",
            IsLocal = local, IsFavourite = favourite,
            InstallState = installed ? InstallState.Installed : InstallState.NotInstalled,
        };

    [Fact]
    public void StoreGamesShowWhenInstalledOrLocalAndFollowSearchAndFavourites()
    {
        var games = new[] { S("Owned"), S("Zed", installed: true), S("Kept", local: true, favourite: true) };

        Assert.Equal(new[] { "Kept", "Zed" }, new LibraryFilter().ApplyToStoreGames(games).Select(g => g.Title));
        Assert.Equal(new[] { "Zed" }, new LibraryFilter { SearchText = "ze" }.ApplyToStoreGames(games).Select(g => g.Title));
        Assert.Equal(new[] { "Kept" }, new LibraryFilter { FavouritesOnly = true }.ApplyToStoreGames(games).Select(g => g.Title));
    }

    [Fact]
    public void AFilterStoreGamesCannotMatchHidesThemAll()
    {
        var games = new[] { S("Zed", installed: true) };
        Assert.Empty(new LibraryFilter { Console = "Game Boy" }.ApplyToStoreGames(games));
        Assert.Empty(new LibraryFilter { Genre = "Action" }.ApplyToStoreGames(games));
        Assert.Empty(new LibraryFilter { Year = "1990s" }.ApplyToStoreGames(games));
        Assert.Empty(new LibraryFilter { RecentlyPlayedOnly = true }.ApplyToStoreGames(games));
        Assert.Single(new LibraryFilter { InstalledOnly = true }.ApplyToStoreGames(games));
    }
}
