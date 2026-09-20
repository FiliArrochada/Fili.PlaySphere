using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;

namespace Fili.PlaySphere.ViewModels;

public partial class GameAchievementsViewModel : PageViewModel
{
    private readonly AppServices _services;

    public GameAchievementsViewModel(AppServices services, Game game)
    {
        _services = services;
        Game = game;
        Rebuild();
    }

    public override string Title => $"{Game.Title} — Achievements";

    public Game Game { get; }

    public ObservableCollection<AchievementListItem> Achievements { get; } = new();

    [ObservableProperty] private string _selectedFilter = "All";
    [ObservableProperty] private string _summaryText = "";
    [ObservableProperty] private double _percent;
    [ObservableProperty] private bool _hasAchievements;
    [ObservableProperty] private bool _hasNoFilterResults;

    public bool IsAllFilter => SelectedFilter == "All";
    public bool IsUnlockedFilter => SelectedFilter == "Unlocked";
    public bool IsLockedFilter => SelectedFilter == "Locked";
    public bool IsHiddenFilter => SelectedFilter == "Hidden";

    [RelayCommand]
    private void SetFilter(string? filter)
    {
        if (string.IsNullOrEmpty(filter))
            return;
        SelectedFilter = filter;
        OnPropertyChanged(nameof(IsAllFilter));
        OnPropertyChanged(nameof(IsUnlockedFilter));
        OnPropertyChanged(nameof(IsLockedFilter));
        OnPropertyChanged(nameof(IsHiddenFilter));
        Rebuild();
    }

    public override void OnActivated() => Rebuild();

    private void Rebuild()
    {
        var all = _services.Library.AchievementsForGame(Game.Id).ToList();
        HasAchievements = all.Count > 0;

        var unlocked = all.Count(a => a.IsUnlocked);
        Percent = all.Count == 0 ? 0 : 100.0 * unlocked / all.Count;
        SummaryText = HasAchievements ? $"{unlocked} of {all.Count} unlocked" : "";

        var filtered = SelectedFilter switch
        {
            "Unlocked" => all.Where(a => a.IsUnlocked),
            "Locked" => all.Where(a => !a.IsUnlocked),
            "Hidden" => all.Where(a => a.IsHidden),
            _ => all.AsEnumerable()
        };

        Achievements.Clear();
        foreach (var a in filtered
                     .OrderByDescending(a => a.IsUnlocked)
                     .ThenBy(a => a.RarityPercent))
            Achievements.Add(new AchievementListItem { Achievement = a });

        HasNoFilterResults = HasAchievements && Achievements.Count == 0;
    }
}
