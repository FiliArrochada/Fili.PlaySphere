using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.ViewModels;

namespace Fili.PlaySphere.Views;

/// <summary>
/// View-only code-behind: responsive width classes, scrim dismissal, keyboard shortcuts and the
/// drawer's nav menus. All business logic stays in MainViewModel.
/// </summary>
public partial class MainView : UserControl
{
    private const double CompactMax = 720;
    private const double MediumMax = 1160;

    private MainViewModel? _subscribed;
    private INotifyPropertyChanged? _subscribedDialogs;
    private Control? _activeOverlay;
    private IInputElement? _focusBeforeOverlay;
    private bool _syncingNav;
    private bool _syncQueued;

    public MainView()
    {
        InitializeComponent();
        SizeChanged += OnShellSizeChanged;
        AddHandler(KeyDownEvent, OnShellKeyDown, RoutingStrategies.Tunnel);

        MoreScrim.PointerPressed += (_, _) => ViewModel?.ToggleMoreMenuCommand.Execute(null);
        NotificationsScrim.PointerPressed += (_, _) => ViewModel?.ToggleNotificationsCommand.Execute(null);
        DialogScrim.PointerPressed += (_, _) => ViewModel?.Dialogs.DismissTop();

        foreach (var tree in NavTrees)
        {
            tree.AddHandler(TappedEvent, OnNavTapped, RoutingStrategies.Bubble, handledEventsToo: true);
            tree.AddHandler(KeyDownEvent, OnNavKeyDown, RoutingStrategies.Bubble, handledEventsToo: true);
            tree.SelectionChanged += (_, _) => QueueNavSync();
            tree.ContainerPrepared += (_, _) => QueueNavSync();
        }
    }

    private MainViewModel? ViewModel => DataContext as MainViewModel;

