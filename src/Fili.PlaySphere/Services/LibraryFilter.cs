using System;
using System.Collections.Generic;
using System.Linq;
using Fili.PlaySphere.Models;

namespace Fili.PlaySphere.Services;

/// <summary>
/// The Library screen's filters and sort, as plain data: what the chips, the search box and the
/// drop-downs hold. <see cref="Apply"/> runs them over the console games and
/// <see cref="ApplyToStoreGames"/> over the installed store games, which carry no console, genre
/// or year, so those filters hide them instead of pretending to match.
/// </summary>
public sealed record LibraryFilter
{
    public const string AllConsoles = "All consoles";
    public const string AllGenres = "All genres";
    public const string AllYears = "All years";

    public static readonly IReadOnlyList<string> SortOptions = new[]
    {
        "Title A–Z", "Title Z–A", "Recently played", "Recently added", "Release year", "Most played"
    };

    /// <summary>How far back "recently played" reaches.</summary>
    public static readonly TimeSpan RecentWindow = TimeSpan.FromDays(14);

    public string SearchText { get; init; } = "";
    public string Console { get; init; } = AllConsoles;
    public string Genre { get; init; } = AllGenres;

    /// <summary><see cref="AllYears"/> or a decade such as "1990s".</summary>
    public string Year { get; init; } = AllYears;

    public string Sort { get; init; } = SortOptions[0];
    public bool FavouritesOnly { get; init; }
    public bool InstalledOnly { get; init; }
    public bool RecentlyPlayedOnly { get; init; }

    public IEnumerable<Game> Apply(IEnumerable<Game> games, DateTime now)
    {
        var search = SearchText.Trim();
        if (search.Length > 0)
            games = games.Where(g => g.Title.Contains(search, StringComparison.OrdinalIgnoreCase));
        if (Console != AllConsoles)
            games = games.Where(g => g.ConsoleName == Console);
        if (Genre != AllGenres)
            games = games.Where(g => g.Genres.Contains(Genre));
        if (Year != AllYears && Year.Length >= 4 && int.TryParse(Year[..4], out var decade))
            games = games.Where(g => g.ReleaseYear >= decade && g.ReleaseYear < decade + 10);
        if (FavouritesOnly)
            games = games.Where(g => g.IsFavourite);
        if (InstalledOnly)
            games = games.Where(g => g.IsInstalled);
        if (RecentlyPlayedOnly)
            games = games.Where(g => g.LastPlayed is { } played && now - played <= RecentWindow);

        return Sort switch
        {
            "Title Z–A" => games.OrderByDescending(g => g.Title),
            "Recently played" => games.OrderByDescending(g => g.LastPlayed ?? DateTime.MinValue),
            "Recently added" => games.OrderByDescending(g => g.AddedDate),
            "Release year" => games.OrderBy(g => g.ReleaseYear),
            "Most played" => games.OrderByDescending(g => g.PlaytimeMinutes),
            _ => games.OrderBy(g => g.Title),
        };
    }

    /// <summary>False when a filter store games cannot match (console, genre, year, recent) is set.</summary>
    public bool ShowsStoreGames =>
        Console == AllConsoles && Genre == AllGenres && Year == AllYears && !RecentlyPlayedOnly;

    public IEnumerable<StoreGame> ApplyToStoreGames(IEnumerable<StoreGame> games)
    {
        if (!ShowsStoreGames)
            return Enumerable.Empty<StoreGame>();

        games = games.Where(g => g.IsInstalled || g.IsLocal);
        var search = SearchText.Trim();
        if (search.Length > 0)
            games = games.Where(g => g.Title.Contains(search, StringComparison.OrdinalIgnoreCase));
        if (FavouritesOnly)
            games = games.Where(g => g.IsFavourite);
        return games.OrderBy(g => g.Title);
    }
}
