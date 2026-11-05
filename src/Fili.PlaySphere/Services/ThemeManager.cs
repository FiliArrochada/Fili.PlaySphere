using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.Styling;
using Fili.PlaySphere.Models;

namespace Fili.PlaySphere.Services;

/// <summary>
/// Swaps palette resource dictionaries (arcade dark / high contrast) and
/// toggles the motion style set for the reduced-motion preference.
/// All themed brushes are consumed via DynamicResource so swaps apply live.
/// </summary>
public static class ThemeManager
{
    private static ResourceInclude? _currentPalette;
    private static Avalonia.Styling.IStyle? _motionStyles;
    private static bool _motionAttached;

    public static void Initialize(Application app)
    {
        // Palette.Dark is merged in App.axaml; capture it so it can be swapped.
        foreach (var merged in app.Resources.MergedDictionaries)
        {
            if (merged is ResourceInclude include &&
                include.Source?.OriginalString.Contains("Palette.") == true)
            {
                _currentPalette = include;
                break;
            }
        }

        // Motion styles live in their own detachable StyleInclude (Motion.axaml).
        foreach (var style in app.Styles)
        {
            if (style is StyleInclude styleInclude &&
                styleInclude.Source?.OriginalString.Contains("Motion.axaml") == true)
            {
                _motionStyles = styleInclude;
                _motionAttached = true;
                break;
            }
        }
    }

    public static void ApplyTheme(AppTheme theme)
    {
        var app = Application.Current;
        if (app == null)
            return;

        var uri = theme == AppTheme.HighContrast
            ? "avares://Fili.PlaySphere/Styles/Palette.HighContrast.axaml"
            : "avares://Fili.PlaySphere/Styles/Palette.Dark.axaml";

        var include = new ResourceInclude(new Uri("avares://Fili.PlaySphere/"))
        {
            Source = new Uri(uri)
        };

        if (_currentPalette != null)
        {
            var index = app.Resources.MergedDictionaries.IndexOf(_currentPalette);
            if (index >= 0)
            {
                app.Resources.MergedDictionaries[index] = include;
                _currentPalette = include;
                return;
            }
        }

        app.Resources.MergedDictionaries.Add(include);
        _currentPalette = include;
    }

    public static void ApplyReducedMotion(bool reduced)
    {
        var app = Application.Current;
        if (app == null)
            return;

        app.Resources["FiliReducedMotion"] = reduced;
        if (_motionStyles == null)
            return;

        if (reduced && _motionAttached)
        {
            app.Styles.Remove(_motionStyles);
            _motionAttached = false;
        }
        else if (!reduced && !_motionAttached)
        {
            app.Styles.Add(_motionStyles);
            _motionAttached = true;
        }
    }
}
