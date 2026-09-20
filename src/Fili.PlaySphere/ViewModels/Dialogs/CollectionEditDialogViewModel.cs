using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Fili.PlaySphere.ViewModels.Dialogs;

public record CollectionEditResult(string Name, string Description);

/// <summary>Create a new collection or rename an existing one.</summary>
public partial class CollectionEditDialogViewModel : DialogViewModel<CollectionEditResult>
{
    public CollectionEditDialogViewModel(string? existingName = null, string? existingDescription = null)
    {
        IsRename = existingName != null;
        _name = existingName ?? "";
        _description = existingDescription ?? "";
    }

    public bool IsRename { get; }
    public string Title => IsRename ? "Rename collection" : "New collection";
    public string ConfirmLabel => IsRename ? "Save" : "Create";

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
