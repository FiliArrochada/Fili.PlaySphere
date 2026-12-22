using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.Translations;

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
    private readonly Localizer _localizer;

    public SaveDetailsDialogViewModel(SaveFile save, Game? game, IDialogService dialogs, Localizer localizer)
    {
        Save = save;
        Game = game;
        _dialogs = dialogs;
        _localizer = localizer;
    }

    private ITranslations T => _localizer.Current;

    public SaveFile Save { get; }
    public Game? Game { get; }
    public string GameTitle => Game?.Title ?? T.SaveDetailsDialog_UnknownGame;
    public string EmulatorCore => Game?.EmulatorCore ?? "filisphere-core";

    [RelayCommand]
    private void Restore() => Close(SaveDetailsAction.Restored);

    [RelayCommand]
    private async Task Export() =>
        await _dialogs.ShowMessageAsync(T.Saves_ExportSave, T.Saves_ExportMessage);

    [RelayCommand]
    private void Delete() => Close(SaveDetailsAction.Deleted);

    [RelayCommand]
    private void OpenGame() => Close(SaveDetailsAction.OpenGame);

    [RelayCommand]
    private void CloseDialog() => Close(SaveDetailsAction.None);
}
