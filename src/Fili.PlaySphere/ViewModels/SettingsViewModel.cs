using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.Streaming;
using Fili.PlaySphere.Translations;

namespace Fili.PlaySphere.ViewModels;

public class CoreInfo
{
    public required string ConsoleName { get; init; }
    public required string CoreName { get; init; }
    public required string Version { get; init; }

    public string Summary => $"{CoreName} · v{Version}";
}

/// <summary>A row of the language selector; a null code follows the operating system.</summary>
public sealed partial class LanguageOption(string? code, string name) : ObservableObject
{
    /// <summary>The ISO 639-2 code saved in config.json; null follows the operating system.</summary>
    public string? Code { get; } = code;

    /// <summary>A language's own name; "System default" in the UI language.</summary>
    [ObservableProperty] private string _name = name;
}

/// <summary>A row of the theme selector: the theme, and its label in the UI language.</summary>
public sealed partial class ThemeOption(AppTheme value, string name) : ObservableObject
{
    public AppTheme Value { get; } = value;

    [ObservableProperty] private string _name = name;
}

/// <summary>A row of the developer screen-state selector: the state, and its label in the UI language.</summary>
public sealed partial class DevStateOption(DevScreenState value, string name) : ObservableObject
{
    public DevScreenState Value { get; } = value;

    [ObservableProperty] private string _name = name;
}

public partial class SettingsViewModel : PageViewModel
{
    private readonly AppServices _services;

