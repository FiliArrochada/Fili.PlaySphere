using CommunityToolkit.Mvvm.Input;

namespace Fili.PlaySphere.ViewModels.Dialogs;

/// <summary>Simple informational/error dialog with a single dismiss action.</summary>
public partial class MessageDialogViewModel : DialogViewModel<bool>
{
    public MessageDialogViewModel(string title, string message, string iconKey = "IconInfo")
    {
        Title = title;
        Message = message;
        IconKey = iconKey;
    }

    public string Title { get; }
    public string Message { get; }
    public string IconKey { get; }
    public bool IsError => IconKey == "IconWarning";

    [RelayCommand]
    private void Ok() => Close(true);
}
