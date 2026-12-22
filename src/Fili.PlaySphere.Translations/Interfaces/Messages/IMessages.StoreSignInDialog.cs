namespace Fili.PlaySphere.Translations.Interfaces;

public partial interface IMessages
{
    string StoreSignInDialog_CodeLabel { get; }
    string StoreSignInDialog_CodePlaceholder { get; }
    string StoreSignInDialog_CouldNotOpenBrowser { get; }
    string StoreSignInDialog_LinkLabel { get; }
    string StoreSignInDialog_OpenInBrowser { get; }
    string StoreSignInDialog_OpenSignInPageInBrowser { get; }
    string StoreSignInDialog_OpenTheStoreSLoginPage { get; }
    string StoreSignInDialog_Opened { get; }
    string StoreSignInDialog_PasswordNote { get; }
    string StoreSignInDialog_PasteWhatTheStoreGaveYou { get; }
    string StoreSignInDialog_SignIn { get; }
    /// <summary>Takes {0}: the store name.</summary>
    string StoreSignInDialog_Title { get; }
}
