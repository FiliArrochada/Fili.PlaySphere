using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Fili.PlaySphere.ViewModels.Dialogs;

namespace Fili.PlaySphere.Services;

public interface IDialogService
{
    /// <summary>Dialogs currently open, bottom to top. The shell renders the topmost.</summary>
    ObservableCollection<DialogViewModelBase> OpenDialogs { get; }

    DialogViewModelBase? TopDialog { get; }
    bool HasOpenDialog { get; }

    Task<TResult?> ShowAsync<TResult>(DialogViewModel<TResult> dialog);
    /// <param name="confirmLabel">The confirm button's text; "Delete" in the UI language when null.</param>
    Task<bool> ConfirmAsync(string title, string message, string? confirmLabel = null, bool destructive = true);
    Task ShowMessageAsync(string title, string message, string icon = "IconInfo");

    /// <summary>Dismiss the topmost dialog (Escape / scrim tap / back).</summary>
    void DismissTop();
}

public partial class DialogService : ObservableObject, IDialogService
{
    private readonly Localizer _localizer;

    public DialogService(Localizer localizer) => _localizer = localizer;

    public ObservableCollection<DialogViewModelBase> OpenDialogs { get; } = new();

    public DialogViewModelBase? TopDialog => OpenDialogs.LastOrDefault();
    public bool HasOpenDialog => OpenDialogs.Count > 0;

    public async Task<TResult?> ShowAsync<TResult>(DialogViewModel<TResult> dialog)
    {
        dialog.CloseRequested = () =>
        {
            OpenDialogs.Remove(dialog);
            RaiseChanged();
        };
        OpenDialogs.Add(dialog);
        RaiseChanged();
        return await dialog.Result;
    }

    public Task<bool> ConfirmAsync(string title, string message, string? confirmLabel = null, bool destructive = true) =>
        ShowAsync(new ConfirmDialogViewModel(title, message, confirmLabel ?? _localizer.Current.Common_Delete, destructive));

    public Task ShowMessageAsync(string title, string message, string icon = "IconInfo") =>
        ShowAsync(new MessageDialogViewModel(title, message, icon));

    public void DismissTop() => TopDialog?.Dismiss();

    private void RaiseChanged()
    {
        OnPropertyChanged(nameof(TopDialog));
        OnPropertyChanged(nameof(HasOpenDialog));
    }
}
