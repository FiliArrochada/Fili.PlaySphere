using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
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
    private bool _keyboardInput;
    private bool _syncingNav;
    private bool _syncQueued;

    public MainView()
    {
        InitializeComponent();
        SizeChanged += OnShellSizeChanged;
        AddHandler(KeyDownEvent, OnShellKeyDown, RoutingStrategies.Tunnel);
        AddHandler(KeyDownEvent, OnOverlayArrowKey, RoutingStrategies.Bubble);
        // Whether the last input was a key or a pointer: focus an overlay moves shows the
        // keyboard's ring only when a key opened or closed it.
        AddHandler(KeyDownEvent, (_, _) => _keyboardInput = true, RoutingStrategies.Tunnel, handledEventsToo: true);
        AddHandler(PointerPressedEvent, (_, _) => _keyboardInput = false, RoutingStrategies.Tunnel, handledEventsToo: true);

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
        UnsubscribeNavigation();
        _subscribed = ViewModel;
        SubscribeNavigation();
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

    // ===== Scroll position: each page opens where it was left =====
    //
    // Section pages are kept alive but their views are rebuilt on every visit, so the offset of
    // the page's own vertical ScrollViewer is kept on the page's view model as it is left and put
    // back once the rebuilt view has laid out far enough to hold it.

    private INotifyPropertyChanged? _navigation;
    private const int RestoreAttempts = 10;

    private void SubscribeNavigation()
    {
        _navigation = _subscribed?.Navigation as INotifyPropertyChanged;
        if (_navigation is INotifyPropertyChanging changing)
            changing.PropertyChanging += OnNavigationChanging;
        if (_navigation != null)
            _navigation.PropertyChanged += OnNavigationChanged;
    }

    private void UnsubscribeNavigation()
    {
        if (_navigation is INotifyPropertyChanging changing)
            changing.PropertyChanging -= OnNavigationChanging;
        if (_navigation != null)
            _navigation.PropertyChanged -= OnNavigationChanged;
        _navigation = null;
    }

    private void OnNavigationChanging(object? sender, PropertyChangingEventArgs e)
    {
        if (e.PropertyName == nameof(INavigationService.Current) &&
            _subscribed?.Navigation.Current is { } leaving && PageScroller() is { } scroller)
            leaving.ScrollOffset = scroller.Offset.Y;
    }

    private void OnNavigationChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(INavigationService.Current) && _subscribed?.Navigation.Current is { } page)
            Dispatcher.UIThread.Post(() => RestoreScroll(page, RestoreAttempts), DispatcherPriority.Loaded);
    }

    private void RestoreScroll(PageViewModel page, int attemptsLeft)
    {
        if (!ReferenceEquals(_subscribed?.Navigation.Current, page) || PageScroller() is not { } scroller)
            return;
        var target = page.ScrollOffset;
        var reachable = scroller.Extent.Height - scroller.Viewport.Height;
        if (target > 0 && reachable < target && attemptsLeft > 0)
        {
            // Content still arriving (a list filling in): try again after the next layout.
            Dispatcher.UIThread.Post(() => RestoreScroll(page, attemptsLeft - 1), DispatcherPriority.Background);
            return;
        }
        scroller.Offset = new Vector(scroller.Offset.X, target);
    }

    /// <summary>The current page's outermost vertical scroller, if it has one.</summary>
    private ScrollViewer? PageScroller() =>
        PageHost.GetVisualDescendants().OfType<ScrollViewer>()
            .FirstOrDefault(s => s.VerticalScrollBarVisibility != ScrollBarVisibility.Disabled);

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

    // ===== Overlays: the dialog host, the More sheet and the notifications popover =====
    //
    // An open overlay holds the keyboard: focus moves into it when it opens, Tab and Shift+Tab
    // cycle through what can take focus inside it, an arrow key (or a D-pad) moves to the
    // nearest control inside it in that direction rather than letting XYFocus leave it, and
    // focus returns to what had it before once it closes. Focus moved by a key is moved as a
    // keyboard move (NavigationMethod.Tab / Directional), so the theme's focus ring shows.

    private Control? OverlayOnTop()
    {
        var vm = ViewModel;
        if (vm is null)
            return null;
        if (vm.Dialogs.HasOpenDialog)
            return DialogHost;
        if (vm.IsMoreMenuOpen)
            return MoreSheet;
        return vm.IsNotificationsOpen ? NotificationsSheet : null;
    }

    private NavigationMethod OverlayFocusMethod => _keyboardInput ? NavigationMethod.Tab : NavigationMethod.Unspecified;

    private IInputElement? FocusedElement => TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();

    private void UpdateOverlayFocus()
    {
        var overlay = OverlayOnTop();

        if (ReferenceEquals(overlay, _activeOverlay))
        {
            if (overlay == DialogHost)
                Dispatcher.UIThread.Post(() => FocusFirstInOverlay(DialogHost, OverlayFocusMethod));
            return;
        }

        _activeOverlay = overlay;
        if (overlay is not null)
        {
            _focusBeforeOverlay ??= FocusedElement;
            Dispatcher.UIThread.Post(() => FocusFirstInOverlay(overlay, OverlayFocusMethod));
            return;
        }

        var previous = _focusBeforeOverlay as Control;
        _focusBeforeOverlay = null;
        Dispatcher.UIThread.Post(() =>
        {
            var method = OverlayFocusMethod;
            if (previous is { IsEffectivelyVisible: true, IsEffectivelyEnabled: true, Focusable: true }
                && previous.Focus(method))
                return;

            FocusFirstOf(FocusableControls(this), method, KeyModifiers.None);
        });
    }

    private static void FocusFirstInOverlay(Control overlay, NavigationMethod method)
    {
        // A dialog that put focus on a field of its own (OnLoaded) keeps it.
        if (TopLevel.GetTopLevel(overlay)?.FocusManager?.GetFocusedElement() is Control focused
            && focused.IsEffectivelyVisible && overlay.IsVisualAncestorOf(focused))
            return;

        if (!FocusFirstOf(FocusableControls(overlay), method, KeyModifiers.None))
            overlay.Focus(method);
    }

    private static bool FocusFirstOf(IEnumerable<Control> controls, NavigationMethod method, KeyModifiers modifiers)
    {
        foreach (var control in controls)
            if (control.Focus(method, modifiers))
                return true;
        return false;
    }

    /// <summary>
    /// What a key can move focus to inside <paramref name="root"/>, in visual order: focusable,
    /// shown, enabled (a button whose command cannot run is not), a tab stop, and not a part a
    /// template only uses to place its focus ring.
    /// </summary>
    private static List<Control> FocusableControls(Control root) =>
        root.GetVisualDescendants().OfType<Control>()
            .Where(control => control.Focusable
                && control.IsEffectivelyVisible
                && control.IsEffectivelyEnabled
                && KeyboardNavigation.GetIsTabStop(control)
                && !TemplatedControl.GetIsTemplateFocusTarget(control))
            .ToList();

    private bool KeepTabWithinOverlay(KeyEventArgs e)
    {
        if (_activeOverlay is not { } overlay)
            return false;

        e.Handled = true;
        var controls = FocusableControls(overlay);
        if (controls.Count == 0)
        {
            overlay.Focus(NavigationMethod.Tab, e.KeyModifiers);
            return true;
        }

        var index = IndexOfFocused(controls);
        var step = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? -1 : 1;
        if (index < 0)
            index = step > 0 ? -1 : controls.Count;

        // Step on until a control takes focus: one can refuse it (its command just became
        // unable to run), and stopping there would leave Tab stuck where it is.
        for (var tried = 0; tried < controls.Count; tried++)
        {
            index = (index + step + controls.Count) % controls.Count;
            if (controls[index].Focus(NavigationMethod.Tab, e.KeyModifiers))
                break;
        }
        return true;
    }

    private int IndexOfFocused(List<Control> controls)
    {
        if (FocusedElement is not Control focused)
            return -1;
        // The focused element may be a part inside one of the controls (a TextBox's presenter).
        for (var i = 0; i < controls.Count; i++)
            if (controls[i] == focused || controls[i].IsVisualAncestorOf(focused))
                return i;
        return -1;
    }

    private void OnOverlayArrowKey(object? sender, KeyEventArgs e)
    {
        // Bubbling, so a control that uses the arrow itself (a TreeView, a TextBox's caret)
        // has had it first; what reaches here unhandled would be XYFocus's to move.
        if (_activeOverlay is not { } overlay || e.Handled)
            return;
        if (e.Key is not (Key.Up or Key.Down or Key.Left or Key.Right))
            return;

        e.Handled = true;
        var controls = FocusableControls(overlay);
        if (controls.Count == 0)
            return;

        var index = IndexOfFocused(controls);
        if (index < 0)
        {
            FocusFirstOf(controls, NavigationMethod.Directional, e.KeyModifiers);
            return;
        }

        var current = controls[index];
        var from = Centre(current, overlay);
        var candidates = new List<(Control Control, double Score)>();
        foreach (var control in controls)
        {
            if (control == current || control.IsVisualAncestorOf(current) || current.IsVisualAncestorOf(control))
                continue;
            var to = Centre(control, overlay);
            var (along, across) = e.Key switch
            {
                Key.Up => (from.Y - to.Y, to.X - from.X),
                Key.Down => (to.Y - from.Y, to.X - from.X),
                Key.Left => (from.X - to.X, to.Y - from.Y),
                _ => (to.X - from.X, to.Y - from.Y),
            };
            if (along > 1)
                candidates.Add((control, along + 2 * System.Math.Abs(across)));
        }

        foreach (var (control, _) in candidates.OrderBy(c => c.Score))
            if (control.Focus(NavigationMethod.Directional, e.KeyModifiers))
                return;
    }

    private static Point Centre(Control control, Visual relativeTo) =>
        control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), relativeTo)
        ?? default;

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
