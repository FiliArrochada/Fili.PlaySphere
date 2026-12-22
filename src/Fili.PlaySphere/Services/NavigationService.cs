using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using Fili.PlaySphere.ViewModels;

namespace Fili.PlaySphere.Services;

public interface INavigationService
{
    PageViewModel? Current { get; }
    bool CanGoBack { get; }

    /// <summary>Switch to a top-level section, resetting the back stack. Section instances are kept alive so their state (filters, selection) survives.</summary>
    void GoToSection(PageViewModel section);

    /// <summary>Push a detail page on top of the current one.</summary>
    void Push(PageViewModel page);

    void GoBack();
}

public partial class NavigationService : ObservableObject, INavigationService
{
    private readonly List<PageViewModel> _backStack = new();
    private readonly Localizer _localizer;

    /// <param name="localizer">The UI language: a page shown after a change of language rereads
    /// its text, and the page on screen rereads it at once.</param>
    public NavigationService(Localizer localizer)
    {
        _localizer = localizer;
        // Both live as long as AppServices, so the handler is never left behind.
        _localizer.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Localizer.Current))
                Current?.Show(_localizer.Current);
        };
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanGoBack))]
    private PageViewModel? _current;

    public bool CanGoBack => _backStack.Count > 0;

    public void GoToSection(PageViewModel section)
    {
        if (ReferenceEquals(Current, section))
            return;
        Current?.OnDeactivated();
        _backStack.Clear();
        Current = section;
        section.Show(_localizer.Current);
        section.OnActivated();
        OnPropertyChanged(nameof(CanGoBack));
    }

    public void Push(PageViewModel page)
    {
        if (Current != null)
        {
            Current.OnDeactivated();
            _backStack.Add(Current);
        }
        Current = page;
        page.Show(_localizer.Current);
        page.OnActivated();
        OnPropertyChanged(nameof(CanGoBack));
    }

    public void GoBack()
    {
        if (_backStack.Count == 0)
            return;
        Current?.OnDeactivated();
        var previous = _backStack[^1];
        _backStack.RemoveAt(_backStack.Count - 1);
        Current = previous;
        previous.Show(_localizer.Current);
        previous.OnActivated();
        OnPropertyChanged(nameof(CanGoBack));
    }
}
