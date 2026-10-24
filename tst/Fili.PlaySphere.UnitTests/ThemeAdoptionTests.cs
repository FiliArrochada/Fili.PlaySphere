using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Fili.PlaySphere.Converters;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.ViewModels;
using Fili.PlaySphere.Views;
using Xunit;

namespace Fili.PlaySphere.UnitTests;

/// <summary>
/// The app draws MudBlazor through the theme rather than beside it: its type ramp, its 4px
/// radius, its icon and control sizes, its chips, avatars and badges. These pin that the app's
/// own copies of those looks stay gone, and that what renders is the theme's.
/// </summary>
public class ThemeAdoptionTests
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
        for (var i = 0; i < 3; i++)
        {
            Dispatcher.UIThread.RunJobs();
            window.Measure(new Size(width, 900));
            window.Arrange(new Rect(0, 0, width, 900));
        }
        Dispatcher.UIThread.RunJobs();
        return new Shell(window, view, model);
    }

    private static IEnumerable<T> Visible<T>(Shell shell) where T : Control =>
        shell.View.GetVisualDescendants().OfType<T>().Where(c => c.IsEffectivelyVisible);

    // The app's look-alikes of theme looks, retired in favour of the theme's own classes:
    // type ramp (display/title/subtitle/heading/eyebrow/muted/faint → h4-h6, subtitle1,
    // overline, text-secondary), buttons (ghost/danger/cardIcon/accentFill → text, outlined,
    // filled error, icon filled), surfaces (panel → paper), tags (tag → a static chip), icon
    // sizes (sm/lg → small/none), skeletons and progress (skeletonBlock/thin), and the shell's
    // own bottom-nav, view-mode, group-heading, divider and store-mark looks.
    public static TheoryData<string> RetiredClasses() =>
    [
        "display", "title", "subtitle", "heading", "eyebrow", "muted", "faint", "accent", "danger",
        "ghost", "cardIcon", "accentFill", "panel", "tag", "magenta", "sm", "lg", "thin",
        "skeletonBlock", "navBottom", "viewmode", "groupHeading", "sidebarDivider", "storeMark",
    ];

    [Theory]
    [MemberData(nameof(RetiredClasses))]
    public void ARetiredLookAlikeIsGone(string cls)
    {
        Assert.Empty(AppMarkup.Classes().Where(c => c.Value == cls).Select(c => c.File));
        Assert.Empty(AppMarkup.Selectors()
            .Where(s => System.Text.RegularExpressions.Regex.IsMatch(s.Value, $@"\.{cls}(?![\w-])"))
            .Select(s => s.File));
    }

    [Fact]
    public void NoAppStyleRestylesAThemeControlByType()
    {
        // A blanket style on a type the theme templates overrides the theme wherever it reaches:
        // the app's old TextBox, ComboBox, ProgressBar, Separator and PathIcon rules did.
        string[] themed =
        [
            "TextBlock", "Button", "ToggleButton", "PathIcon", "ProgressBar", "TextBox", "ComboBox",
            "Separator", "Border", "CheckBox", "ToggleSwitch", "ContentControl",
        ];

        var blanket = AppMarkup.Selectors().Where(s => themed.Contains(s.Value.Trim()))
            .Select(s => $"{s.File}: {s.Value}").ToArray();
        Assert.True(blanket.Length == 0, string.Join(Environment.NewLine, blanket));
    }

    [Fact]
    public Task AHeadingIsTheThemesTypeRamp() => UiThread.RunAsync(() =>
    {
        // "Game library" is MudText Typo.h5: the theme's size and its Regular weight, not an
        // app scale with a synthesised bold.
        var shell = Show(1440, "Library");
        var heading = Visible<TextBlock>(shell).Single(t => t.Text == "Game library");

        Assert.Contains("h5", heading.Classes);
        Assert.Equal((double)shell.View.FindResource("FiliH5FontSize")!, heading.FontSize);
        Assert.Equal(FontWeight.Normal, heading.FontWeight);
        shell.Window.Close();
    });

    [Fact]
    public Task CardsAndTheirActionsTakeTheThemesRadius() => UiThread.RunAsync(() =>
    {
        // MudBlazor's DefaultBorderRadius (FiliCornerRadius, 4px) on the clickable store cards
        // and on their filled icon actions alike.
        var shell = Show(1440, "Stores");
        var radius = (CornerRadius)shell.View.FindResource("FiliCornerRadius")!;
        var card = Visible<Button>(shell).First(b => AutomationProperties.GetName(b) == "Steam");
        var action = Visible<Button>(shell).First(b => b.Classes.Contains("icon") && b.Classes.Contains("filled"));

        Assert.Equal(radius, card.CornerRadius);
        Assert.Equal(radius, action.CornerRadius);
        shell.Window.Close();
    });

    [Fact]
    public Task IconsTakeTheThemesSizes() => UiThread.RunAsync(() =>
    {
        // MudIcon's sizes: `small` is 20px; an icon button's own icon is 24px, MudIconButton's.
        var shell = Show(1440, "Stores");
        var small = Visible<PathIcon>(shell).First(i => i.Classes.Contains("small"));
        var inButton = Visible<Button>(shell).First(b => AutomationProperties.GetName(b) == "Notifications and activity")
            .GetVisualDescendants().OfType<PathIcon>().Single();

        Assert.Equal(20, small.Bounds.Width);
        Assert.Equal(24, inButton.Bounds.Width);
        shell.Window.Close();
    });

    [Fact]
    public Task AStatusIsAStaticChip() => UiThread.RunAsync(() =>
    {
        // A store's status and backend are MudChips with nothing to click: a ContentControl,
        // so no tab stop, hover or ripple, as a chip with neither OnClick nor Href.
        var shell = Show(1440, "Stores");
        var chips = Visible<ContentControl>(shell).Where(c => c.Classes.Contains("chip")).ToArray();

        Assert.NotEmpty(chips);
        Assert.All(chips, c =>
        {
            Assert.IsNotAssignableFrom<Button>(c);
            Assert.False(c.Focusable);
        });
        shell.Window.Close();
    });

    [Fact]
    public Task ThePendingDownloadsCountIsAMudBadge() => UiThread.RunAsync(() =>
    {
        // The top bar's count is the theme's badge on the downloads icon, hidden (a null Header)
        // while nothing is pending, as MudBadge's Visible is.
        var shell = Show(1440, "Home");
        var downloads = Visible<Button>(shell).First(b => AutomationProperties.GetName(b) == "Downloads");
        var badge = downloads.GetVisualDescendants().OfType<HeaderedContentControl>().Single();

        Assert.Contains("badge", badge.Classes);
        var pending = shell.Model.Downloads.PendingCount;
        Assert.Equal(pending > 0 ? pending : (object?)null, badge.Header);
        shell.Window.Close();
    });

    [Theory]
    [InlineData(0, null)]
    [InlineData(3, 3)]
    [InlineData(120, 120)]
    public void ABadgeCountIsNullAtZero(int count, object? expected) =>
        Assert.Equal(expected, Conv.BadgeCount.Convert(count, typeof(object), null, System.Globalization.CultureInfo.InvariantCulture));

    [Theory]
    [InlineData("", null)]
    [InlineData(null, null)]
    [InlineData("4", "4")]
    public void ABadgeTextIsNullWhenEmpty(string? text, object? expected) =>
        Assert.Equal(expected, Conv.BadgeText.Convert(text, typeof(object), null, System.Globalization.CultureInfo.InvariantCulture));
}
