using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;
using Xunit;

namespace Fili.PlaySphere.UnitTests;

/// <summary>
/// The palettes' own keys and the theme keys they set beyond the colour tokens: the keyboard
/// focus ring (colour, inner stroke, thickness), the drawer's store initials and a save slot's
/// icon. A misspelt or missing key resolves silently to the theme's default, so each palette's
/// value is pinned here, and the save icon's contrast on its ground is checked.
/// </summary>
public class PaletteTokenTests
{
    public static TheoryData<AppTheme, string, string> Brushes() => new()
    {
        { AppTheme.ArcadeDark, "FiliFocusRingBrush", "#FF6EF2FF" },
        { AppTheme.ArcadeDark, "FiliFocusRingInnerBrush", "#FF0B0B16" },
        { AppTheme.ArcadeDark, "StoreMarkScrimBrush", "#00FFFFFF" },
        { AppTheme.ArcadeDark, "StoreMarkTextBrush", "#FF0B0B16" },
        { AppTheme.ArcadeDark, "SaveSlotIconBrush", "#FF23D9E7" },
        { AppTheme.HighContrast, "FiliFocusRingBrush", "#FFFFFFFF" },
        { AppTheme.HighContrast, "FiliFocusRingInnerBrush", "#FFFFFFFF" },
        { AppTheme.HighContrast, "StoreMarkScrimBrush", "#CC000000" },
        { AppTheme.HighContrast, "StoreMarkTextBrush", "#FFFFFFFF" },
        { AppTheme.HighContrast, "SaveSlotIconBrush", "#FF000000" },
    };

    private static T WithPalette<T>(AppTheme theme, Func<Application, T> read)
    {
        var app = Application.Current!;
        ThemeManager.ApplyTheme(theme);
        try
        {
            return read(app);
        }
        finally
        {
            ThemeManager.ApplyTheme(AppTheme.ArcadeDark);
        }
    }

    [Theory]
    [MemberData(nameof(Brushes))]
    public Task APaletteBrushIsItsIntendedColour(AppTheme theme, string key, string expected) => UiThread.RunAsync(() =>
    {
        var colour = WithPalette(theme, app =>
            Assert.IsAssignableFrom<ISolidColorBrush>(app.FindResource(key)).Color);

        Assert.Equal(Color.Parse(expected), colour);
    });

    [Theory]
    [InlineData(AppTheme.ArcadeDark, 3.0)]
    [InlineData(AppTheme.HighContrast, 2.0)]
    public Task TheFocusRingThicknessIsThePalettes(AppTheme theme, double expected) => UiThread.RunAsync(() =>
    {
        var thickness = WithPalette(theme, app => Assert.IsType<double>(app.FindResource("FiliFocusRingThickness")));

        Assert.Equal(expected, thickness);
    });

    [Theory]
    [InlineData(AppTheme.ArcadeDark)]
    [InlineData(AppTheme.HighContrast)]
    public Task ASaveSlotIconHoldsThreeToOneOnTheAvatarGround(AppTheme theme) => UiThread.RunAsync(() =>
    {
        // The default avatar's ground is lines-inputs (the theme's avatar style); an icon needs 3:1.
        var (icon, ground) = WithPalette(theme, app => (
            Assert.IsAssignableFrom<ISolidColorBrush>(app.FindResource("SaveSlotIconBrush")).Color,
            Assert.IsType<Color>(app.FindResource("FiliLinesInputsColor"))));

        Assert.True(Contrast(icon, ground) >= 3, $"{icon} on {ground}: {Contrast(icon, ground):0.00}:1");
    });

    [Theory]
    [InlineData(AppTheme.ArcadeDark)]
    [InlineData(AppTheme.HighContrast)]
    public Task APlainAvatarsTextHoldsFourAndAHalfToOne(AppTheme theme) => UiThread.RunAsync(() =>
    {
        // A plain avatar (the achievement lock, initials with no colour class) is the avatar
        // text colour on lines-inputs; text needs 4.5:1, which also covers an icon's 3:1.
        var (text, ground) = WithPalette(theme, app => (
            Assert.IsType<Color>(app.FindResource("FiliAvatarTextColor")),
            Assert.IsType<Color>(app.FindResource("FiliLinesInputsColor"))));

        Assert.True(Contrast(text, ground) >= 4.5, $"{text} on {ground}: {Contrast(text, ground):0.00}:1");
    });

    private static double Contrast(Color a, Color b)
    {
        var (la, lb) = (Luminance(a), Luminance(b));
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    private static double Luminance(Color c)
    {
        static double Channel(byte v)
        {
            var s = v / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
    }
}
