using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.ViewModels;
using Fili.PlaySphere.ViewModels.Dialogs;
using Fili.PlaySphere.Views;
using Xunit;

namespace Fili.PlaySphere.UnitTests;

/// <summary>
/// The shell's drawer is the theme's MudDrawer (a SplitView) holding MudNavMenus (`nav` on a
/// TreeView). These pin what the app adds on top: which mode each width puts it in, that the
/// active link is always the section on screen, and that a row runs only when activated.
/// </summary>
public class ShellDrawerTests
{
    private sealed record Shell(Window Window, MainView View, MainViewModel Model, AppServices Services)
    {
        public T Find<T>(string name) where T : Control => View.FindControl<T>(name)!;
    }

    private static Shell Show(double width, double height = 900)
    {
        var services = new AppServices();
        AppCommands.Initialize(services);
        var model = new MainViewModel(services);
        AppCommands.AttachShell(model);
        var view = new MainView { DataContext = model };
        var window = new Window { Content = view, Width = width, Height = height };
        window.Show();
        Pump(window);
        return new Shell(window, view, model, services);
    }

    private static void Pump(Window window)
    {
        for (var i = 0; i < 3; i++)
        {
            Dispatcher.UIThread.RunJobs();
            window.Measure(new Size(window.Width, window.Height));
            window.Arrange(new Rect(0, 0, window.Width, window.Height));
        }
        Dispatcher.UIThread.RunJobs();
    }

    private static NavItem Nav(Shell shell, string title) => shell.Model.NavItems.First(i => i.Title == title);

    private static ScrollViewer PageScroller(Shell shell) =>
        shell.Find<ContentControl>("PageHost").GetVisualDescendants().OfType<ScrollViewer>()
            .First(s => s.VerticalScrollBarVisibility != ScrollBarVisibility.Disabled);

    /// <summary>
    /// The sidebar's links lead only to FiliArrochada's own pages: a row whose page does not exist
    /// yet is left out, never sent to another project's site.
    /// </summary>
    [Fact]
    public Task TheSidebarLinksOnlyToTheAppsOwnPages() => UiThread.RunAsync(() =>
    {
        var shell = Show(1440);
        Assert.DoesNotContain(shell.Model.LinkMenu, a => a.Parameter is null && a.Title != "Quit");
        var urls = shell.Model.LinkMenu.Select(a => a.Parameter).OfType<string>().ToList();
        Assert.Contains("https://filiarrochada.github.io/support/", urls);
        Assert.All(urls, url => Assert.True(
            url.StartsWith("https://filiarrochada.github.io/") || url.StartsWith("https://github.com/FiliArrochada/Fili.PlaySphere/"),
            $"{url} is not one of the app's own pages"));
        shell.Window.Close();
    });

    [Fact]
    public Task ASectionOpensWhereItWasScrolledWhenLeft() => UiThread.RunAsync(() =>
    {
        var shell = Show(1440, height: 400);
        shell.Services.Navigation.GoToSection(Nav(shell, "Settings").Page);
        Pump(shell.Window);
        var scroller = PageScroller(shell);
        Assert.True(scroller.Extent.Height - scroller.Viewport.Height > 250, "Settings must scroll at this height");

        scroller.Offset = new Vector(0, 250);
        Pump(shell.Window);
        shell.Services.Navigation.GoToSection(Nav(shell, "Home").Page);
        Pump(shell.Window);
        Assert.Equal(0, PageScroller(shell).Offset.Y);

        shell.Services.Navigation.GoToSection(Nav(shell, "Settings").Page);
        Pump(shell.Window);
        var back = PageScroller(shell);
        Assert.NotSame(scroller, back);
        Assert.Equal(250, back.Offset.Y);
        shell.Window.Close();
    });

