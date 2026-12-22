using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.Translations;

namespace Fili.PlaySphere.ViewModels;

/// <summary>
/// A choice in a filter or sort drop-down: the value the filtering compares, which never changes,
/// and the label shown in the UI language, which follows a language change.
/// </summary>
public sealed class FilterOption : ObservableObject
{
    private readonly Func<ITranslations, string> _label;
    private string _text;

    public FilterOption(string value, Func<ITranslations, string> label, ITranslations language)
    {
        Value = value;
        _label = label;
        _text = label(language);
    }

    /// <summary>An option whose label is its value: data such as a console name or a genre.</summary>
    public static FilterOption Data(string value, ITranslations language) => new(value, _ => value, language);

    public string Value { get; }

    public string Label
    {
        get => _text;
        private set => SetProperty(ref _text, value);
    }

    /// <summary>Rewrites the label in <paramref name="language"/>.</summary>
    public void Relabel(ITranslations language) => Label = _label(language);

    public override string ToString() => Label;
}

public partial class LibraryViewModel : PageViewModel
{
    public const string AllConsoles = LibraryFilter.AllConsoles;
    public const string AllGenres = LibraryFilter.AllGenres;
    public const string AllYears = LibraryFilter.AllYears;

    /// <summary>The label of each of <see cref="LibraryFilter.SortOptions"/>, by value.</summary>
    private static readonly Dictionary<string, Func<ITranslations, string>> SortLabels = new()
    {
        ["Title A–Z"] = t => t.Library_SortTitleAZ,
        ["Title Z–A"] = t => t.Library_SortTitleZA,
        ["Recently played"] = t => t.Common_RecentlyPlayed,
        ["Recently added"] = t => t.Library_SortRecentlyAdded,
        ["Release year"] = t => t.Library_SortReleaseYear,
        ["Most played"] = t => t.Library_SortMostPlayed,
    };

    private readonly AppServices _services;
    private bool _loadedOnce;
    private bool _suppressRebuild;
    private int? _gameCount;
    private int _installedStoreCount;

    public LibraryViewModel(AppServices services)
    {
        _services = services;
        var language = services.Localizer.Current;

        ConsoleOptions = new ObservableCollection<FilterOption>(
            new[] { new FilterOption(AllConsoles, t => t.Library_AllConsoles, language) }
                .Concat(services.Library.Consoles.Select(c => FilterOption.Data(c.Name, language))));
        GenreOptions = new ObservableCollection<FilterOption>(
            new[] { new FilterOption(AllGenres, t => t.Library_AllGenres, language) }
                .Concat(services.Library.Games
                    .SelectMany(g => g.Genres).Distinct().OrderBy(g => g)
                    .Select(g => FilterOption.Data(g, language))));
        YearOptions = new ObservableCollection<FilterOption>(
            new[] { new FilterOption(AllYears, t => t.Library_AllYears, language) }
                .Concat(new[] { 1980, 1990, 2000 }.Select(decade =>
                    new FilterOption($"{decade}s", t => string.Format(t.Library_Decade, decade), language))));
        SortOptions = new ObservableCollection<FilterOption>(
            LibraryFilter.SortOptions.Select(value =>
                new FilterOption(value, SortLabels.TryGetValue(value, out var label) ? label : _ => value, language)));

        _selectedConsole = ConsoleOptions[0];
        _selectedGenre = GenreOptions[0];
        _selectedYear = YearOptions[0];
        _selectedSort = SortOptions[0];

        // Store imports land asynchronously (backend probe, folder scans), so the
        // library re-reads them whenever that collection changes.
        services.Stores.Games.CollectionChanged += (_, _) => Rebuild();
    }

    private ITranslations T => _services.Localizer.Current;

    public override string Title => T.Library_Title;

    public ObservableCollection<Game> VisibleGames { get; } = new();

