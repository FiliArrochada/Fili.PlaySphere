using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.ViewModels.Dialogs;

namespace Fili.PlaySphere.ViewModels;

public partial class CollectionDetailsViewModel : PageViewModel
{
    private readonly AppServices _services;

    public CollectionDetailsViewModel(AppServices services, GameCollection collection)
    {
        _services = services;
        Collection = collection;
        SortOptions = new ObservableCollection<string>
        {
            "Custom order", "Title A–Z", "Release year", "Recently played"
        };
        _selectedSort = SortOptions[0];
        Rebuild();
    }

    public override string Title => Collection.Name;

    public GameCollection Collection { get; }
    public bool IsEditable => !Collection.IsBuiltIn;

    public ObservableCollection<Game> Games { get; } = new();
    public ObservableCollection<string> SortOptions { get; }

    [ObservableProperty] private string _selectedSort;
    [ObservableProperty] private bool _isEmpty;
    [ObservableProperty] private string _countText = "";

    partial void OnSelectedSortChanged(string value) => Rebuild();

    public override void OnActivated() => Rebuild();

    private void Rebuild()
    {
        var games = _services.Library.GamesForCollection(Collection).AsEnumerable();

        games = SelectedSort switch
        {
            "Title A–Z" => games.OrderBy(g => g.Title),
            "Release year" => games.OrderBy(g => g.ReleaseYear),
            "Recently played" => games.OrderByDescending(g => g.LastPlayed ?? DateTime.MinValue),
            _ => games // custom = insertion order
        };

        Games.Clear();
        foreach (var game in games)
            Games.Add(game);

        IsEmpty = Games.Count == 0;
        CountText = Games.Count == 1 ? "1 game" : $"{Games.Count} games";
    }

    [RelayCommand]
    private async Task EditMetadata()
    {
        if (!IsEditable)
            return;
        var result = await _services.Dialogs.ShowAsync(
            new CollectionEditDialogViewModel(Collection.Name, Collection.Description));
        if (result == null)
            return;
        Collection.Name = result.Name;
        Collection.Description = result.Description;
        Collection.LastUpdated = DateTime.Now;
        OnPropertyChanged(nameof(Title));
    }

    [RelayCommand]
    private async Task AddGames()
    {
        if (!IsEditable)
            return;
        var candidates = _services.Library.Games
            .Where(g => !Collection.GameIds.Contains(g.Id))
            .OrderBy(g => g.Title);
        var picked = await _services.Dialogs.ShowAsync(new SelectGamesDialogViewModel(candidates));
        if (picked == null || picked.Count == 0)
            return;
        foreach (var game in picked)
            _services.Library.AddToCollection(Collection, game);
        Rebuild();
    }

    [RelayCommand]
    private async Task RemoveGame(Game? game)
    {
        if (game == null || !IsEditable)
            return;
        var confirmed = await _services.Dialogs.ConfirmAsync(
            "Remove from collection?",
            $"“{game.Title}” will be removed from “{Collection.Name}”. It stays in your library.",
            "Remove");
        if (!confirmed)
            return;
        _services.Library.RemoveFromCollection(Collection, game);
        Rebuild();
    }
}
