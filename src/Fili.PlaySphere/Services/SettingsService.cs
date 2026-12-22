using CommunityToolkit.Mvvm.ComponentModel;
using Fili.PlaySphere.Models;

namespace Fili.PlaySphere.Services;

public interface ISettingsService
{
    AppTheme Theme { get; set; }
    bool ReducedMotion { get; set; }
    bool ShowHiddenAchievementHints { get; set; }
    bool AutoSyncSaves { get; set; }
}

/// <summary>Local, in-memory settings. Theme changes are applied by ThemeManager.</summary>
public partial class SettingsService : ObservableObject, ISettingsService
{
    [ObservableProperty]
    private AppTheme _theme = AppTheme.ArcadeDark;

    [ObservableProperty]
    private bool _reducedMotion;

    [ObservableProperty]
    private bool _showHiddenAchievementHints;

    [ObservableProperty]
    private bool _autoSyncSaves = true;

    partial void OnThemeChanged(AppTheme value) => ThemeManager.ApplyTheme(value);

    partial void OnReducedMotionChanged(bool value) => ThemeManager.ApplyReducedMotion(value);
}
