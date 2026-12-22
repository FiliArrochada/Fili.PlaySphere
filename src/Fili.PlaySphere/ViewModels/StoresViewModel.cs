using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.Translations;

namespace Fili.PlaySphere.ViewModels;

/// <summary>A store plus the counts shown on its card.</summary>
public class StoreListItem
{
    public required GameStore Store { get; init; }
    public required int GameCount { get; init; }
    public required int InstalledCount { get; init; }

    /// <summary>The language the counts are written in.</summary>
    public required ITranslations Language { get; init; }

    public string CountsText
    {
        get
        {
            var t = Language;
            return GameCount switch
            {
                0 => t.Stores_NoGamesYet,
                1 => string.Format(t.Stores_Counts_One, GameCount, InstalledCount),
                _ => string.Format(t.Stores_Counts_Many, GameCount, InstalledCount)
            };
        }
    }
}

public partial class StoresViewModel : PageViewModel
{
    private readonly AppServices _services;

    public StoresViewModel(AppServices services)
    {
        _services = services;
        services.Stores.Games.CollectionChanged += OnGamesChanged;
        foreach (var store in services.Stores.Stores)
            store.PropertyChanged += (_, _) => Rebuild();
        Rebuild();
    }

    public override string Title => _services.Localizer.Current.Common_Stores;

    public ObservableCollection<StoreListItem> Items { get; } = new();

    [ObservableProperty] private string _connectedStat = "0";
    [ObservableProperty] private string _gamesStat = "0";
    [ObservableProperty] private string _installedStat = "0";

    public override async void OnActivated()
    {
        Rebuild();
        // Probe the real backends once (idempotent); cards update as results land.
        await _services.Stores.DetectBackendsAsync();
    }

    /// <summary>The cards' counts are written in a language when built, so they are built again.</summary>
    protected override void OnLanguageChanged()
    {
        Rebuild();
        base.OnLanguageChanged();
    }

    private void OnGamesChanged(object? sender, NotifyCollectionChangedEventArgs e) => Rebuild();

    private void Rebuild()
    {
        var stores = _services.Stores;
        var language = _services.Localizer.Current;

        Items.Clear();
        foreach (var store in stores.Stores)
        {
            var games = stores.GamesForStore(store.Id).ToList();
            Items.Add(new StoreListItem
            {
                Store = store,
                GameCount = games.Count,
                InstalledCount = games.Count(g => g.IsInstalled),
                Language = language
            });
        }

        ConnectedStat = $"{stores.Stores.Count(s => s.IsConnected)}/{stores.Stores.Count}";
        GamesStat = stores.Games.Count.ToString();
        InstalledStat = stores.Games.Count(g => g.IsInstalled).ToString();
    }
}
