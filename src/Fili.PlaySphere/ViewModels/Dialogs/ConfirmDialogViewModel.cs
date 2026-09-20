using CommunityToolkit.Mvvm.Input;

namespace Fili.PlaySphere.ViewModels.Dialogs;

public partial class ConfirmDialogViewModel : DialogViewModel<bool>
{
    public ConfirmDialogViewModel(string title, string message, string confirmLabel, bool destructive)
    {
        Title = title;
        Message = message;
        ConfirmLabel = confirmLabel;
        IsDestructive = destructive;
    }

    public string Title { get; }
    public string Message { get; }
    public string ConfirmLabel { get; }
    public bool IsDestructive { get; }

    [RelayCommand]
    private void Confirm() => Close(true);

    [RelayCommand]
    private void Cancel() => Close(false);
}
