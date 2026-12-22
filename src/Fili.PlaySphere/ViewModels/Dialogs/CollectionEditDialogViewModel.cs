using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Translations;

namespace Fili.PlaySphere.ViewModels.Dialogs;

public record CollectionEditResult(string Name, string Description);

/// <summary>Create a new collection or rename an existing one.</summary>
public partial class CollectionEditDialogViewModel : DialogViewModel<CollectionEditResult>
{
    private readonly ITranslations _t;

    /// <param name="translations">
    /// The UI language, from the caller's <c>Localizer.Current</c>; a dialog is never open across a
    /// language change.
    /// </param>
    /// <param name="existingName">The collection's name when renaming; null creates one.</param>
    /// <param name="existingDescription">The collection's description when renaming.</param>
    public CollectionEditDialogViewModel(
        ITranslations translations, string? existingName = null, string? existingDescription = null)
    {
        _t = translations;
        IsRename = existingName != null;
        _name = existingName ?? "";
        _description = existingDescription ?? "";
    }

    public bool IsRename { get; }
    public string Title => IsRename ? _t.Collections_RenameCollection : _t.Collections_NewCollection;
    public string ConfirmLabel => IsRename ? _t.CollectionEditDialog_Save : _t.CollectionEditDialog_Create;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    private string _name;

    [ObservableProperty]
    private string _description;

    private bool CanConfirm() => !string.IsNullOrWhiteSpace(Name);

    [RelayCommand(CanExecute = nameof(CanConfirm))]
    private void Confirm() => Close(new CollectionEditResult(Name.Trim(), Description.Trim()));

    [RelayCommand]
    private void Cancel() => Close(null);
}
