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
        previous.OnActivated();
        OnPropertyChanged(nameof(CanGoBack));
    }
}
