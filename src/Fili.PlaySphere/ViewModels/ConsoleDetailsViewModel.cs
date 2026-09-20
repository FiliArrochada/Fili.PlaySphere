using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;

namespace Fili.PlaySphere.ViewModels;

public partial class ConsoleDetailsViewModel : PageViewModel
{
    private readonly AppServices _services;

    public ConsoleDetailsViewModel(AppServices services, ConsolePlatform console)
    {
        _services = services;
        Console = console;
        SortOptions = new ObservableCollection<string>
        {
            "Title A–Z", "Release year", "Recently played", "Most played"
        };
        _selectedSort = SortOptions[0];
        Refresh();
    }

    public override string Title => Console.Name;

    public ConsolePlatform Console { get; }

    public ObservableCollection<Game> InstalledGames { get; } = new();
    public ObservableCollection<Game> FavouriteGames { get; } = new();
    public ObservableCollection<Game> RecentlyPlayed { get; } = new();
    public ObservableCollection<Game> AllGames { get; } = new();
    public ObservableCollection<string> SortOptions { get; }

    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private string _selectedSort;
    [ObservableProperty] private bool _hasNoResults;

    [ObservableProperty] private string _gamesStat = "";
    [ObservableProperty] private string _installedStat = "";
    [ObservableProperty] private string _favouriteStat = "";
    [ObservableProperty] private string _playtimeStat = "";

    partial void OnSearchTextChanged(string value) => RebuildGrid();
    partial void OnSelectedSortChanged(string value) => RebuildGrid();

    public override void OnActivated() => Refresh();

    private void Refresh()
    {
        var games = _services.Library.GamesForConsole(Console.Id).ToList();

        GamesStat = games.Count.ToString();
        InstalledStat = games.Count(g => g.IsInstalled).ToString();
        FavouriteStat = games.Count(g => g.IsFavourite).ToString();
        PlaytimeStat = $"{games.Sum(g => g.PlaytimeMinutes) / 60}h";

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

        games = SelectedSort switch
        {
            "Release year" => games.OrderBy(g => g.ReleaseYear),
            "Recently played" => games.OrderByDescending(g => g.LastPlayed ?? DateTime.MinValue),
            "Most played" => games.OrderByDescending(g => g.PlaytimeMinutes),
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
