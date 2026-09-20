using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;

namespace Fili.PlaySphere.ViewModels;

public class CoreInfo
{
    public required string ConsoleName { get; init; }
    public required string CoreName { get; init; }
    public required string Version { get; init; }

    public string Summary => $"{CoreName} · v{Version}";
}

public partial class SettingsViewModel : PageViewModel
{
    private readonly AppServices _services;

    public SettingsViewModel(AppServices services)
    {
        _services = services;

        _selectedTheme = services.Settings.Theme == AppTheme.HighContrast
            ? "High contrast"
            : "Arcade dark";
        _reducedMotion = services.Settings.ReducedMotion;
        _selectedLanguage = services.Settings.Language;
        _autoSyncSaves = services.Settings.AutoSyncSaves;
        _wifiOnly = services.Downloads.WifiOnly;
        _selectedDevState = services.Library.DevState.ToString();
        _loadDemoContent = services.Config.LoadDemoContent;
        _autoSyncStores = services.Config.AutoSyncStoresOnLaunch;
        _downloadCoverArt = services.Config.DownloadCoverArt;

        // Real emulator cores first, then the demo universe's fictional cores.
        Cores = new ObservableCollection<CoreInfo>(
            services.Emulation.Cores.Select(meta => new CoreInfo
            {
                ConsoleName = string.Join(" / ", meta.Systems),
                CoreName = meta.Name,
                Version = meta.Version
            })
            .Concat(services.Library.Consoles.Select(c => new CoreInfo
            {
                ConsoleName = c.Name,
                CoreName = c.EmulatorCore,
                Version = c.CoreVersion
            })));

        ControllerProfiles = new ObservableCollection<string>(
            services.Library.Consoles.Select(c => c.ControllerProfile).Distinct());
    }

    public override string Title => "Settings";

    // ---- Appearance ----
    public string[] ThemeOptions { get; } = { "Arcade dark", "High contrast" };

    [ObservableProperty] private string _selectedTheme;
    [ObservableProperty] private bool _reducedMotion;

    partial void OnSelectedThemeChanged(string value) =>
        _services.Settings.Theme = value == "High contrast" ? AppTheme.HighContrast : AppTheme.ArcadeDark;

    partial void OnReducedMotionChanged(bool value) =>
        _services.Settings.ReducedMotion = value;

    // ---- Language ----
    public string[] LanguageOptions { get; } = { "English", "Español", "Français", "Deutsch", "Português", "日本語" };

    [ObservableProperty] private string _selectedLanguage;

    partial void OnSelectedLanguageChanged(string value) => _services.Settings.Language = value;

    // ---- Library folders (mock) ----
    public ObservableCollection<string> LibraryFolders { get; } = new()
    {
        "~/Games/Fili.PlaySphere/roms",
        "~/Games/Fili.PlaySphere/arcade",
    };

    [RelayCommand]
    private Task AddFolder() =>
        _services.Dialogs.ShowMessageAsync(
            "Add library folder",
            "Folder pickers connect to platform storage APIs later; this is a placeholder.",
            "IconFolder");

    // ---- Emulator cores / controllers ----
    public ObservableCollection<CoreInfo> Cores { get; }
    public ObservableCollection<string> ControllerProfiles { get; }

    [RelayCommand]
    private Task CheckCoreUpdates() =>
        _services.Dialogs.ShowMessageAsync(
            "Emulator cores",
            "Core updates are mocked. vertexgl 0.9.8 is listed as available in the activity feed.",
            "IconChip");

    [RelayCommand]
    private Task ConfigureController(string? profile) =>
        _services.Dialogs.ShowMessageAsync(
            "Controller profile",
            $"Mapping for “{profile}” opens the controller configurator once input APIs are wired up.",
            "IconGamepad");

    // ---- Downloads ----
    [ObservableProperty] private bool _wifiOnly;

    partial void OnWifiOnlyChanged(bool value) => _services.Downloads.WifiOnly = value;

    // ---- Stores ----
    [ObservableProperty] private bool _autoSyncStores;

    partial void OnAutoSyncStoresChanged(bool value)
    {
        _services.Config.AutoSyncStoresOnLaunch = value;
        _services.Config.Save();
    }

    [ObservableProperty] private bool _downloadCoverArt;

    partial void OnDownloadCoverArtChanged(bool value)
    {
        _services.Config.DownloadCoverArt = value;
        _services.Config.Save();
    }

    public string StoreInstallPath => "~/Games/Fili.PlaySphere/<store>/<game>";

    [RelayCommand]
    private void ManageStores() => AppCommands.OpenSection.Execute("Stores");

    // ---- Saves & sync ----
    [ObservableProperty] private bool _autoSyncSaves;

    partial void OnAutoSyncSavesChanged(bool value) => _services.Settings.AutoSyncSaves = value;

    [RelayCommand]
    private Task SyncNow() =>
        _services.Dialogs.ShowMessageAsync(
            "Cloud sync",
            "Cloud save sync is a placeholder. Saves show mock sync states on the Saves screen.",
            "IconCloud");

    // ---- Accessibility ----
    [ObservableProperty] private bool _showHiddenAchievementHints;

    partial void OnShowHiddenAchievementHintsChanged(bool value) =>
        _services.Settings.ShowHiddenAchievementHints = value;

    // ---- Content packs ----
    /// <summary>
    /// The demo universe only loads in Debug_DataTest builds, so the toggle below
    /// is hidden in Debug/Release where flipping it would do nothing.
    /// </summary>
    public bool IsDataTestBuild => AppConfig.IsDataTest;

    [ObservableProperty] private bool _loadDemoContent;

    partial void OnLoadDemoContentChanged(bool value)
    {
        _services.Config.LoadDemoContent = value;
        _services.Config.Save();
    }

    // ---- Developer: preview screen states ----
    public string[] DevStateOptions { get; } =
        { "Normal", "Loading", "Empty", "Error", "Offline" };

    [ObservableProperty] private string _selectedDevState;

    partial void OnSelectedDevStateChanged(string value)
    {
        if (System.Enum.TryParse<DevScreenState>(value, out var state))
            _services.Library.DevState = state;
    }

    public string AboutText =>
        "Fili.PlaySphere 0.1.0 — interactive interface prototype. " +
        "Emulation, downloads, accounts and cloud services are mocked.";
}
