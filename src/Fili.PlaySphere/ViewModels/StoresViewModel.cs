using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;

namespace Fili.PlaySphere.ViewModels;

/// <summary>A store plus the counts shown on its card.</summary>
public class StoreListItem
{
    public required GameStore Store { get; init; }
    public required int GameCount { get; init; }
    public required int InstalledCount { get; init; }

    public string CountsText => GameCount switch
    {
        0 => "No games yet",
        1 => $"1 game · {InstalledCount} installed",
        _ => $"{GameCount} games · {InstalledCount} installed"
    };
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

    public override string Title => "Stores";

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

    private void OnGamesChanged(object? sender, NotifyCollectionChangedEventArgs e) => Rebuild();

    private void Rebuild()
    {
        var stores = _services.Stores;

        Items.Clear();
        foreach (var store in stores.Stores)
        {
            var games = stores.GamesForStore(store.Id).ToList();
            Items.Add(new StoreListItem
            {
                Store = store,
                GameCount = games.Count,
                InstalledCount = games.Count(g => g.IsInstalled)
            });
        }

        ConnectedStat = $"{stores.Stores.Count(s => s.IsConnected)}/{stores.Stores.Count}";
        GamesStat = stores.Games.Count.ToString();
        InstalledStat = stores.Games.Count(g => g.IsInstalled).ToString();
    }
}