    private static void PressEnter(Control row) =>
        row.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter, Source = row });

    [Theory]
    [InlineData(1440, true, SplitViewDisplayMode.CompactInline)]
    [InlineData(1000, false, SplitViewDisplayMode.CompactInline)]
    [InlineData(400, false, SplitViewDisplayMode.Inline)]
    public Task TheWidthPicksTheDrawersMode(double width, bool open, SplitViewDisplayMode mode) => UiThread.RunAsync(() =>
    {
        var shell = Show(width);
        var drawer = shell.Find<SplitView>("Drawer");

        Assert.Equal(open, drawer.IsPaneOpen);
        Assert.Equal(mode, drawer.DisplayMode);
        shell.Window.Close();
    });

    [Fact]
    public Task CollapsingTheSidebarClosesTheDrawerOnAWideWindow() => UiThread.RunAsync(() =>
    {
        var shell = Show(1440);
        shell.Model.IsSidebarCollapsed = true;
        Pump(shell.Window);

        var drawer = shell.Find<SplitView>("Drawer");
        Assert.False(drawer.IsPaneOpen);
        Assert.Equal(SplitViewDisplayMode.CompactInline, drawer.DisplayMode);
        shell.Window.Close();
    });

    [Fact]
    public Task TheProfileButtonFitsTheMiniDrawer() => UiThread.RunAsync(() =>
    {
        // MudButton's 64px minimum would push the avatar half out of the 56px rail.
        var shell = Show(1000);
        var drawer = shell.Find<SplitView>("Drawer");
        var profile = drawer.GetVisualDescendants().OfType<Button>()
            .First(b => AutomationProperties.GetName(b) == "Player profile");
        var left = profile.TranslatePoint(new Point(0, 0), drawer)!.Value.X;

        Assert.True(left >= 0, $"profile starts at {left}");
        Assert.True(left + profile.Bounds.Width <= drawer.CompactPaneLength, $"profile ends at {left + profile.Bounds.Width}");
        shell.Window.Close();
    });

    [Fact]
    public Task ClosingAnOverlayFallsBackWhenItsOpenerIsDisabled() => UiThread.RunAsync(() =>
    {
        var shell = Show(400);
        var opener = shell.View.GetVisualDescendants().OfType<Button>()
            .Single(button => AutomationProperties.GetName(button) == "More destinations");
        Assert.True(opener.Focus());

        shell.Model.IsMoreMenuOpen = true;
        Pump(shell.Window);
        opener.IsEnabled = false;
        shell.Model.IsMoreMenuOpen = false;
        Pump(shell.Window);

        var focused = Assert.IsAssignableFrom<Control>(shell.Window.FocusManager?.GetFocusedElement());
        Assert.NotSame(opener, focused);
        Assert.True(focused.Focusable && focused.IsEffectivelyVisible && focused.IsEnabled);
        shell.Window.Close();
    });

    private static Control Focused(Shell shell) =>
        Assert.IsAssignableFrom<Control>(shell.Window.FocusManager?.GetFocusedElement());

    private static void Press(Shell shell, PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        shell.Window.KeyPressQwerty(key, modifiers);
        shell.Window.KeyReleaseQwerty(key, modifiers);
        Pump(shell.Window);
    }

    private static Shell ShowWithCollectionDialog()
    {
        var shell = Show(1440);
        _ = shell.Model.Dialogs.ShowAsync(new CollectionEditDialogViewModel(new Fili.PlaySphere.Translations.Languages.English()));
        Pump(shell.Window);
        return shell;
    }

    [Fact]
    public Task TabInsideADialogShowsTheFocusRing() => UiThread.RunAsync(() =>
    {
        // The overlay moves focus itself, so it must move it as a Tab would: otherwise
        // :focus-visible never sets and the theme draws no ring where focus went.
        var shell = ShowWithCollectionDialog();

        Press(shell, PhysicalKey.Tab);

        var focused = Focused(shell);
        Assert.True(shell.Find<ContentControl>("DialogHost").IsVisualAncestorOf(focused));
        Assert.Contains(":focus-visible", focused.Classes);
        shell.Window.Close();
    });

    [Fact]
    public Task TabStepsOverAButtonWhoseCommandCannotRun() => UiThread.RunAsync(() =>
    {
        // With no name yet the dialog's Create cannot run: Tab passes it and cycles to the
        // first field rather than stopping on Cancel for good.
        var shell = ShowWithCollectionDialog();
        var host = shell.Find<ContentControl>("DialogHost");
        var cancel = host.GetVisualDescendants().OfType<Button>().Single(b => b.IsCancel);
        var create = host.GetVisualDescendants().OfType<Button>().Single(b => b.IsDefault);
        Assert.False(create.IsEffectivelyEnabled);

        Assert.True(cancel.Focus(NavigationMethod.Tab));
        Press(shell, PhysicalKey.Tab);

        var focused = Focused(shell);
        Assert.NotSame(cancel, focused);
        Assert.NotSame(create, focused);
        Assert.IsAssignableFrom<TextBox>(focused.FindAncestorOfType<TextBox>(includeSelf: true));
        Assert.True(host.IsVisualAncestorOf(focused));

        Press(shell, PhysicalKey.Tab, RawInputModifiers.Shift);
        Assert.Same(cancel, Focused(shell));
        shell.Window.Close();
    });

    [Fact]
    public Task ArrowKeysStayInsideTheMoreSheet() => UiThread.RunAsync(() =>
    {
        // XYFocus is on for the shell; an arrow the sheet's list does not use must not carry
        // focus out to the page under the scrim.
        var shell = Show(400);
        shell.Model.IsMoreMenuOpen = true;
        Pump(shell.Window);
        var sheet = shell.Find<Border>("MoreSheet");
        Assert.True(sheet.IsVisualAncestorOf(Focused(shell)) || Focused(shell) == sheet);

        foreach (var key in new[] { PhysicalKey.ArrowDown, PhysicalKey.ArrowDown, PhysicalKey.ArrowDown,
                     PhysicalKey.ArrowDown, PhysicalKey.ArrowDown, PhysicalKey.ArrowDown, PhysicalKey.ArrowRight,
                     PhysicalKey.ArrowLeft, PhysicalKey.ArrowUp, PhysicalKey.ArrowUp, PhysicalKey.ArrowUp,
                     PhysicalKey.ArrowUp, PhysicalKey.ArrowUp, PhysicalKey.ArrowUp, PhysicalKey.ArrowUp })
        {
            Press(shell, key);
            var focused = Focused(shell);
            Assert.True(sheet.IsVisualAncestorOf(focused) || focused == sheet, $"{key} moved focus to {focused}");
        }
        shell.Window.Close();
    });

    [Fact]
    public Task TheNotificationsPopoverHoldsFocusUntilEscapeClosesIt() => UiThread.RunAsync(() =>
    {
        var shell = Show(1440);
        var bell = shell.View.GetVisualDescendants().OfType<Button>()
            .Single(b => AutomationProperties.GetName(b) == "Notifications and activity");
        Assert.True(bell.Focus(NavigationMethod.Tab));
        Press(shell, PhysicalKey.Enter);
        Assert.True(shell.Model.IsNotificationsOpen);

        var sheet = shell.Find<Border>("NotificationsSheet");
        for (var i = 0; i < 6; i++)
        {
            Assert.True(sheet.IsVisualAncestorOf(Focused(shell)), $"tab {i} left the popover");
            Press(shell, PhysicalKey.Tab);
        }

        Press(shell, PhysicalKey.Escape);
        Assert.False(shell.Model.IsNotificationsOpen);
        Assert.Same(bell, Focused(shell));
        shell.Window.Close();
    });

    [Fact]
    public Task TheActiveLinkIsTheSectionOnScreen() => UiThread.RunAsync(() =>
    {
        var shell = Show(1440);
        Assert.Same(Nav(shell, "Home"), shell.Find<TreeView>("LibraryNav").SelectedItem);

        shell.Model.OpenSectionByTitle("Settings");
        Pump(shell.Window);

        Assert.Same(Nav(shell, "Settings"), shell.Find<TreeView>("ManageNav").SelectedItem);
        Assert.Null(shell.Find<TreeView>("LibraryNav").SelectedItem);
        shell.Window.Close();
    });

    [Fact]
    public Task TheAllStoresLinkIsActiveInsideItsGroup() => UiThread.RunAsync(() =>
    {
        var shell = Show(1440);
        shell.Model.OpenSectionByTitle("Stores");
        Pump(shell.Window);

        Assert.Same(shell.Model.StoresNavItem, shell.Find<TreeView>("StoresNav").SelectedItem);
        shell.Window.Close();
    });

    [Fact]
    public Task SelectionThatWasNotAnActivationSnapsBack() => UiThread.RunAsync(() =>
    {
        // An arrow key moves a tree's selection; on a nav menu that must not open the section,
        // or run a row such as Quit, so the active link returns to the section on screen.
        var shell = Show(1440);
        var home = shell.Services.Navigation.Current;
        var library = shell.Find<TreeView>("LibraryNav");

        library.SelectedItem = Nav(shell, "Library");
        Pump(shell.Window);

        Assert.Same(home, shell.Services.Navigation.Current);
        Assert.Same(Nav(shell, "Home"), library.SelectedItem);
        shell.Window.Close();
    });

    [Fact]
    public Task EnterOnALinkOpensItsSection() => UiThread.RunAsync(() =>
    {
        var shell = Show(1440);
        var library = shell.Find<TreeView>("LibraryNav");
        var item = Nav(shell, "Library");

        PressEnter(library.ContainerFromItem(item)!);
        Pump(shell.Window);

        Assert.Same(item.Page, shell.Services.Navigation.Current);
        Assert.Same(item, library.SelectedItem);
        shell.Window.Close();
    });

    [Fact]
    public Task EnterOnAStoreLinkOpensThatStore() => UiThread.RunAsync(() =>
    {
        var shell = Show(1440);
        var group = (TreeViewItem)shell.Find<TreeView>("StoresNav").ContainerFromIndex(0)!;
        var store = shell.Services.Stores.Stores[0];

        PressEnter(group.ContainerFromItem(store)!);
        Pump(shell.Window);

        var page = Assert.IsType<StoreDetailsViewModel>(shell.Services.Navigation.Current);
        Assert.Same(store, page.Store);
        shell.Window.Close();
    });

    [Fact]
    public Task AFilterChipKeepsItsCaseWhereAnActionLabelIsUppercase() => UiThread.RunAsync(() =>
    {
        // Since theme 0.10 a button's label is uppercase, as MudButton's is. A filter chip, the
        // theme's MudChip, names the list on show - a value, not an action - and keeps the case
        // it was written in, as MudChip's label does.
        var shell = Show(1440);
        shell.Model.OpenSectionByTitle("Downloads");
        Pump(shell.Window);

        var chip = shell.View.GetVisualDescendants().OfType<ToggleButton>()
            .First(t => t.Classes.Contains("chip"));
        // The text the chip renders, not a template part's content: the parts are the theme's.
        Assert.StartsWith("Active", RenderedLabel(chip));

        // The same theme does uppercase a plain action label, so the check above can fail.
        var action = new Button { Content = "Save" };
        shell.Window.Content = action;
        Pump(shell.Window);
        Assert.Equal("SAVE", RenderedLabel(action));
        shell.Window.Close();
    });

    private static string? RenderedLabel(Control button) =>
        button.GetVisualDescendants().OfType<TextBlock>().First().Text;
}
