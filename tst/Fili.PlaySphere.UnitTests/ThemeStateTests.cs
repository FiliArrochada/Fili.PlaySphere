using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.ViewModels;
using Fili.PlaySphere.Views;
using Xunit;

namespace Fili.PlaySphere.UnitTests;

/// <summary>
/// A button's hover, focus and press are the theme's state layer, rounded with the button, and
/// a selected destination or view mode is the theme's colour class. These read what is
/// rendered: a square fill laid over the state layer, which app styles once painted on a
/// template part, shows in a button's corner, where the rounded layer leaves it alone.
/// </summary>
public class ThemeStateTests
{
    private sealed record Shell(Window Window, MainView View, MainViewModel Model);

    private static Shell Show(double width, string section)
    {
        var services = new AppServices();
        AppCommands.Initialize(services);
        var model = new MainViewModel(services);
        AppCommands.AttachShell(model);
        var view = new MainView { DataContext = model };
        var window = new Window { Content = view, Width = width, Height = 900 };
        window.Show();
        model.OpenSectionByTitle(section);
        Pump(window);
        return new Shell(window, view, model);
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

    /// <summary>The buttons a row of the theories names, visible on screen.</summary>
    private static Button[] Buttons(Shell shell, string kind)
    {
        var all = shell.View.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible);
        return kind switch
        {
            // The bottom navigation's destinations: text buttons in Border#BottomNav.
            "bottom-nav" => shell.View.FindControl<Border>("BottomNav")!
                .GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible).ToArray(),
            // The library's view modes: icon buttons, the active one primary.
            "view-mode" => all.Where(b => AutomationProperties.GetName(b) is "Grid view" or "List view").ToArray(),
            // A plain text button: MudButton's default variant ("Clear filters", led by its icon).
            "text" => all.Where(b => b.Content is StackPanel label
                                     && label.Children.OfType<TextBlock>().Any(t => t.Text == "Clear filters")).ToArray(),
            // A store card's actions: filled MudIconButtons.
            "icon filled" => all.Where(b => b.Classes.Contains("icon") && b.Classes.Contains("filled")).ToArray(),
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
    }

    /// <summary>The colour the window renders at a point given in the button's own coordinates.</summary>
    private static uint PixelAt(Shell shell, Control button, double x, double y)
    {
        Pump(shell.Window);
        using var frame = shell.Window.CaptureRenderedFrame()!;
        var p = button.TranslatePoint(new Point(x, y), shell.Window)!.Value;
        using var buffer = frame.Lock();
        var offset = (int)p.Y * buffer.RowBytes + (int)p.X * 4;
        return (uint)Marshal.ReadInt32(buffer.Address, offset);
    }

    // The corner sample is the button's top-left pixel, wholly outside the theme's 4px radius
    // (and every rounder shape), so it shows what is behind the button, as the sample above it
    // does; the inside sample sits 6px in from the left at half height, clear of the content.
    private static uint Corner(Shell shell, Button b) => PixelAt(shell, b, 0.5, 0.5);

    private static uint Above(Shell shell, Button b) => PixelAt(shell, b, 0.5, -1.5);

    private static uint Inside(Shell shell, Button b) => PixelAt(shell, b, 6, b.Bounds.Height / 2);

    private static void MoveAway(Shell shell) => shell.Window.MouseMove(new Point(shell.Window.Width - 1, 1));

    private static Color ColourOf(IBrush? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;

    [Theory]
    [InlineData(400, "Library", "bottom-nav")]
    [InlineData(1440, "Library", "view-mode")]
    [InlineData(1440, "Library", "text")]
    [InlineData(1440, "Stores", "icon filled")]
    public Task HoverIsTheThemesRoundedStateLayer(double width, string section, string kind) => UiThread.RunAsync(() =>
    {
        var shell = Show(width, section);
        var button = Buttons(shell, kind).First(b => !b.Classes.Contains("primary"));

        MoveAway(shell);
        var restInside = Inside(shell, button);

        shell.Window.MouseMove(button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), shell.Window)!.Value);
        Assert.True(button.IsPointerOver);

        // The state layer lights inside the button...
        Assert.NotEqual(restInside, Inside(shell, button));
        // ...and stops at its rounded edge: no square app fill over the corner, which shows what
        // is behind the button (a clickable card's own hover included).
        Assert.Equal(Above(shell, button), Corner(shell, button));
        shell.Window.Close();
    });

    [Fact]
    public Task KeyboardFocusLightsTheThemesStateLayer() => UiThread.RunAsync(() =>
    {
        // The app adds no focus style of its own: MudBlazor's focus cue, the hover tint on
        // :focus-visible, is the theme's, and shows on the app's buttons as it is.
        var shell = Show(1440, "Library");
        var button = Buttons(shell, "view-mode").First(b => !b.Classes.Contains("primary"));
        MoveAway(shell);
        var rest = Inside(shell, button);

        button.Focus(NavigationMethod.Tab);
        Assert.NotEqual(rest, Inside(shell, button));
        shell.Window.Close();
    });

    [Theory]
    [InlineData(400, "bottom-nav")]
    [InlineData(1440, "view-mode")]
    public Task TheSelectedOneIsThePrimaryColour(double width, string kind) => UiThread.RunAsync(() =>
    {
        // A selected destination or view mode is MudBlazor's Color.Primary on the button, the
        // theme's own class, rather than a fill of the app's: primary text on no ground.
        var shell = Show(width, "Library");
        var buttons = Buttons(shell, kind);
        var selected = buttons.Single(b => b.Classes.Contains("primary"));
        var other = buttons.First(b => !b.Classes.Contains("primary"));
        MoveAway(shell);

        var primary = ColourOf(shell.View.FindResource("FiliPrimaryBrush") as IBrush);
        Assert.Equal(primary, ColourOf(selected.Foreground));
        Assert.NotEqual(primary, ColourOf(other.Foreground));
        // No resting fill: the selected button's ground stays the theme's transparent one.
        Assert.Equal(0, ColourOf(selected.Background).A);
        shell.Window.Close();
    });

    [Fact]
    public void NoAppStyleReachesIntoATemplate()
    {
        // `/template/` is allowed only inside a ControlTheme the app defines, where the selector
        // is nested (`^…`) and the template is the app's own. Anything else reaches a theme part.
        var offenders =
            from selector in AppMarkup.Selectors()
            where selector.Value.Contains("/template/") && !selector.Value.StartsWith('^')
            select $"{selector.File}: {selector.Value}";

        Assert.Empty(offenders);
    }
}
