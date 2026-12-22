using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.Translations;
using Fili.PlaySphere.ViewModels.Dialogs;

namespace Fili.PlaySphere.ViewModels;

/// <summary>A collection sort: <see cref="Value"/> drives the order, <see cref="Label"/> is shown.</summary>
public sealed record CollectionSortOption(string Value, string Label);

public partial class CollectionDetailsViewModel : PageViewModel
{
    private const string SortCustom = "Custom";
    private const string SortTitle = "Title";
    private const string SortYear = "Year";
    private const string SortRecent = "Recent";

    private readonly AppServices _services;

    public CollectionDetailsViewModel(AppServices services, GameCollection collection)
    {
        _services = services;
        Collection = collection;
        SortOptions = new ObservableCollection<CollectionSortOption>(BuildSortOptions());
        _selectedSort = SortOptions[0];
        Rebuild();
    }

    private ITranslations T => _services.Localizer.Current;

    public override string Title => Collection.Name;

    public GameCollection Collection { get; }
    public bool IsEditable => !Collection.IsBuiltIn;

    public ObservableCollection<Game> Games { get; } = new();
    public ObservableCollection<CollectionSortOption> SortOptions { get; }

    [ObservableProperty] private CollectionSortOption _selectedSort;
    [ObservableProperty] private bool _isEmpty;

    public string CountText => string.Format(
        Games.Count == 1 ? T.CollectionDetails_GameCount_One : T.CollectionDetails_GameCount_Many,
        Games.Count);

    partial void OnSelectedSortChanged(CollectionSortOption value) => Rebuild();

    public override void OnActivated() => Rebuild();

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

    private CollectionSortOption[] BuildSortOptions() => new[]
    {
        new CollectionSortOption(SortCustom, T.CollectionDetails_SortCustomOrder),
        new CollectionSortOption(SortTitle, T.CollectionDetails_SortTitleAZ),
        new CollectionSortOption(SortYear, T.CollectionDetails_SortReleaseYear),
        new CollectionSortOption(SortRecent, T.Common_RecentlyPlayed),
    };

    private void Rebuild()
    {
        var games = _services.Library.GamesForCollection(Collection).AsEnumerable();

        games = SelectedSort?.Value switch
        {
            SortTitle => games.OrderBy(g => g.Title),
            SortYear => games.OrderBy(g => g.ReleaseYear),
            SortRecent => games.OrderByDescending(g => g.LastPlayed ?? DateTime.MinValue),
            _ => games // custom = insertion order
        };

        Games.Clear();
        foreach (var game in games)
            Games.Add(game);

        IsEmpty = Games.Count == 0;
        OnPropertyChanged(nameof(CountText));
    }

    [RelayCommand]
    private async Task EditMetadata()
    {
        if (!IsEditable)
            return;
        var result = await _services.Dialogs.ShowAsync(
            new CollectionEditDialogViewModel(T, Collection.Name, Collection.Description));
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
        var picked = await _services.Dialogs.ShowAsync(new SelectGamesDialogViewModel(candidates, T));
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
            T.CollectionDetails_RemoveConfirmTitle,
            string.Format(T.CollectionDetails_RemoveConfirmMessage, game.Title, Collection.Name),
            T.CollectionDetails_Remove);
        if (!confirmed)
            return;
        _services.Library.RemoveFromCollection(Collection, game);
        Rebuild();
    }
}