    private TreeView[] NavTrees => [LibraryNav, StoresNav, ManageNav, LinksNav, MoreNav];

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        // File pickers need the TopLevel; it exists once we're in the tree.
        ViewModel?.AttachTopLevel(TopLevel.GetTopLevel(this));
        QueueNavSync();
        UpdateOverlayFocus();
    }

    protected override void OnDataContextChanged(System.EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_subscribed != null)
        {
            _subscribed.PropertyChanged -= OnShellPropertyChanged;
            foreach (var item in _subscribed.NavItems)
                item.PropertyChanged -= OnNavItemChanged;
        }
        if (_subscribedDialogs != null)
            _subscribedDialogs.PropertyChanged -= OnDialogsPropertyChanged;
        _subscribed = ViewModel;
        if (_subscribed != null)
        {
            _subscribed.PropertyChanged += OnShellPropertyChanged;
            foreach (var item in _subscribed.NavItems)
                item.PropertyChanged += OnNavItemChanged;
            _subscribedDialogs = _subscribed.Dialogs as INotifyPropertyChanged;
            if (_subscribedDialogs != null)
                _subscribedDialogs.PropertyChanged += OnDialogsPropertyChanged;
        }
        QueueNavSync();
        UpdateOverlayFocus();
    }

    private void OnShellPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.IsMoreMenuOpen) or nameof(MainViewModel.IsNotificationsOpen))
            UpdateOverlayFocus();
    }

    private void OnDialogsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(IDialogService.HasOpenDialog) or nameof(IDialogService.TopDialog))
            UpdateOverlayFocus();
    }

    private void UpdateOverlayFocus()
    {
        var vm = ViewModel;
        Control? overlay = vm?.Dialogs.HasOpenDialog == true
            ? DialogHost
            : vm?.IsMoreMenuOpen == true ? MoreSheet : null;

        if (ReferenceEquals(overlay, _activeOverlay))
        {
            if (overlay == DialogHost)
                Dispatcher.UIThread.Post(() => FocusFirstInOverlay(DialogHost));
            return;
        }

        _activeOverlay = overlay;
        if (overlay is not null)
        {
            _focusBeforeOverlay ??= TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
            Dispatcher.UIThread.Post(() => FocusFirstInOverlay(overlay));
            return;
        }

        var previous = _focusBeforeOverlay as Control;
        _focusBeforeOverlay = null;
        Dispatcher.UIThread.Post(() =>
        {
            if (previous is { IsEffectivelyVisible: true, IsEnabled: true, Focusable: true } && previous.Focus())
                return;

            FocusableControls(this).FirstOrDefault()?.Focus();
        });
    }

    private static void FocusFirstInOverlay(Control overlay)
    {
        var first = FocusableControls(overlay).FirstOrDefault();
        (first ?? overlay).Focus();
    }

    private static List<Control> FocusableControls(Control overlay)
    {
        var controls = overlay.GetVisualDescendants().OfType<Control>()
            .Where(control => control.Focusable && control.IsEffectivelyVisible && control.IsEnabled)
            .ToList();
        return controls;
    }

    private bool KeepTabWithinOverlay(KeyEventArgs e)
    {
        if (_activeOverlay is not { } overlay)
            return false;

        var controls = FocusableControls(overlay);
        if (controls.Count == 0)
        {
            overlay.Focus();
            e.Handled = true;
            return true;
        }

        var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Control;
        var index = controls.IndexOf(focused!);
        var backwards = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        var next = backwards
            ? index <= 0 ? controls.Count - 1 : index - 1
            : index < 0 || index == controls.Count - 1 ? 0 : index + 1;
        controls[next].Focus();
        e.Handled = true;
        return true;
    }

    private void OnNavItemChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(NavItem.IsSelected))
            QueueNavSync();
    }

    // ===== Drawer nav menus =====
    //
    // The drawer is the theme's MudNavMenu (`nav` on a TreeView). A TreeView selects the row a
    // pointer presses or an arrow key reaches, but a nav menu's active link is the section on
    // screen, and a row such as Quit must not run because focus passed over it. So a row runs
    // on a tap, Enter or Space, and the selection always snaps back to the section that is
    // open: the NavItem whose IsSelected the view model set.

    private void OnNavTapped(object? sender, TappedEventArgs e) => Activate(e.Source);

    private void OnNavKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Space && Activate(e.Source))
            e.Handled = true;
    }

    private bool Activate(object? source)
    {
        if (ViewModel is not { } vm || source is not Control control)
            return false;
        var row = control as TreeViewItem ?? control.FindAncestorOfType<TreeViewItem>();
        switch (row?.DataContext)
        {
            // A group's row (Stores) carries the shell's DataContext and only folds.
            case NavItem item when row.ItemCount == 0:
                vm.SelectSectionCommand.Execute(item);
                break;
            case GameStore store:
                AppCommands.OpenStore.Execute(store);
                break;
            case SidebarAction action:
                action.Execute();
                break;
            default:
                return false;
        }
        QueueNavSync();
        return true;
    }

    private void QueueNavSync()
    {
        if (_syncingNav || _syncQueued)
            return;
        _syncQueued = true;
        Dispatcher.UIThread.Post(SyncNavSelection);
    }

    private void SyncNavSelection()
    {
        _syncQueued = false;
        _syncingNav = true;
        try
        {
            foreach (var tree in NavTrees)
            {
                var active = FindActive(tree.Items);
                if (!Equals(tree.SelectedItem, active))
                    tree.SelectedItem = active;
            }
        }
        finally
        {
            _syncingNav = false;
        }
    }

    private static object? FindActive(IEnumerable items)
    {
        foreach (var item in items)
        {
            if (item is NavItem { IsSelected: true })
                return item;
            if (item is TreeViewItem group && FindActive(group.Items) is { } nested)
                return nested;
        }
        return null;
    }

    // ===== Shell =====

    private void OnShellSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        var width = e.NewSize.Width;
        Classes.Set("compact", width < CompactMax);
        Classes.Set("medium", width is >= CompactMax and < MediumMax);
        Classes.Set("wide", width >= MediumMax);
    }

    private void OnShellKeyDown(object? sender, KeyEventArgs e)
    {
        if (ViewModel is not { } vm)
            return;

        if (e.Key == Key.Tab && KeepTabWithinOverlay(e))
            return;

        // Escape: close topmost overlay, otherwise navigate back.
        if (e.Key == Key.Escape)
        {
            if (vm.Dialogs.HasOpenDialog)
            {
                vm.Dialogs.DismissTop();
                e.Handled = true;
            }
            else if (vm.IsNotificationsOpen || vm.IsMoreMenuOpen)
            {
                vm.IsNotificationsOpen = false;
                vm.IsMoreMenuOpen = false;
                e.Handled = true;
            }
            else if (vm.Navigation.CanGoBack)
            {
                vm.GoBackCommand.Execute(null);
                e.Handled = true;
            }
        }
        // Ctrl+K: global search.
        else if (e.Key == Key.K && e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            vm.OpenSearchCommand.Execute(null);
            e.Handled = true;
        }
    }
}
