using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.Translations;

namespace Fili.PlaySphere.ViewModels;

public partial class SearchCategory : ObservableObject
{
    /// <summary>The category's stable English name ("All", "Games", …), which the search matches on.</summary>
    public required string Key { get; init; }

    /// <summary>The label shown, in the UI language.</summary>
    [ObservableProperty]
    private string _name = "";

    [ObservableProperty]
    private bool _isSelected;
}

public partial class SearchViewModel : PageViewModel
{
    private readonly AppServices _services;

    public SearchViewModel(AppServices services)
    {
        _services = services;

        Categories = new ObservableCollection<SearchCategory>
        {
            new() { Key = "All", IsSelected = true },
            new() { Key = "Games" },
            new() { Key = "Consoles" },
            new() { Key = "Collections" },
            new() { Key = "Achievements" },
        };
        NameCategories();

        // Search terms that match the library's own data (genres, titles), so they stay as they are.
        SuggestedSearches = new ObservableCollection<string>
        {
            "Racing", "RPG", "Multiplayer", "HyperDrive 16", "1990s", "Puzzle"
        };
    }

    public override string Title => T.Common_Search;

    private ITranslations T => _services.Localizer.Current;

    protected override void OnLanguageChanged()
    {
        NameCategories();
        RunSearch();
        base.OnLanguageChanged();
    }

    private void NameCategories()
    {
        foreach (var category in Categories)
            category.Name = category.Key switch
            {
                "Games" => T.Search_Games,
                "Consoles" => T.Common_Consoles,
                "Collections" => T.Common_Collections,
                "Achievements" => T.Common_Achievements,
                _ => T.Common_All,
            };
    }

    public ObservableCollection<SearchCategory> Categories { get; }
    public ObservableCollection<string> RecentSearches { get; } = new();
    public ObservableCollection<string> SuggestedSearches { get; }

    public ObservableCollection<Models.Game> GameResults { get; } = new();
    public ObservableCollection<Models.StoreGame> StoreGameResults { get; } = new();
    public ObservableCollection<ConsoleListItem> ConsoleResults { get; } = new();
    public ObservableCollection<CollectionListItem> CollectionResults { get; } = new();
    public ObservableCollection<AchievementListItem> AchievementResults { get; } = new();

    [ObservableProperty] private string _query = "";
    [ObservableProperty] private bool _isIdle = true;
    [ObservableProperty] private bool _hasNoResults;
    [ObservableProperty] private bool _hasResults;
    [ObservableProperty] private bool _hasGameResults;
    [ObservableProperty] private bool _hasStoreGameResults;
    [ObservableProperty] private bool _hasConsoleResults;
    [ObservableProperty] private bool _hasCollectionResults;
    [ObservableProperty] private bool _hasAchievementResults;
    [ObservableProperty] private string _resultSummary = "";

    public bool HasRecentSearches => RecentSearches.Count > 0;

    partial void OnQueryChanged(string value) => RunSearch();

    [RelayCommand]
    private void SelectCategory(SearchCategory? category)
    {
        if (category == null)
            return;
        foreach (var c in Categories)
            c.IsSelected = ReferenceEquals(c, category);
        RunSearch();
    }

    [RelayCommand]
    private void UseSearchTerm(string? term)
    {
        if (!string.IsNullOrWhiteSpace(term))
            Query = term;
    }

    /// <summary>Bound to Enter in the search box: remembers the term.</summary>
    [RelayCommand]
    private void CommitSearch()
    {
        var term = Query.Trim();
        if (term.Length < 2)
            return;
        RecentSearches.Remove(term);
        RecentSearches.Insert(0, term);
        while (RecentSearches.Count > 6)
            RecentSearches.RemoveAt(RecentSearches.Count - 1);
        OnPropertyChanged(nameof(HasRecentSearches));
    }

    [RelayCommand]
    private void ClearQuery() => Query = "";

    private string ActiveCategory => Categories.FirstOrDefault(c => c.IsSelected)?.Key ?? "All";

    private void RunSearch()
    {
        var term = Query.Trim();
        var library = _services.Library;

        GameResults.Clear();
        StoreGameResults.Clear();
        ConsoleResults.Clear();
        CollectionResults.Clear();
        AchievementResults.Clear();

        if (term.Length < 2)
        {
            IsIdle = true;
            HasResults = false;
            HasNoResults = false;
            UpdateGroupFlags();
            return;
        }

        IsIdle = false;
        var category = ActiveCategory;
        bool Matches(string text) => text.Contains(term, StringComparison.OrdinalIgnoreCase);

        if (category is "All" or "Games")
        {
            foreach (var game in library.Games.Where(g =>
                         Matches(g.Title) || Matches(g.ConsoleName) ||
                         g.Genres.Any(Matches) || Matches(g.ReleaseYear.ToString()) ||
                         (term.EndsWith("0s") && term.Length == 5 &&
                          int.TryParse(term[..4], out var decade) &&
                          g.ReleaseYear >= decade && g.ReleaseYear < decade + 10))
                     .Take(12))
                GameResults.Add(game);
        }

        if (category is "All" or "Games")
        {
            foreach (var storeGame in _services.Stores.Games.Where(g =>
                         Matches(g.Title) || Matches(g.StoreName) || g.Genres.Any(Matches))
                     .Take(8))
                StoreGameResults.Add(storeGame);
        }

        if (category is "All" or "Consoles")
        {
            foreach (var console in library.Consoles.Where(c =>
                         Matches(c.Name) || Matches(c.Category) || Matches(c.Manufacturer)))
            {
                var games = library.GamesForConsole(console.Id).ToList();
                ConsoleResults.Add(new ConsoleListItem
                {
                    Localizer = _services.Localizer,
                    Console = console,
                    GameCount = games.Count,
                    InstalledCount = games.Count(g => g.IsInstalled)
                });
            }
        }

        if (category is "All" or "Collections")
        {
            foreach (var collection in library.Collections.Where(c =>
                         Matches(c.Name) || Matches(c.Description)))
                CollectionResults.Add(new CollectionListItem(
                    collection, library.GamesForCollection(collection).ToList(), _services.Localizer));
        }

        if (category is "All" or "Achievements")
        {
            foreach (var achievement in library.Achievements.Where(a =>
                         !a.IsMasked && (Matches(a.Title) || Matches(a.Description)))
                     .Take(10))
                AchievementResults.Add(new AchievementListItem
                {
                    Achievement = achievement,
                    Game = library.GetGame(achievement.GameId)
                });
        }

        var total = GameResults.Count + StoreGameResults.Count + ConsoleResults.Count +
                    CollectionResults.Count + AchievementResults.Count;
        HasResults = total > 0;
        HasNoResults = total == 0;
        ResultSummary = total == 1 ? T.Search_ResultCount_One : string.Format(T.Search_ResultCount_Many, total);
        UpdateGroupFlags();
    }

    private void UpdateGroupFlags()
    {
        HasGameResults = GameResults.Count > 0;
        HasStoreGameResults = StoreGameResults.Count > 0;
        HasConsoleResults = ConsoleResults.Count > 0;
        HasCollectionResults = CollectionResults.Count > 0;
        HasAchievementResults = AchievementResults.Count > 0;
    }
}
