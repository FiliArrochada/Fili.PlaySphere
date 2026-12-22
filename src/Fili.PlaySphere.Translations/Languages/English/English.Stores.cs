namespace Fili.PlaySphere.Translations.Languages;

public partial class English
{
    public string Stores_AmazonDescription => "Prime Gaming grabs and Amazon exclusives, via the nile CLI.";
    public string Stores_BackendProbeFailed => "Backend probe failed: {0}";
    public string Stores_Counts_Many => "{0} games · {1} installed";
    public string Stores_Counts_One => "{0} game · {1} installed";
    public string Stores_EpicDescription => "Weekly free games and the Unreal ecosystem, driven by the legendary CLI.";
    public string Stores_EpicOfflineImportHint => "Point at a folder holding your Epic game installs (for example the folder Epic installs into, or a copied/backed-up game). Each subfolder becomes a game and its executable is detected automatically — installers, uninstallers and redistributables are ignored. These games launch straight from disk: no sign-in, no legendary CLI, no internet.";
    public string Stores_GogDescription => "DRM-free installers and lovingly patched classics, via gogdl.";
    public string Stores_GogOfflineImportHint => "Point at a folder of GOG installs (e.g. “GOG Games”, or offline-installer output). Each game is read from its goggame-*.info manifest when present — giving the real title and play task — otherwise the executable is detected automatically. Being DRM-free, these run straight from disk with no sign-in and no internet.";
    public string Stores_HowLinkingWorksBody => "Each store is driven by its own backend — steam-client for Steam, legendary for Epic, gogdl for GOG and nile for Amazon. Games already on this machine (local installs and folders you add) are imported automatically and stay playable with no sign-in, no store connection and no internet. Signing in to GOG or Epic is optional: it only adds the rest of your account's library. Stores with no backend fall back to “Connect (demo)”, which just loads fictional sample data.";
    public string Stores_HowStoreLinkingWorks => "How store linking works";
    public string Stores_ImportedFrom => "Imported from {0}.";
    public string Stores_Intro => "Link your store accounts and bring every launcher's library into the sphere. Auth and sync are simulated in this prototype.";
    public string Stores_Linked => "Linked";
    public string Stores_LocalAccount => "Local account";
    public string Stores_LocalInstalls => "Local installs";
    public string Stores_NoBackendImplemented => "No backend implemented yet.";
    public string Stores_NoGamesYet => "No games yet";
    public string Stores_NoRealBackendAttached => "This game has no real backend attached.";
    public string Stores_SteamDescription => "The biggest PC catalogue, playtime tracking and cloud saves.";
    public string Stores_StoreGames => "Store games";
    public string Stores_UnknownDeveloper => "Unknown";
}