    public SettingsViewModel(AppServices services)
    {
        _services = services;

        ThemeOptions = new[]
        {
            new ThemeOption(AppTheme.ArcadeDark, T.Settings_ThemeArcadeDark),
            new ThemeOption(AppTheme.HighContrast, T.Settings_ThemeHighContrast),
        };
        _selectedTheme = ThemeOptions.First(o => o.Value ==
            (services.Settings.Theme == AppTheme.HighContrast ? AppTheme.HighContrast : AppTheme.ArcadeDark));
        DevStateOptions = System.Enum.GetValues<DevScreenState>()
            .Select(state => new DevStateOption(state, DevStateName(state)))
            .ToArray();
        _selectedDevState = DevStateOptions.FirstOrDefault(o => o.Value == services.Library.DevState)
                            ?? DevStateOptions[0];
        _reducedMotion = services.Settings.ReducedMotion;
        LanguageOptions = new[] { new LanguageOption(null, services.Localizer.Current.Settings_SystemLanguage) }
            .Concat(services.Localizer.Available.Select(l => new LanguageOption(l.Iso6392, l.DisplayName)))
            .ToArray();
        _selectedLanguage = LanguageOptions.FirstOrDefault(o => o.Code == services.Config.Language) ?? LanguageOptions[0];
        _autoSyncSaves = services.Settings.AutoSyncSaves;
        _wifiOnly = services.Downloads.WifiOnly;
        _loadDemoContent = services.Config.LoadDemoContent;
        _autoSyncStores = services.Config.AutoSyncStoresOnLaunch;
        _downloadCoverArt = services.Config.DownloadCoverArt;
        var sunshine = services.Sunshine.Logins.Load();
        _sunshineUsername = sunshine?.Username ?? "";
        _sunshinePassword = sunshine?.Password ?? "";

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

    public override string Title => T.Settings_Settings;

    private ITranslations T => _services.Localizer.Current;

    /// <summary>The option rows keep their instances (the selection rides on them) and take the new labels.</summary>
    protected override void OnLanguageChanged()
    {
        LanguageOptions[0].Name = T.Settings_SystemLanguage;
        foreach (var option in ThemeOptions)
            option.Name = option.Value == AppTheme.HighContrast ? T.Settings_ThemeHighContrast : T.Settings_ThemeArcadeDark;
        foreach (var option in DevStateOptions)
            option.Name = DevStateName(option.Value);
        base.OnLanguageChanged();
    }

    private string DevStateName(DevScreenState state) => state switch
    {
        DevScreenState.Loading => T.Settings_DevStateLoading,
        DevScreenState.Empty => T.Settings_DevStateEmpty,
        DevScreenState.Error => T.Settings_DevStateError,
        DevScreenState.Offline => T.Settings_DevStateOffline,
        _ => T.Settings_DevStateNormal,
    };

    // ---- Appearance ----
    public ThemeOption[] ThemeOptions { get; }

    [ObservableProperty] private ThemeOption _selectedTheme;
    [ObservableProperty] private bool _reducedMotion;

    partial void OnSelectedThemeChanged(ThemeOption value)
    {
        if (value != null)
            _services.Settings.Theme = value.Value;
    }

    partial void OnReducedMotionChanged(bool value) =>
        _services.Settings.ReducedMotion = value;

    // ---- Language ----
    /// <summary>"System default" first, which follows the operating system, then every language in the build.</summary>
    public LanguageOption[] LanguageOptions { get; }

    [ObservableProperty] private LanguageOption _selectedLanguage;

    partial void OnSelectedLanguageChanged(LanguageOption value)
    {
        _services.Config.Language = value.Code;
        _services.Config.Save();
        _services.Localizer.SetLanguage(value.Code);
    }

    // ---- Library folders (mock) ----
    public ObservableCollection<string> LibraryFolders { get; } = new()
    {
        "~/Games/Fili.PlaySphere/roms",
        "~/Games/Fili.PlaySphere/arcade",
    };

    [RelayCommand]
    private Task AddFolder() =>
        _services.Dialogs.ShowMessageAsync(
            T.Settings_AddLibraryFolder,
            T.Settings_AddLibraryFolderMessage,
            "IconFolder");

    // ---- Emulator cores / controllers ----
    public ObservableCollection<CoreInfo> Cores { get; }
    public ObservableCollection<string> ControllerProfiles { get; }

    [RelayCommand]
    private Task CheckCoreUpdates() =>
        _services.Dialogs.ShowMessageAsync(
            T.Settings_EmulatorCores,
            T.Settings_CoreUpdatesMessage,
            "IconChip");

    [RelayCommand]
    private Task ConfigureController(string? profile) =>
        _services.Dialogs.ShowMessageAsync(
            T.Common_ControllerProfile,
            string.Format(T.Settings_ControllerMappingMessage, profile),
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

    // ---- Streaming: this machine's Sunshine ----
    public bool CanHostStreams => _services.Sunshine.IsSupported;

    public string SunshineLoginHelp => _services.Sunshine.Logins.CanRemember
        ? T.Settings_SunshineLoginHelp
        : T.Settings_SunshineLoginNotKeptHelp;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SyncSunshineCommand), nameof(RemoveFromSunshineCommand))]
    private string _sunshineUsername;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SyncSunshineCommand), nameof(RemoveFromSunshineCommand))]
    private string _sunshinePassword;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SyncSunshineCommand), nameof(RemoveFromSunshineCommand))]
    private bool _isSunshineBusy;

    /// <summary>How the last sync went; null before the first.</summary>
    [ObservableProperty] private string? _sunshineStatus;

    private bool CanReachSunshine =>
        !IsSunshineBusy && !string.IsNullOrWhiteSpace(SunshineUsername) && !string.IsNullOrEmpty(SunshinePassword);

    [RelayCommand(CanExecute = nameof(CanReachSunshine))]
    private Task SyncSunshine() => WithSunshineAsync(_services.Sunshine.SyncAsync);

    [RelayCommand(CanExecute = nameof(CanReachSunshine))]
    private Task RemoveFromSunshine() => WithSunshineAsync(async login => await _services.Sunshine.RemoveAsync(login));

    private async Task WithSunshineAsync(Func<SunshineLogin, Task<GameSyncResult?>> action)
    {
        IsSunshineBusy = true;
        SunshineStatus = T.Settings_SunshineWorking;
        try
        {
            var result = await action(new SunshineLogin(SunshineUsername.Trim(), SunshinePassword));
            SunshineStatus = result == null
                ? T.Settings_SunshineNoGames
                : string.Format(T.Settings_SunshineSynced, result.Added, result.Updated, result.Removed);
        }
        catch (SunshineLoginException)
        {
            SunshineStatus = T.Settings_SunshineLoginRefused;
        }
        catch (Exception ex)
        {
            SunshineStatus = string.Format(T.Settings_SunshineFailed, ex.Message);
        }
        finally
        {
            IsSunshineBusy = false;
        }
    }

    // ---- Saves & sync ----
    [ObservableProperty] private bool _autoSyncSaves;

    partial void OnAutoSyncSavesChanged(bool value) => _services.Settings.AutoSyncSaves = value;

    [RelayCommand]
    private Task SyncNow() =>
        _services.Dialogs.ShowMessageAsync(
            T.Settings_CloudSync,
            T.Settings_CloudSyncMessage,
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
    /// <summary>Every <see cref="DevScreenState"/>, in declaration order (Normal first).</summary>
    public DevStateOption[] DevStateOptions { get; }

    [ObservableProperty] private DevStateOption _selectedDevState;

    partial void OnSelectedDevStateChanged(DevStateOption value)
    {
        if (value != null)
            _services.Library.DevState = value.Value;
    }

    public string AboutText => string.Format(T.Settings_AboutText, "Fili.PlaySphere 0.1.0");
}
