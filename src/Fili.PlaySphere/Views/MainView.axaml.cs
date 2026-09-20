using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Fili.PlaySphere.ViewModels;

namespace Fili.PlaySphere.Views;

/// <summary>
/// View-only code-behind: responsive width classes, scrim dismissal and
/// keyboard shortcuts. All business logic stays in MainViewModel.
/// </summary>
public partial class MainView : UserControl
{
    private const double CompactMax = 720;
    private const double MediumMax = 1160;

    public MainView()
    {
        InitializeComponent();
        SizeChanged += OnShellSizeChanged;
        AddHandler(KeyDownEvent, OnShellKeyDown, RoutingStrategies.Tunnel);

        MoreScrim.PointerPressed += (_, _) => ViewModel?.ToggleMoreMenuCommand.Execute(null);
        NotificationsScrim.PointerPressed += (_, _) => ViewModel?.ToggleNotificationsCommand.Execute(null);
        DialogScrim.PointerPressed += (_, _) => ViewModel?.Dialogs.DismissTop();
    }

    private MainViewModel? ViewModel => DataContext as MainViewModel;

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        // File pickers need the TopLevel; it exists once we're in the tree.
        ViewModel?.AttachTopLevel(TopLevel.GetTopLevel(this));
    }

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
