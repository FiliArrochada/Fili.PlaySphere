using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;

namespace Fili.PlaySphere.ViewModels;

public partial class LibraryViewModel : PageViewModel
{
    public const string AllConsoles = LibraryFilter.AllConsoles;
    public const string AllGenres = LibraryFilter.AllGenres;
    public const string AllYears = LibraryFilter.AllYears;

    private readonly AppServices _services;
    private bool _loadedOnce;
    private bool _suppressRebuild;

    public LibraryViewModel(AppServices services)
    {
        _services = services;

        ConsoleOptions = new ObservableCollection<string>(
            new[] { AllConsoles }.Concat(services.Library.Consoles.Select(c => c.Name)));
        GenreOptions = new ObservableCollection<string>(
            new[] { AllGenres }.Concat(services.Library.Games
                .SelectMany(g => g.Genres).Distinct().OrderBy(g => g)));
        YearOptions = new ObservableCollection<string> { AllYears, "1980s", "1990s", "2000s" };
        SortOptions = new ObservableCollection<string>(LibraryFilter.SortOptions);

        _selectedConsole = AllConsoles;
        _selectedGenre = AllGenres;
        _selectedYear = AllYears;
        _selectedSort = SortOptions[0];

        // Store imports land asynchronously (backend probe, folder scans), so the
        // library re-reads them whenever that collection changes.
        services.Stores.Games.CollectionChanged += (_, _) => Rebuild();
    }

    public override string Title => "Library";

    public ObservableCollection<Game> VisibleGames { get; } = new();

    /// <summary>
    /// Installed games from the real store backends (Steam/Epic/GOG/Amazon plus
    /// folder imports), listed in the library the way Heroic does rather than only
    /// under Stores. Console/ROM games stay in <see cref="VisibleGames"/>.
    /// </summary>
    public ObservableCollection<StoreGame> InstalledStoreGames { get; } = new();

    [ObservableProperty]
    private bool _hasInstalledStoreGames;

    [ObservableProperty]
    private string _installedStoreCountText = "";

    public ObservableCollection<string> ConsoleOptions { get; }
    public ObservableCollection<string> GenreOptions { get; }
    public ObservableCollection<string> YearOptions { get; }
    public ObservableCollection<string> SortOptions { get; }

    // ---- display state ----
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private bool _hasError;
    [ObservableProperty] private bool _isOffline;
    [ObservableProperty] private bool _isLibraryEmpty;
    [ObservableProperty] private bool _isNoResults;
    [ObservableProperty] private bool _showContent;
    [ObservableProperty] private string _gameCountText = "";

    // ---- view mode ----
    [ObservableProperty] private bool _isGridMode = true;

    [RelayCommand]
    private void SetGridMode() => IsGridMode = true;

    [RelayCommand]
    private void SetListMode() => IsGridMode = false;

    // ---- filters ----
    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private string _selectedConsole;
    [ObservableProperty] private string _selectedGenre;
    [ObservableProperty] private string _selectedYear;
    [ObservableProperty] private string _selectedSort;
    [ObservableProperty] private bool _favouritesOnly;
    [ObservableProperty] private bool _installedOnly;
    [ObservableProperty] private bool _recentlyPlayedOnly;

    private LibraryFilter CurrentFilter => new()
    {
        SearchText = SearchText,
        Console = SelectedConsole,
        Genre = SelectedGenre,
        Year = SelectedYear,
        Sort = SelectedSort,
        FavouritesOnly = FavouritesOnly,
        InstalledOnly = InstalledOnly,
        RecentlyPlayedOnly = RecentlyPlayedOnly,
    };

    partial void OnSearchTextChanged(string value) => Rebuild();
    partial void OnSelectedConsoleChanged(string value) => Rebuild();
    partial void OnSelectedGenreChanged(string value) => Rebuild();
    partial void OnSelectedYearChanged(string value) => Rebuild();
    partial void OnSelectedSortChanged(string value) => Rebuild();
    partial void OnFavouritesOnlyChanged(bool value) => Rebuild();
    partial void OnInstalledOnlyChanged(bool value) => Rebuild();
    partial void OnRecentlyPlayedOnlyChanged(bool value) => Rebuild();

    [RelayCommand]
    private void ClearFilters()
    {
        _suppressRebuild = true;
        SearchText = "";
        SelectedConsole = AllConsoles;
        SelectedGenre = AllGenres;
        SelectedYear = AllYears;
        FavouritesOnly = false;
        InstalledOnly = false;
        RecentlyPlayedOnly = false;
        _suppressRebuild = false;
        Rebuild();
    }

    [RelayCommand]
    private async Task Reload()
    {
        _loadedOnce = false;
        await LoadAsync();
    }

    public override async void OnActivated()
    {
        // Re-evaluate every activation so the developer state picker in
        // Settings can be previewed immediately.
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var devState = _services.Library.DevState;

        HasError = false;
        IsOffline = false;
        IsLoading = true;
        ShowContent = false;
        IsLibraryEmpty = false;
        IsNoResults = false;

        if (devState == DevScreenState.Loading)
            return; // stay in the skeleton state until the override is lifted

        if (!_loadedOnce)
        {
            await _services.Library.SimulateLoadAsync();
            _loadedOnce = true;
        }

        IsLoading = false;

        switch (devState)
        {
            case DevScreenState.Error:
                HasError = true;
                return;
            case DevScreenState.Offline:
                IsOffline = true;
                return;
            case DevScreenState.Empty:
                IsLibraryEmpty = true;
                return;
        }

        Rebuild();
    }

    private void Rebuild()
    {
        if (_suppressRebuild || IsLoading || HasError || IsOffline)
            return;

        var games = _services.Library.Games.AsEnumerable();

        if (_services.Library.DevState == DevScreenState.Empty)
            games = Enumerable.Empty<Game>();

        var isLibraryEmpty = !games.Any();
        var filter = CurrentFilter;

        VisibleGames.Clear();
        foreach (var game in filter.Apply(games, DateTime.Now))
            VisibleGames.Add(game);

        RebuildInstalledStoreGames(filter);

        IsLibraryEmpty = isLibraryEmpty && !HasInstalledStoreGames;
        IsNoResults = !isLibraryEmpty && VisibleGames.Count == 0 && !HasInstalledStoreGames;
        ShowContent = VisibleGames.Count > 0 || HasInstalledStoreGames;
        var total = VisibleGames.Count + InstalledStoreGames.Count;
        GameCountText = total == 1 ? "1 game" : $"{total} games";
    }

    /// <summary>
    /// Installed/local store games, filtered by the same search box and favourites
    /// chip. Store entries have no console/genre/year, so those filters hide the
    /// section instead of pretending to match.
    /// </summary>
    private void RebuildInstalledStoreGames(LibraryFilter filter)
    {
        InstalledStoreGames.Clear();

        if (_services.Library.DevState != DevScreenState.Empty)
        {
            foreach (var game in filter.ApplyToStoreGames(_services.Stores.Games))
                InstalledStoreGames.Add(game);
        }

        HasInstalledStoreGames = InstalledStoreGames.Count > 0;
        InstalledStoreCountText = InstalledStoreGames.Count == 1
            ? "1 installed game from your stores"
            : $"{InstalledStoreGames.Count} installed games from your stores";
    }
}
