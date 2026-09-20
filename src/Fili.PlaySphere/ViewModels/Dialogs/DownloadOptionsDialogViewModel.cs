using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Models;

namespace Fili.PlaySphere.ViewModels.Dialogs;

public record DownloadOptions(string Region, bool WifiOnly, bool AutoInstall);

/// <summary>Mock pre-download options sheet.</summary>
public partial class DownloadOptionsDialogViewModel : DialogViewModel<DownloadOptions>
{
    public DownloadOptionsDialogViewModel(Game game, bool wifiOnlyDefault)
    {
        Game = game;
        _wifiOnly = wifiOnlyDefault;
        _selectedRegion = game.Region;
    }

    public Game Game { get; }
    public string[] Regions { get; } = { "World", "NTSC-U", "NTSC-J", "PAL" };

    [ObservableProperty]
    private string _selectedRegion;

    [ObservableProperty]
    private bool _wifiOnly;

    [ObservableProperty]
    private bool _autoInstall = true;

    [RelayCommand]
    private void StartDownload() => Close(new DownloadOptions(SelectedRegion, WifiOnly, AutoInstall));

    [RelayCommand]
    private void Cancel() => Close(null);
}
