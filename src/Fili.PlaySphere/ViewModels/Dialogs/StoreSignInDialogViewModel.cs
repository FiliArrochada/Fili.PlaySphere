using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.Stores;
using Fili.PlaySphere.Translations;

namespace Fili.PlaySphere.ViewModels.Dialogs;

/// <summary>
/// Real OAuth sign-in: opens the store's own login page in the system browser,
/// then accepts the authorization code the store hands back. Credentials are
/// only ever entered on the store's website, never in this app.
/// </summary>
public partial class StoreSignInDialogViewModel : DialogViewModel<bool>
{
    private readonly IStoreAuthenticator _authenticator;
    private readonly Localizer _localizer;

    public StoreSignInDialogViewModel(GameStore store, IStoreAuthenticator authenticator, Localizer localizer)
    {
        Store = store;
        _authenticator = authenticator;
        _localizer = localizer;
    }

    private ITranslations T => _localizer.Current;

    public GameStore Store { get; }
    public string Title => string.Format(T.StoreSignInDialog_Title, Store.Name);
    public string Instructions => _authenticator.Instructions;
    public string AuthorizationUrl => _authenticator.AuthorizationUrl;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SignInCommand))]
    private string _pastedValue = "";

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _error = "";

    [ObservableProperty]
    private bool _browserOpened;

    public bool HasError => !string.IsNullOrEmpty(Error);

    partial void OnErrorChanged(string value) => OnPropertyChanged(nameof(HasError));

    [RelayCommand]
    private void OpenBrowser()
    {
        Error = "";
        BrowserOpened = BrowserLauncher.TryOpen(AuthorizationUrl);
        if (!BrowserOpened)
            Error = T.StoreSignInDialog_CouldNotOpenBrowser;
    }

    private bool CanSignIn() => !string.IsNullOrWhiteSpace(PastedValue) && !IsBusy;

    [RelayCommand(CanExecute = nameof(CanSignIn))]
    private async Task SignIn()
    {
        IsBusy = true;
        Error = "";
        try
        {
            var result = await _authenticator.CompleteSignInAsync(PastedValue.Trim());
            if (result.Success)
            {
                Close(true);
                return;
            }
            Error = result.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void Cancel() => Close(false);
}
