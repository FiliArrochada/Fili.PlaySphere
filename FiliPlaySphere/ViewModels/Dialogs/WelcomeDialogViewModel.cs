using CommunityToolkit.Mvvm.Input;

namespace FiliPlaySphere.ViewModels.Dialogs;

/// <summary>First-launch welcome overlay.</summary>
public partial class WelcomeDialogViewModel : DialogViewModel<bool>
{
    [RelayCommand]
    private void Start() => Close(true);
}
