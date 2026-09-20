using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;

namespace Fili.PlaySphere.ViewModels.Dialogs;

/// <summary>
/// Base for overlay dialogs hosted by the shell. Overlays (rather than native
/// windows) work uniformly on desktop, mobile and browser targets.
/// </summary>
public abstract partial class DialogViewModelBase : ViewModelBase
{
    internal Action? CloseRequested { get; set; }

    /// <summary>Escape / scrim-tap dismissal.</summary>
    [RelayCommand]
    public virtual void Dismiss() => CloseRequested?.Invoke();
}

public abstract class DialogViewModel<TResult> : DialogViewModelBase
{
    private readonly TaskCompletionSource<TResult?> _completion = new();

    public Task<TResult?> Result => _completion.Task;

    protected void Close(TResult? result)
    {
        _completion.TrySetResult(result);
        CloseRequested?.Invoke();
    }

    public override void Dismiss() => Close(default);
}
