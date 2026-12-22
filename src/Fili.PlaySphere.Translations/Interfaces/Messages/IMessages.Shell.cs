namespace Fili.PlaySphere.Translations.Interfaces;

public partial interface IMessages
{
    /// <summary>Takes {0}: the app name and version; {1}: the app-data folder.</summary>
    string Shell_AboutMessage { get; }
    /// <summary>Takes {0}: the app name.</summary>
    string Shell_AboutTitle { get; }
    string Shell_Activity { get; }
    string Shell_AllStores { get; }
    string Shell_Back { get; }
    string Shell_ClearAll { get; }
    string Shell_CloseNotifications { get; }
    string Shell_CollapseExpandSidebar { get; }
    string Shell_CollapseOrExpandTheSidebar { get; }
    string Shell_Community { get; }
    string Shell_Documentation { get; }
    string Shell_GoBack { get; }
    string Shell_Home { get; }
    string Shell_LibraryHeading { get; }
    string Shell_LocalProfile { get; }
    string Shell_ManageHeading { get; }
    string Shell_More { get; }
    string Shell_MoreDestinations { get; }
    string Shell_Notifications { get; }
    string Shell_NotificationsAndActivity { get; }
    string Shell_OpenInYourBrowser { get; }
    string Shell_OpenRomAndPlay { get; }
    /// <summary>Takes {0}: the link's name.</summary>
    string Shell_OpensInYourBrowser { get; }
    string Shell_PlayerOne { get; }
    string Shell_PlayerOneLocalProfile { get; }
    string Shell_PlayerOneShort { get; }
    string Shell_PlayerProfile { get; }
    string Shell_Profile { get; }
    string Shell_ProfilePlaceholder { get; }
    string Shell_ProfilePlayerOne { get; }
    string Shell_Quit { get; }
    string Shell_ReportAProblem { get; }
    string Shell_SearchName { get; }
    string Shell_StoresHeading { get; }
    string Shell_SupportTheProject { get; }
    string Shell_VersionAndWhatIsNew { get; }
    string Shell_VersionTip { get; }
}
