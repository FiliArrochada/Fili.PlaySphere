namespace Fili.PlaySphere.Translations.Interfaces;

public partial interface IMessages
{
    string Commands_CancelDownload { get; }
    /// <summary>Takes {0}: the game title.</summary>
    string Commands_CancelDownloadMessage { get; }
    string Commands_CancelDownloadTitle { get; }
    string Commands_CantLoadRom { get; }
    /// <summary>Takes {0}: the store name; {1}: the backend's name, such as legendary.</summary>
    string Commands_DemoLaunchMessage { get; }
    string Commands_Disconnect { get; }
    string Commands_DisconnectMessage { get; }
    /// <summary>Takes {0}: the store name.</summary>
    string Commands_DisconnectTitle { get; }
    string Commands_FolderNotUsable { get; }
    string Commands_FolderNotUsableMessage { get; }
    string Commands_InstallViaBackend { get; }
    /// <summary>Takes {0}: the backend's name, such as legendary; {1}: the game title.</summary>
    string Commands_InstallViaBackendMessage { get; }
    string Commands_LaunchFailed { get; }
    /// <summary>Takes {0}: the console name; {1}: the emulator core's name.</summary>
    string Commands_LaunchingEmulatorMessage { get; }
    /// <summary>Takes {0}: the game title.</summary>
    string Commands_LaunchingTitle { get; }
    string Commands_Remove { get; }
    /// <summary>Takes {0}: the folder's path.</summary>
    string Commands_RemoveFolderMessage { get; }
    string Commands_RemoveFolderTitle { get; }
    string Commands_RemoveLibrary { get; }
    string Commands_RemoveLibraryMessage { get; }
    /// <summary>Takes {0}: the store name.</summary>
    string Commands_RemoveLibraryTitle { get; }
    /// <summary>Takes {0}: the error message.</summary>
    string Commands_RomCouldNotStart { get; }
    string Commands_SignOut { get; }
    string Commands_SignOutMessage { get; }
    /// <summary>Takes {0}: the store name.</summary>
    string Commands_SignOutTitle { get; }
    string Commands_SomethingWentWrong { get; }
    string Commands_StoreBackend { get; }
    string Commands_TheStoreBackend { get; }
    /// <summary>Takes {0}: the game's size, such as 2.1 GB; {1}: the store name.</summary>
    string Commands_UninstallMessage { get; }
    /// <summary>Takes {0}: the game title.</summary>
    string Commands_UninstallTitle { get; }
}
