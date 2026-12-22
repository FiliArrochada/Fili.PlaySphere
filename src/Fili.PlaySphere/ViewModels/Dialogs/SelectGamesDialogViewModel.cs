using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Translations;

namespace Fili.PlaySphere.ViewModels.Dialogs;

public partial class SelectableGame : ObservableObject
{
    public required Game Game { get; init; }

    [ObservableProperty]
    private bool _isSelected;
}

/// <summary>Pick games to add to a collection.</summary>
public partial class SelectGamesDialogViewModel : DialogViewModel<IReadOnlyList<Game>>
{
    private readonly List<SelectableGame> _all;
    private readonly ITranslations _t;

    /// <param name="candidates">The games that can be picked.</param>
    /// <param name="translations">
    /// The UI language, from the caller's <c>Localizer.Current</c>; a dialog is never open across a
    /// language change.
    /// </param>
    public SelectGamesDialogViewModel(IEnumerable<Game> candidates, ITranslations translations)
    {
        _t = translations;
        _all = candidates.Select(g => new SelectableGame { Game = g }).ToList();
        foreach (var item in _all)
            item.PropertyChanged += (_, _) => OnPropertyChanged(nameof(SelectionSummary));
        Items = new ObservableCollection<SelectableGame>(_all);
    }

    public ObservableCollection<SelectableGame> Items { get; }

    public string SelectionSummary
    {
        get
        {
            var count = _all.Count(i => i.IsSelected);
            return count == 0 ? _t.SelectGamesDialog_NoGamesSelected : string.Format(_t.SelectGamesDialog_SelectedCount, count);
        }
    }

    [ObservableProperty]
    private string _filter = "";

    partial void OnFilterChanged(string value)
    {
        Items.Clear();
        foreach (var item in _all.Where(i =>
                     string.IsNullOrWhiteSpace(value) ||
                     i.Game.Title.Contains(value, System.StringComparison.OrdinalIgnoreCase)))
            Items.Add(item);
    }

    [RelayCommand]
    private void Add() => Close(_all.Where(i => i.IsSelected).Select(i => i.Game).ToList());

    [RelayCommand]
    private void Cancel() => Close(null);
}
