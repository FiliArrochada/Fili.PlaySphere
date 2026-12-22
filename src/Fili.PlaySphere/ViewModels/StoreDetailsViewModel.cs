using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.Translations;

namespace Fili.PlaySphere.ViewModels;

public partial class StoreDetailsViewModel : PageViewModel
{
    private readonly AppServices _services;

    public StoreDetailsViewModel(AppServices services, GameStore store)
    {
        _services = services;
        Store = store;
        var language = services.Localizer.Current;
        SortOptions = new ObservableCollection<FilterOption>
        {
            new("Title A–Z", t => t.Library_SortTitleAZ, language),
            new("Recently played", t => t.Common_RecentlyPlayed, language),
            new("Most played", t => t.Library_SortMostPlayed, language),
            new("Release year", t => t.Library_SortReleaseYear, language),
        };
        _selectedSort = SortOptions[0];
        store.PropertyChanged += OnStoreChanged;
        // The library list must follow imports/removals even while the store's
        // connection state is unchanged (e.g. adding a folder while signed in).
        services.Stores.Games.CollectionChanged += (_, _) => Rebuild();
        Rebuild();
    }

    private ITranslations T => _services.Localizer.Current;

    public override string Title => Store.Name;

    public GameStore Store { get; }

    /// <summary>The store's description in the UI language.</summary>
    public string DescriptionText => StoreService.DescriptionFor(Store, T);

    /// <summary>What importing a folder does for this store, in the UI language.</summary>
    public string OfflineImportHintText => StoreService.OfflineImportHintFor(Store, T);

    public string AccountText => string.Format(T.StoreDetails_Account, Store.AccountName);

    public ObservableCollection<StoreGame> VisibleGames { get; } = new();
    public ObservableCollection<StoreFolderItem> OfflineFolders { get; } = new();
    public ObservableCollection<FilterOption> SortOptions { get; }

    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private FilterOption? _selectedSort;
    [ObservableProperty] private string _selectedFilter = "All";
    [ObservableProperty] private bool _hasGames;
    [ObservableProperty] private bool _hasNoResults;
    [ObservableProperty] private string _gamesStat = "0";
    [ObservableProperty] private string _installedStat = "0";
    [ObservableProperty] private string _favouriteStat = "0";
    [ObservableProperty] private string _playtimeStat = "0h";
    [ObservableProperty] private bool _hasOfflineFolders;
    [ObservableProperty] private string _offlineGamesText = "";

    /// <summary>Nothing to show at all: no local games and no connected library.</summary>
    [ObservableProperty] private bool _hasNoLibrary;

    public bool IsAllFilter => SelectedFilter == "All";
    public bool IsInstalledFilter => SelectedFilter == "Installed";
    public bool IsFavouritesFilter => SelectedFilter == "Favourites";

    partial void OnSearchTextChanged(string value) => Rebuild();
    partial void OnSelectedSortChanged(FilterOption? value) => Rebuild();

    [RelayCommand]
    private void SetFilter(string? filter)
    {
        if (string.IsNullOrEmpty(filter))
            return;
        SelectedFilter = filter;
        OnPropertyChanged(nameof(IsAllFilter));
        OnPropertyChanged(nameof(IsInstalledFilter));
        OnPropertyChanged(nameof(IsFavouritesFilter));
        Rebuild();
    }

    public override void OnActivated()
    {
        Rebuild();
        _ = _services.Stores.DetectBackendsAsync(); // idempotent
    }

    /// <summary>The sort labels and the counts are written in a language when built.</summary>
    protected override void OnLanguageChanged()
    {
        foreach (var option in SortOptions)
            option.Relabel(T);
        Rebuild();
        base.OnLanguageChanged();
    }

    private void OnStoreChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(GameStore.AccountName))
            OnPropertyChanged(nameof(AccountText));
        if (e.PropertyName is nameof(GameStore.ConnectionState)
            or nameof(GameStore.HasLocalGames)
            or nameof(GameStore.IsSignedIn))
            Rebuild();
    }

    private void Rebuild()
    {
        var all = _services.Stores.GamesForStore(Store.Id).ToList();

        OfflineFolders.Clear();
        foreach (var folder in _services.Stores.GetOfflineFolders(Store.Id))
        {
            OfflineFolders.Add(new StoreFolderItem
            {
                Store = Store,
                Path = folder,
                Localizer = _services.Localizer,
                GameCount = all.Count(g => g.IsOffline &&
                                           g.InstallPath?.StartsWith(folder, StringComparison.OrdinalIgnoreCase) == true)
            });
        }
        HasOfflineFolders = OfflineFolders.Count > 0;
        OfflineGamesText = all.Count(g => g.IsOffline) switch
        {
            0 => T.StoreDetails_OfflineGames_None,
            1 => string.Format(T.StoreDetails_OfflineGames_One, 1),
            var n => string.Format(T.StoreDetails_OfflineGames_Many, n)
        };

        GamesStat = all.Count.ToString();
        InstalledStat = all.Count(g => g.IsInstalled).ToString();
        FavouriteStat = all.Count(g => g.IsFavourite).ToString();
        PlaytimeStat = string.Format(T.StoreDetails_PlaytimeHours, all.Sum(g => g.PlaytimeMinutes) / 60);
        HasGames = all.Count > 0;
        HasNoLibrary = all.Count == 0;

        var games = all.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(SearchText))
            games = games.Where(g => g.Title.Contains(SearchText.Trim(), StringComparison.OrdinalIgnoreCase));
        games = SelectedFilter switch
        {
            "Installed" => games.Where(g => g.IsInstalled),
            "Favourites" => games.Where(g => g.IsFavourite),
            _ => games
        };
        games = SelectedSort?.Value switch
        {
            "Recently played" => games.OrderByDescending(g => g.LastPlayed ?? DateTime.MinValue),
            "Most played" => games.OrderByDescending(g => g.PlaytimeMinutes),
            "Release year" => games.OrderBy(g => g.ReleaseYear),
            _ => games.OrderBy(g => g.Title)
        };

        VisibleGames.Clear();
        foreach (var game in games)
            VisibleGames.Add(game);

        HasNoResults = HasGames && VisibleGames.Count == 0;
    }
}
