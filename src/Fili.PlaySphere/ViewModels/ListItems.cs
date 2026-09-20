using System.Collections.Generic;
using System.Linq;
using Avalonia.Media;
using Fili.PlaySphere.Models;

namespace Fili.PlaySphere.ViewModels;

/// <summary>Console plus the library statistics shown on its card.</summary>
public class ConsoleListItem
{
    public required ConsolePlatform Console { get; init; }
    public required int GameCount { get; init; }
    public required int InstalledCount { get; init; }

    public string CountsText => $"{GameCount} games · {InstalledCount} installed";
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

    public string CountText => GameCount == 1 ? "1 game" : $"{GameCount} games";
}

/// <summary>Collection plus its resolved cover mosaic and counts.</summary>
public class CollectionListItem
{
    public CollectionListItem(GameCollection collection, IReadOnlyList<Game> games)
    {
        Collection = collection;
        Games = games;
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

    public string CountText => Games.Count == 1 ? "1 game" : $"{Games.Count} games";
}

/// <summary>A game's saves grouped for the Saves screen.</summary>
public class SaveGroup
{
    public required Game Game { get; init; }
    public required IReadOnlyList<SaveFile> Saves { get; init; }

    public string CountText => Saves.Count == 1 ? "1 save" : $"{Saves.Count} saves";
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
