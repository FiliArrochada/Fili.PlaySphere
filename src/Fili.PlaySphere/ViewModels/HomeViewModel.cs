using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.Translations;

namespace Fili.PlaySphere.ViewModels;

public partial class HomeViewModel : PageViewModel
{
    private readonly AppServices _services;
    private bool _loaded;

    public HomeViewModel(AppServices services)
    {
        _services = services;
        _playtimeText = string.Format(T.Home_PlaytimeHours, 0);
    }

    public override string Title => T.Shell_Home;

    private ITranslations T => _services.Localizer.Current;

    protected override void OnLanguageChanged()
    {
        if (_loaded)
            Refresh();
        base.OnLanguageChanged();
    }

    [ObservableProperty]
    private bool _isLoading = true;

    public ObservableCollection<Game> ContinuePlaying { get; } = new();

    /// <summary>Installed store games PlaySphere started, latest first.</summary>
    public ObservableCollection<StoreGame> ContinuePlayingStore { get; } = new();
    public ObservableCollection<Game> RecentlyAdded { get; } = new();
    public ObservableCollection<ConsoleListItem> FavouriteConsoles { get; } = new();
    public ObservableCollection<StoreListItem> StoreSummaries { get; } = new();
    public ObservableCollection<AchievementListItem> RecentAchievements { get; } = new();

    [ObservableProperty]
    private CollectionListItem? _featuredCollection;

    [ObservableProperty]
    private DownloadTask? _activeDownload;

    public IDownloadService Downloads => _services.Downloads;

    // Library statistics
    [ObservableProperty] private string _totalGamesText = "0";
    [ObservableProperty] private string _totalConsolesText = "0";
    [ObservableProperty] private string _installedText = "0";
    [ObservableProperty] private string _playtimeText;
    [ObservableProperty] private string _achievementsText = "0";

    public override async void OnActivated()
    {
        if (_loaded)
        {
            Refresh();
            return;
        }
        _loaded = true;
        IsLoading = true;
        await Task.Delay(500); // brief, so the skeleton state is visible
        Refresh();
        IsLoading = false;
    }

    private void Refresh()
    {
        var library = _services.Library;

        Fill(ContinuePlaying, library.Games
            .Where(g => g.LastPlayed != null && g.IsInstalled)
            .OrderByDescending(g => g.LastPlayed)
            .Take(8));

        ContinuePlayingStore.Clear();
        foreach (var game in _services.Stores.Games
                     .Where(g => g.LastPlayed != null && g.IsInstalled)
                     .OrderByDescending(g => g.LastPlayed)
                     .Take(8))
            ContinuePlayingStore.Add(game);

        Fill(RecentlyAdded, library.Games
            .OrderByDescending(g => g.AddedDate)
            .Take(8));

        FavouriteConsoles.Clear();
        foreach (var console in library.Consoles
                     .OrderByDescending(c => c.IsFavourite)
                     .ThenByDescending(c => library.GamesForConsole(c.Id).Count(g => g.IsInstalled))
                     .Take(4))
        {
            var games = library.GamesForConsole(console.Id).ToList();
            FavouriteConsoles.Add(new ConsoleListItem
            {
                Localizer = _services.Localizer,
                Console = console,
                GameCount = games.Count,
                InstalledCount = games.Count(g => g.IsInstalled)
            });
        }

        StoreSummaries.Clear();
        foreach (var store in _services.Stores.Stores)
        {
            var storeGames = _services.Stores.GamesForStore(store.Id).ToList();
            StoreSummaries.Add(new StoreListItem
            {
                Store = store,
                Language = _services.Localizer.Current,
                GameCount = storeGames.Count,
                InstalledCount = storeGames.Count(g => g.IsInstalled)
            });
        }

        var featured = library.Collections.FirstOrDefault(c => c.Id == "c-multi")
                       ?? library.Collections.FirstOrDefault();
        FeaturedCollection = featured == null
            ? null
            : new CollectionListItem(featured, library.GamesForCollection(featured).ToList(), _services.Localizer);

        RecentAchievements.Clear();
        foreach (var achievement in library.Achievements
                     .Where(a => a.IsUnlocked)
                     .OrderByDescending(a => a.UnlockedDate)
                     .Take(3))
        {
            RecentAchievements.Add(new AchievementListItem
            {
                Achievement = achievement,
                Game = library.GetGame(achievement.GameId)
            });
        }

        ActiveDownload = _services.Downloads.Downloads
            .FirstOrDefault(d => d.State is DownloadState.Active or DownloadState.Queued or DownloadState.Paused);

        TotalGamesText = library.Games.Count.ToString();
        TotalConsolesText = library.Consoles.Count.ToString();
        InstalledText = library.Games.Count(g => g.IsInstalled).ToString();
        var minutes = library.Games.Sum(g => g.PlaytimeMinutes) + _services.Stores.Games.Sum(g => g.PlaytimeMinutes);
        PlaytimeText = string.Format(T.Home_PlaytimeHours, minutes / 60);
        AchievementsText = $"{library.Achievements.Count(a => a.IsUnlocked)}/{library.Achievements.Count}";
    }

    private static void Fill(ObservableCollection<Game> target, System.Collections.Generic.IEnumerable<Game> source)
    {
        target.Clear();
        foreach (var game in source)
            target.Add(game);
    }
}
