using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.Translations;

namespace Fili.PlaySphere.ViewModels;

public partial class AchievementsViewModel : PageViewModel
{
    private readonly AppServices _services;

    public AchievementsViewModel(AppServices services)
    {
        _services = services;
    }

    private ITranslations T => _services.Localizer.Current;

    public override string Title => T.Common_Achievements;

    private int _unlockedCount;
    private int _totalCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OverallText))]
    private double _overallPercent;

    [ObservableProperty] private string _rareText = "";

    public string OverallText => string.Format(T.Achievements_OverallPercent, OverallPercent);
    public string UnlockedText => string.Format(T.Achievements_UnlockedOfTotal, _unlockedCount, _totalCount);

    public ObservableCollection<AchievementListItem> RecentUnlocks { get; } = new();
    public ObservableCollection<AchievementListItem> RareUnlocks { get; } = new();
    public ObservableCollection<CompletionRow> ByConsole { get; } = new();
    public ObservableCollection<CompletionRow> ByGame { get; } = new();

    // ---- flat filterable list ----
    public ObservableCollection<AchievementListItem> FilteredAchievements { get; } = new();

    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private string _selectedFilter = "All";
    [ObservableProperty] private bool _hasNoFilterResults;

    public bool IsAllFilter => SelectedFilter == "All";
    public bool IsUnlockedFilter => SelectedFilter == "Unlocked";
    public bool IsLockedFilter => SelectedFilter == "Locked";

    partial void OnSearchTextChanged(string value) => RebuildFiltered();

    [RelayCommand]
    private void SetFilter(string? filter)
    {
        if (string.IsNullOrEmpty(filter))
            return;
        SelectedFilter = filter;
        OnPropertyChanged(nameof(IsAllFilter));
        OnPropertyChanged(nameof(IsUnlockedFilter));
        OnPropertyChanged(nameof(IsLockedFilter));
        RebuildFiltered();
    }

    public override void OnActivated()
    {
        var library = _services.Library;
        var all = library.Achievements;

        var unlocked = all.Count(a => a.IsUnlocked);
        _unlockedCount = unlocked;
        _totalCount = all.Count;
        OverallPercent = all.Count == 0 ? 0 : 100.0 * unlocked / all.Count;
        OnPropertyChanged(nameof(OverallText));
        OnPropertyChanged(nameof(UnlockedText));
        RareText = all.Count(a => a.IsUnlocked && a.RarityPercent < 15).ToString();

        RecentUnlocks.Clear();
        foreach (var a in all.Where(a => a.IsUnlocked)
                     .OrderByDescending(a => a.UnlockedDate).Take(4))
            RecentUnlocks.Add(Item(a));

        RareUnlocks.Clear();
        foreach (var a in all.Where(a => a.IsUnlocked && a.RarityPercent < 15)
                     .OrderBy(a => a.RarityPercent).Take(4))
            RareUnlocks.Add(Item(a));

        ByConsole.Clear();
        foreach (var console in library.Consoles)
        {
            var gameIds = library.GamesForConsole(console.Id).Select(g => g.Id).ToHashSet();
            var achievements = all.Where(a => gameIds.Contains(a.GameId)).ToList();
            if (achievements.Count == 0)
                continue;
            ByConsole.Add(new CompletionRow
            {
                Label = console.Name,
                Unlocked = achievements.Count(a => a.IsUnlocked),
                Total = achievements.Count,
            });
        }

        ByGame.Clear();
        foreach (var group in all.GroupBy(a => a.GameId)
                     .OrderByDescending(g => (double)g.Count(a => a.IsUnlocked) / g.Count()))
        {
            var game = library.GetGame(group.Key);
            if (game == null)
                continue;
            ByGame.Add(new CompletionRow
            {
                Label = game.Title,
                Unlocked = group.Count(a => a.IsUnlocked),
                Total = group.Count(),
                Target = game,
            });
        }

        RebuildFiltered();
    }

    private AchievementListItem Item(Models.Achievement a) => new()
    {
        Achievement = a,
        Game = _services.Library.GetGame(a.GameId)
    };

    private void RebuildFiltered()
    {
        var all = _services.Library.Achievements.AsEnumerable();

        all = SelectedFilter switch
        {
            "Unlocked" => all.Where(a => a.IsUnlocked),
            "Locked" => all.Where(a => !a.IsUnlocked),
            _ => all
        };

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var term = SearchText.Trim();
            all = all.Where(a =>
                (!a.IsMasked && a.Title.Contains(term, System.StringComparison.OrdinalIgnoreCase)) ||
                _services.Library.GetGame(a.GameId)?.Title.Contains(term, System.StringComparison.OrdinalIgnoreCase) == true);
        }

        FilteredAchievements.Clear();
        foreach (var a in all.OrderByDescending(a => a.IsUnlocked)
                     .ThenByDescending(a => a.UnlockedDate ?? System.DateTime.MinValue))
            FilteredAchievements.Add(Item(a));

        HasNoFilterResults = FilteredAchievements.Count == 0;
    }
}
