using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;

namespace Fili.PlaySphere.ViewModels.Dialogs;

public enum SaveDetailsAction
{
    None,
    Restored,
    Deleted,
    OpenGame
}

public partial class SaveDetailsDialogViewModel : DialogViewModel<SaveDetailsAction>
{
    private readonly IDialogService _dialogs;

    public SaveDetailsDialogViewModel(SaveFile save, Game? game, IDialogService dialogs)
    {
        Save = save;
        Game = game;
        _dialogs = dialogs;
    }

    public SaveFile Save { get; }
    public Game? Game { get; }
    public string GameTitle => Game?.Title ?? "Unknown game";
    public string EmulatorCore => Game?.EmulatorCore ?? "filisphere-core";

    [RelayCommand]
    private void Restore() => Close(SaveDetailsAction.Restored);

    [RelayCommand]
    private async Task Export() =>
        await _dialogs.ShowMessageAsync(
            "Export save",
            "Exporting will be available once storage providers are connected. This is a placeholder action.");

    [RelayCommand]
    private void Delete() => Close(SaveDetailsAction.Deleted);

    [RelayCommand]
    private void OpenGame() => Close(SaveDetailsAction.OpenGame);

    [RelayCommand]
    private void CloseDialog() => Close(SaveDetailsAction.None);
}
