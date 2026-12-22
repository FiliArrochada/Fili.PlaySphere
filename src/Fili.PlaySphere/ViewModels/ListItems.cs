using System.Collections.Generic;
using System.Linq;
using Avalonia.Media;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;

namespace Fili.PlaySphere.ViewModels;

// The rows read their text from the page's Localizer (AppServices.Localizer) each time it is read,
// so a page that re-raises its rows after a change of language shows the new one.

/// <summary>Console plus the library statistics shown on its card.</summary>
public class ConsoleListItem
{
    public required ConsolePlatform Console { get; init; }
    public required int GameCount { get; init; }
    public required int InstalledCount { get; init; }

    /// <summary>Where the row's text comes from.</summary>
    public required Localizer Localizer { get; init; }

    public string CountsText => string.Format(Localizer.Current.Lists_ConsoleCounts, GameCount, InstalledCount);
}

/// <summary>Achievement plus its owning game, for cross-game lists.</summary>
public class AchievementListItem
{
    public required Achievement Achievement { get; init; }
    public Game? Game { get; init; }

    public string GameTitle => Game?.Title ?? "";
}

/// <summary>An offline-import folder bound to its store (for the remove action).</summary>
public class StoreFolderItem
{
    public required GameStore Store { get; init; }
    public required string Path { get; init; }
    public required int GameCount { get; init; }

    /// <summary>Where the row's text comes from.</summary>
    public required Localizer Localizer { get; init; }

    public string CountText => GameCount == 1
        ? Localizer.Current.Lists_GameCount_One
        : string.Format(Localizer.Current.Lists_GameCount_Many, GameCount);
}

/// <summary>Collection plus its resolved cover mosaic and counts.</summary>
public class CollectionListItem
{
    /// <param name="localizer">Where the row's text comes from.</param>
    public CollectionListItem(GameCollection collection, IReadOnlyList<Game> games, Localizer localizer)
    {
        Collection = collection;
        Games = games;
        _localizer = localizer;
        var brushes = games.Take(4).Select(g => g.CoverBrush).ToList();
        Brush1 = brushes.ElementAtOrDefault(0);
        Brush2 = brushes.ElementAtOrDefault(1);
        Brush3 = brushes.ElementAtOrDefault(2);
        Brush4 = brushes.ElementAtOrDefault(3);
    }

    public GameCollection Collection { get; }
    public IReadOnlyList<Game> Games { get; }

    public IBrush? Brush1 { get; }
    public IBrush? Brush2 { get; }
    public IBrush? Brush3 { get; }
    public IBrush? Brush4 { get; }

    private readonly Localizer _localizer;

    public string CountText => Games.Count == 1
        ? _localizer.Current.Lists_GameCount_One
        : string.Format(_localizer.Current.Lists_GameCount_Many, Games.Count);
}

/// <summary>A game's saves grouped for the Saves screen.</summary>
public class SaveGroup
{
    public required Game Game { get; init; }
    public required IReadOnlyList<SaveFile> Saves { get; init; }

    /// <summary>Where the row's text comes from.</summary>
    public required Localizer Localizer { get; init; }

    public string CountText => Saves.Count == 1
        ? Localizer.Current.Lists_SaveCount_One
        : string.Format(Localizer.Current.Lists_SaveCount_Many, Saves.Count);
}

/// <summary>Per-game or per-console achievement completion row.</summary>
public class CompletionRow
{
    public required string Label { get; init; }
    public required int Unlocked { get; init; }
    public required int Total { get; init; }
    public object? Target { get; init; }

    public double Percent => Total == 0 ? 0 : 100.0 * Unlocked / Total;
    public string SummaryText => $"{Unlocked}/{Total}";
}
