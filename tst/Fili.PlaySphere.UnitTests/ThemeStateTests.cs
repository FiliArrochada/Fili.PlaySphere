using System.Runtime.InteropServices;
using Avalonia;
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
/// the app changes them only through the theme's tokens and the button's public properties,
/// never by reaching into the theme's template. These read what is rendered: a square fill laid
/// over the state layer, which the app's styles once painted on a template part, shows in a
/// button's corner, where the rounded layer leaves the background alone.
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

    private static Button[] Buttons(Shell shell, string cls) =>
        shell.View.GetVisualDescendants().OfType<Button>()
            .Where(b => b.Classes.Contains(cls) && b.IsEffectivelyVisible).ToArray();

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

    // The corner sample sits 1.5px in from the top-left, outside every radius these buttons
    // have (8-10px), so it shows what is behind the button, as the sample 1.5px above it does;
    // the inside sample sits 6px in from the left at half height, clear of their centred content.
    private static uint Corner(Shell shell, Button b) => PixelAt(shell, b, 1.5, 1.5);

    private static uint Above(Shell shell, Button b) => PixelAt(shell, b, 1.5, -1.5);

    private static uint Inside(Shell shell, Button b) => PixelAt(shell, b, 6, b.Bounds.Height / 2);

    private static void MoveAway(Shell shell) => shell.Window.MouseMove(new Point(shell.Window.Width - 1, 1));

    [Theory]
    [InlineData(400, "Library", "navBottom")]
    [InlineData(1440, "Library", "viewmode")]
    [InlineData(1440, "Library", "ghost")]
    [InlineData(1440, "Stores", "cardIcon")]
    public Task HoverIsTheThemesRoundedStateLayer(double width, string section, string cls) => UiThread.RunAsync(() =>
    {
        var shell = Show(width, section);
        var button = Buttons(shell, cls).First(b => !b.Classes.Contains("selected") && !b.Classes.Contains("active"));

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
        var button = Buttons(shell, "viewmode").First(b => !b.Classes.Contains("active"));
        MoveAway(shell);
        var rest = Inside(shell, button);

        button.Focus(NavigationMethod.Tab);
        Assert.NotEqual(rest, Inside(shell, button));
        shell.Window.Close();
    });

    [Theory]
    [InlineData(400, "navBottom", "selected")]
    [InlineData(1440, "viewmode", "active")]
    public Task TheSelectedLookIsTheButtonsOwnFill(double width, string cls, string state) => UiThread.RunAsync(() =>
    {
        // A selected destination or view mode is a resting look, set through the button's public
        // Background and Foreground: the accent's soft fill and the accent, rounded with it.
        var shell = Show(width, "Library");
        var buttons = Buttons(shell, cls);
        var selected = buttons.Single(b => b.Classes.Contains(state));
        var other = buttons.First(b => !b.Classes.Contains(state));
        MoveAway(shell);

        Assert.Same(shell.View.FindResource("AccentSoftBrush"), selected.Background);
        Assert.Same(shell.View.FindResource("AccentBrush"), selected.Foreground);
        Assert.NotSame(shell.View.FindResource("AccentSoftBrush"), other.Background);

        Assert.NotEqual(Inside(shell, other), Inside(shell, selected));
        Assert.Equal(Above(shell, selected), Corner(shell, selected));
        shell.Window.Close();
    });

    [Fact]
    public void NoAppStyleReachesIntoATemplate()
    {
        // `/template/` is allowed only inside a ControlTheme the app defines, where the selector
        // is nested (`^…`) and the template is the app's own. Anything else reaches a theme part.
        var root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "Fili.PlaySphere.sln")))
            root = Path.GetDirectoryName(root) ?? throw new DirectoryNotFoundException("repo root");

        var offenders =
            from file in Directory.EnumerateFiles(Path.Combine(root, "src"), "*.axaml", SearchOption.AllDirectories)
            where !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                  && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
            from line in File.ReadLines(file)
            let selector = System.Text.RegularExpressions.Regex.Match(line, "Selector=\"([^\"]*)\"")
            where selector.Success
                  && selector.Groups[1].Value.Contains("/template/")
                  && !selector.Groups[1].Value.StartsWith('^')
            select $"{Path.GetRelativePath(root, file)}: {selector.Groups[1].Value}";

        Assert.Empty(offenders);
    }
}
