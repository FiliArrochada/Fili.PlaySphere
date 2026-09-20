using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;

namespace Fili.PlaySphere.ViewModels;

public class ScreenshotItem
{
    public required IBrush Brush { get; init; }
    public required string Label { get; init; }
}

public partial class GameDetailsViewModel : PageViewModel
{
    private readonly AppServices _services;

    public GameDetailsViewModel(AppServices services, Game game)
    {
        _services = services;
        Game = game;
        Console = services.Library.GetConsole(game.ConsoleId);

        // Original gradient "screenshots" derived from the game's palette.
        Screenshots = new List<ScreenshotItem>
        {
            new() { Brush = CoverArt.Gradient(game.ColorA, game.ColorB), Label = "Title screen" },
            new() { Brush = CoverArt.Gradient(game.ColorB, game.ColorA), Label = "Gameplay" },
            new() { Brush = CoverArt.Gradient(game.ColorA, "#10101E"), Label = "Boss fight" },
            new() { Brush = CoverArt.Gradient("#10101E", game.ColorB), Label = "Secret area" },
        };

        RelatedGames = new ObservableCollection<Game>(
            services.Library.Games
                .Where(g => g.Id != game.Id)
                .OrderByDescending(g => g.ConsoleId == game.ConsoleId ? 1 : 0)
                .ThenByDescending(g => g.Genres.Intersect(game.Genres).Count())
                .Take(6));

        Refresh();
    }

    public override string Title => Game.Title;

    public Game Game { get; }
    public ConsolePlatform? Console { get; }
    public IReadOnlyList<ScreenshotItem> Screenshots { get; }
    public ObservableCollection<Game> RelatedGames { get; }

    public ObservableCollection<AchievementListItem> AchievementPreview { get; } = new();
    public ObservableCollection<SaveFile> SavePreview { get; } = new();

    [ObservableProperty] private string _achievementSummary = "";
    [ObservableProperty] private double _achievementPercent;
    [ObservableProperty] private bool _hasAchievements;
    [ObservableProperty] private string _saveSummary = "";
    [ObservableProperty] private bool _hasSaves;

    public override void OnActivated() => Refresh();

    private void Refresh()
    {
        var achievements = _services.Library.AchievementsForGame(Game.Id).ToList();
        HasAchievements = achievements.Count > 0;
        var unlocked = achievements.Count(a => a.IsUnlocked);
        AchievementSummary = HasAchievements
            ? $"{unlocked} of {achievements.Count} unlocked"
            : "No achievements for this game";
        AchievementPercent = achievements.Count == 0 ? 0 : 100.0 * unlocked / achievements.Count;

        AchievementPreview.Clear();
        foreach (var a in achievements
                     .OrderByDescending(a => a.IsUnlocked)
                     .ThenBy(a => a.RarityPercent).Take(3))
            AchievementPreview.Add(new AchievementListItem { Achievement = a });

        var saves = _services.Library.SavesForGame(Game.Id)
            .OrderByDescending(s => s.Modified).ToList();
        HasSaves = saves.Count > 0;
        SaveSummary = saves.Count switch
        {
            0 => "No save files yet",
            1 => "1 save file",
            _ => $"{saves.Count} save files"
        };
        SavePreview.Clear();
        foreach (var save in saves.Take(3))
            SavePreview.Add(save);
    }

    [RelayCommand]
    private void ViewAchievements() => AppCommands.OpenGameAchievements.Execute(Game);

    [RelayCommand]
    private void ViewSaves() => AppCommands.OpenSection.Execute("Saves");

    /// <summary>Personal rating placeholder: tap a star.</summary>
    [RelayCommand]
    private void SetRating(string? star)
    {
        if (int.TryParse(star, out var value))
            Game.Rating = Game.Rating == value ? 0 : value;
    }
}
