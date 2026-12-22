using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.Translations;

namespace Fili.PlaySphere.ViewModels;

public class ScreenshotItem
{
    public required IBrush Brush { get; init; }
    public required string Label { get; init; }
}

public partial class GameDetailsViewModel : PageViewModel
{
    private readonly AppServices _services;
    private int _unlockedCount;
    private int _achievementCount;
    private int _saveCount;

    public GameDetailsViewModel(AppServices services, Game game)
    {
        _services = services;
        Game = game;
        Console = services.Library.GetConsole(game.ConsoleId);
        Screenshots = BuildScreenshots();

        RelatedGames = new ObservableCollection<Game>(
            services.Library.Games
                .Where(g => g.Id != game.Id)
                .OrderByDescending(g => g.ConsoleId == game.ConsoleId ? 1 : 0)
                .ThenByDescending(g => g.Genres.Intersect(game.Genres).Count())
                .Take(6));

        Refresh();
    }

    private ITranslations T => _services.Localizer.Current;

    public override string Title => Game.Title;

    public Game Game { get; }
    public ConsolePlatform? Console { get; }
    public IReadOnlyList<ScreenshotItem> Screenshots { get; private set; }
    public ObservableCollection<Game> RelatedGames { get; }

    public ObservableCollection<AchievementListItem> AchievementPreview { get; } = new();
    public ObservableCollection<SaveFile> SavePreview { get; } = new();

    [ObservableProperty] private double _achievementPercent;
    [ObservableProperty] private bool _hasAchievements;
    [ObservableProperty] private bool _hasSaves;

    public string AchievementSummary => HasAchievements
        ? string.Format(T.GameDetails_AchievementSummary, _unlockedCount, _achievementCount)
        : T.GameDetails_NoAchievementsForThisGame;

    public string SaveSummary => _saveCount switch
    {
        0 => T.GameDetails_SaveCount_None,
        1 => string.Format(T.GameDetails_SaveCount_One, _saveCount),
        _ => string.Format(T.GameDetails_SaveCount_Many, _saveCount)
    };

    public override void OnActivated() => Refresh();

    protected override void OnLanguageChanged()
    {
        Screenshots = BuildScreenshots();
        base.OnLanguageChanged();
    }

    /// <summary>Original gradient "screenshots" derived from the game's palette.</summary>
    private List<ScreenshotItem> BuildScreenshots() => new()
    {
        new() { Brush = CoverArt.Gradient(Game.ColorA, Game.ColorB), Label = T.GameDetails_ScreenshotTitleScreen },
        new() { Brush = CoverArt.Gradient(Game.ColorB, Game.ColorA), Label = T.GameDetails_ScreenshotGameplay },
        new() { Brush = CoverArt.Gradient(Game.ColorA, "#10101E"), Label = T.GameDetails_ScreenshotBossFight },
        new() { Brush = CoverArt.Gradient("#10101E", Game.ColorB), Label = T.GameDetails_ScreenshotSecretArea },
    };

    private void Refresh()
    {
        var achievements = _services.Library.AchievementsForGame(Game.Id).ToList();
        HasAchievements = achievements.Count > 0;
        var unlocked = achievements.Count(a => a.IsUnlocked);
        _unlockedCount = unlocked;
        _achievementCount = achievements.Count;
        OnPropertyChanged(nameof(AchievementSummary));
        AchievementPercent = achievements.Count == 0 ? 0 : 100.0 * unlocked / achievements.Count;

        AchievementPreview.Clear();
        foreach (var a in achievements
                     .OrderByDescending(a => a.IsUnlocked)
                     .ThenBy(a => a.RarityPercent).Take(3))
            AchievementPreview.Add(new AchievementListItem { Achievement = a });

        var saves = _services.Library.SavesForGame(Game.Id)
            .OrderByDescending(s => s.Modified).ToList();
        HasSaves = saves.Count > 0;
        _saveCount = saves.Count;
        OnPropertyChanged(nameof(SaveSummary));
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