    /// <summary>
    /// Installed games from the real store backends (Steam/Epic/GOG/Amazon plus
    /// folder imports), listed in the library the way Heroic does rather than only
    /// under Stores. Console/ROM games stay in <see cref="VisibleGames"/>.
    /// </summary>
    public ObservableCollection<StoreGame> InstalledStoreGames { get; } = new();

    [ObservableProperty]
    private bool _hasInstalledStoreGames;

    public string InstalledStoreCountText => string.Format(
        _installedStoreCount == 1 ? T.Library_InstalledStoreCount_One : T.Library_InstalledStoreCount_Many,
        _installedStoreCount);

    public ObservableCollection<FilterOption> ConsoleOptions { get; }
    public ObservableCollection<FilterOption> GenreOptions { get; }
    public ObservableCollection<FilterOption> YearOptions { get; }
    public ObservableCollection<FilterOption> SortOptions { get; }

    // ---- display state ----
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private bool _hasError;
    [ObservableProperty] private bool _isOffline;
    [ObservableProperty] private bool _isLibraryEmpty;
    [ObservableProperty] private bool _isNoResults;
    [ObservableProperty] private bool _showContent;

    /// <summary>Empty until the library has been counted once.</summary>
    public string GameCountText => _gameCount is not { } count ? ""
        : string.Format(count == 1 ? T.Library_GameCount_One : T.Library_GameCount_Many, count);

    // ---- view mode ----
    [ObservableProperty] private bool _isGridMode = true;

    [RelayCommand]
    private void SetGridMode() => IsGridMode = true;

    [RelayCommand]
    private void SetListMode() => IsGridMode = false;

    // ---- filters ----
    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private FilterOption? _selectedConsole;
    [ObservableProperty] private FilterOption? _selectedGenre;
    [ObservableProperty] private FilterOption? _selectedYear;
    [ObservableProperty] private FilterOption? _selectedSort;
    [ObservableProperty] private bool _favouritesOnly;
    [ObservableProperty] private bool _installedOnly;
    [ObservableProperty] private bool _recentlyPlayedOnly;

    private LibraryFilter CurrentFilter => new()
    {
        SearchText = SearchText,
        Console = SelectedConsole?.Value ?? AllConsoles,
        Genre = SelectedGenre?.Value ?? AllGenres,
        Year = SelectedYear?.Value ?? AllYears,
        Sort = SelectedSort?.Value ?? LibraryFilter.SortOptions[0],
        FavouritesOnly = FavouritesOnly,
        InstalledOnly = InstalledOnly,
        RecentlyPlayedOnly = RecentlyPlayedOnly,
    };

    partial void OnSearchTextChanged(string value) => Rebuild();
    partial void OnSelectedConsoleChanged(FilterOption? value) => Rebuild();
    partial void OnSelectedGenreChanged(FilterOption? value) => Rebuild();
    partial void OnSelectedYearChanged(FilterOption? value) => Rebuild();
    partial void OnSelectedSortChanged(FilterOption? value) => Rebuild();
    partial void OnFavouritesOnlyChanged(bool value) => Rebuild();
    partial void OnInstalledOnlyChanged(bool value) => Rebuild();
    partial void OnRecentlyPlayedOnlyChanged(bool value) => Rebuild();

    [RelayCommand]
    private void ClearFilters()
    {
        _suppressRebuild = true;
        SearchText = "";
        SelectedConsole = ConsoleOptions[0];
        SelectedGenre = GenreOptions[0];
        SelectedYear = YearOptions[0];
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

    /// <summary>The drop-downs' labels are written in a language when built.</summary>
    protected override void OnLanguageChanged()
    {
        var language = T;
        foreach (var option in ConsoleOptions.Concat(GenreOptions).Concat(YearOptions).Concat(SortOptions))
            option.Relabel(language);
        base.OnLanguageChanged();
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
        _gameCount = VisibleGames.Count + InstalledStoreGames.Count;
        OnPropertyChanged(nameof(GameCountText));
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
        _installedStoreCount = InstalledStoreGames.Count;
        OnPropertyChanged(nameof(InstalledStoreCountText));
    }
}
