using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.Translations;

namespace Fili.PlaySphere.ViewModels;

/// <summary>A console game sort: <see cref="Value"/> drives the order, <see cref="Label"/> is shown.</summary>
public sealed record ConsoleSortOption(string Value, string Label);

public partial class ConsoleDetailsViewModel : PageViewModel
{
    private const string SortTitle = "Title";
    private const string SortYear = "Year";
    private const string SortRecent = "Recent";
    private const string SortMostPlayed = "MostPlayed";

    private readonly AppServices _services;
    private int _playtimeHours;

    public ConsoleDetailsViewModel(AppServices services, ConsolePlatform console)
    {
        _services = services;
        Console = console;
        SortOptions = new ObservableCollection<ConsoleSortOption>(BuildSortOptions());
        _selectedSort = SortOptions[0];
        Refresh();
    }

    private ITranslations T => _services.Localizer.Current;

    public override string Title => Console.Name;

    public ConsolePlatform Console { get; }

    public ObservableCollection<Game> InstalledGames { get; } = new();
    public ObservableCollection<Game> FavouriteGames { get; } = new();
    public ObservableCollection<Game> RecentlyPlayed { get; } = new();
    public ObservableCollection<Game> AllGames { get; } = new();
    public ObservableCollection<ConsoleSortOption> SortOptions { get; }

    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private ConsoleSortOption _selectedSort;
    [ObservableProperty] private bool _hasNoResults;

    [ObservableProperty] private string _gamesStat = "";
    [ObservableProperty] private string _installedStat = "";
    [ObservableProperty] private string _favouriteStat = "";

    public string PlaytimeStat => string.Format(T.ConsoleDetails_PlaytimeHours, _playtimeHours);

    partial void OnSearchTextChanged(string value) => RebuildGrid();
    partial void OnSelectedSortChanged(ConsoleSortOption value) => RebuildGrid();

    public override void OnActivated() => Refresh();

    protected override void OnLanguageChanged()
    {
        var selected = SelectedSort?.Value;
        var options = BuildSortOptions();
        SortOptions.Clear();
        foreach (var option in options)
            SortOptions.Add(option);
        SelectedSort = SortOptions.FirstOrDefault(o => o.Value == selected) ?? SortOptions[0];
        base.OnLanguageChanged();
    }

    private ConsoleSortOption[] BuildSortOptions() => new[]
    {
        new ConsoleSortOption(SortTitle, T.ConsoleDetails_SortTitleAZ),
        new ConsoleSortOption(SortYear, T.ConsoleDetails_SortReleaseYear),
        new ConsoleSortOption(SortRecent, T.Common_RecentlyPlayed),
        new ConsoleSortOption(SortMostPlayed, T.ConsoleDetails_SortMostPlayed),
    };

    private void Refresh()
    {
        var games = _services.Library.GamesForConsole(Console.Id).ToList();

        GamesStat = games.Count.ToString();
        InstalledStat = games.Count(g => g.IsInstalled).ToString();
        FavouriteStat = games.Count(g => g.IsFavourite).ToString();
        _playtimeHours = games.Sum(g => g.PlaytimeMinutes) / 60;
        OnPropertyChanged(nameof(PlaytimeStat));

        Fill(InstalledGames, games.Where(g => g.IsInstalled).Take(8));
        Fill(FavouriteGames, games.Where(g => g.IsFavourite).Take(8));
        Fill(RecentlyPlayed, games.Where(g => g.LastPlayed != null)
            .OrderByDescending(g => g.LastPlayed).Take(8));

        RebuildGrid();
    }

    private void RebuildGrid()
    {
        var games = _services.Library.GamesForConsole(Console.Id);

        if (!string.IsNullOrWhiteSpace(SearchText))
            games = games.Where(g => g.Title.Contains(SearchText.Trim(), StringComparison.OrdinalIgnoreCase));

        games = SelectedSort?.Value switch
        {
            SortYear => games.OrderBy(g => g.ReleaseYear),
            SortRecent => games.OrderByDescending(g => g.LastPlayed ?? DateTime.MinValue),
            SortMostPlayed => games.OrderByDescending(g => g.PlaytimeMinutes),
            _ => games.OrderBy(g => g.Title)
        };

        Fill(AllGames, games);
        HasNoResults = AllGames.Count == 0;
    }

    private static void Fill(ObservableCollection<Game> target, System.Collections.Generic.IEnumerable<Game> source)
    {
        target.Clear();
        foreach (var game in source)
            target.Add(game);
    }
}
