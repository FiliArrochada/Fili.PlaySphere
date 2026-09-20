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
    public const string AllConsoles = "All consoles";
    public const string AllGenres = "All genres";
    public const string AllYears = "All years";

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
        SortOptions = new ObservableCollection<string>
        {
            "Title A–Z", "Title Z–A", "Recently played", "Recently added", "Release year", "Most played"
        };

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

        if (!string.IsNullOrWhiteSpace(SearchText))
            games = games.Where(g => g.Title.Contains(SearchText.Trim(), StringComparison.OrdinalIgnoreCase));
        if (SelectedConsole != AllConsoles)
            games = games.Where(g => g.ConsoleName == SelectedConsole);
        if (SelectedGenre != AllGenres)
            games = games.Where(g => g.Genres.Contains(SelectedGenre));
        if (SelectedYear != AllYears)
        {
            var decade = int.Parse(SelectedYear[..4]);
            games = games.Where(g => g.ReleaseYear >= decade && g.ReleaseYear < decade + 10);
        }
        if (FavouritesOnly)
            games = games.Where(g => g.IsFavourite);
        if (InstalledOnly)
            games = games.Where(g => g.IsInstalled);
        if (RecentlyPlayedOnly)
            games = games.Where(g => g.LastPlayed != null && (DateTime.Now - g.LastPlayed.Value).TotalDays <= 14);

        games = SelectedSort switch
        {
            "Title Z–A" => games.OrderByDescending(g => g.Title),
            "Recently played" => games.OrderByDescending(g => g.LastPlayed ?? DateTime.MinValue),
            "Recently added" => games.OrderByDescending(g => g.AddedDate),
            "Release year" => games.OrderBy(g => g.ReleaseYear),
            "Most played" => games.OrderByDescending(g => g.PlaytimeMinutes),
            _ => games.OrderBy(g => g.Title)
        };

        VisibleGames.Clear();
        foreach (var game in games)
            VisibleGames.Add(game);

        RebuildInstalledStoreGames();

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
    private void RebuildInstalledStoreGames()
    {
        InstalledStoreGames.Clear();

        var scoped = SelectedConsole == AllConsoles &&
                     SelectedGenre == AllGenres &&
                     SelectedYear == AllYears &&
                     !RecentlyPlayedOnly;

        if (scoped && _services.Library.DevState != DevScreenState.Empty)
        {
            var games = _services.Stores.Games.Where(g => g.IsInstalled || g.IsLocal);

            if (!string.IsNullOrWhiteSpace(SearchText))
                games = games.Where(g =>
                    g.Title.Contains(SearchText.Trim(), StringComparison.OrdinalIgnoreCase));
            if (FavouritesOnly)
                games = games.Where(g => g.IsFavourite);

            foreach (var game in games.OrderBy(g => g.Title))
                InstalledStoreGames.Add(game);
        }

        HasInstalledStoreGames = InstalledStoreGames.Count > 0;
        InstalledStoreCountText = InstalledStoreGames.Count == 1
            ? "1 installed game from your stores"
            : $"{InstalledStoreGames.Count} installed games from your stores";
    }
}
