using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.Translations;

namespace Fili.PlaySphere.ViewModels;

/// <summary>Shell view model: navigation destinations, top-bar state and overlays.</summary>
public partial class MainViewModel : ViewModelBase
{
    private readonly AppServices _services;
    private readonly SearchViewModel _search;

    /// <summary>Design-time only.</summary>
    public MainViewModel() : this(new AppServices())
    {
    }

    public MainViewModel(AppServices services)
    {
        _services = services;

        var home = new HomeViewModel(services);
        var library = new LibraryViewModel(services);
        var consoles = new ConsolesViewModel(services);
        var stores = new StoresViewModel(services);
        var collections = new CollectionsViewModel(services);
        var downloads = new DownloadsViewModel(services);
        var saves = new SavesViewModel(services);
        var achievements = new AchievementsViewModel(services);
        var settings = new SettingsViewModel(services);
        _search = new SearchViewModel(services);

        // Keys are the sections' stable English names (AppCommands.OpenSection, PFS_START_SECTION);
        // the titles shown follow the UI language.
        var navItems = new List<NavItem>
        {
            new("Home", T.Shell_Home, "IconHome", home),
            new("Library", T.Library_Title, "IconLibrary", library),
            new("Consoles", T.Common_Consoles, "IconGamepad", consoles),
            new("Stores", T.Common_Stores, "IconStore", stores),
            new("Collections", T.Common_Collections, "IconStack", collections),
            new("Downloads", T.Common_Downloads, "IconDownload", downloads),
            new("Saves", T.Common_Saves, "IconSave", saves),
            new("Achievements", T.Common_Achievements, "IconTrophy", achievements),
            new("Settings", T.Settings_Settings, "IconSettings", settings),
        };
        // Last, so the compact bar's first four stay; the drawer lists it after Consoles.
        if (StreamingViewModel.IsSupported)
            navItems.Add(new("Streaming", T.Streaming_Title, "IconStream", new StreamingViewModel(services)));
        NavItems = navItems;

        // Sidebar groups, Heroic-style: library destinations, the store list,
        // then app management. These reuse the NavItem instances from NavItems,
        // so selection highlighting and badges stay in sync across sidebar,
        // rail and bottom nav.
        LibraryNavItems = StreamingViewModel.IsSupported
            ? Pick("Home", "Library", "Consoles", "Streaming", "Collections", "Saves", "Achievements")
            : Pick("Home", "Library", "Consoles", "Collections", "Saves", "Achievements");
        StoresNavItem = NavItems.First(i => i.Key == "Stores");
        ManageNavItems = Pick("Downloads", "Settings");

        // The drawer's nav menus. Stores is a group: "All stores" (the section) and one link per
        // storefront under it. MANAGE ends with Play a ROM, and the last group runs commands
        // rather than opening sections.
        StoreMenu = new ObservableCollection<object>();
        RebuildStoreMenu();
        services.Stores.Stores.CollectionChanged += (_, _) => RebuildStoreMenu();
        _manageMenu = new ObservableCollection<object>(ManageNavItems);
        _manageMenu.Add(BuildPlayRomAction());
        _linkMenu = new ObservableCollection<SidebarAction>(BuildLinkMenu());

        // Compact bottom bar: first four destinations plus a "More" flyout.
        CompactNavItems = NavItems.Take(4).ToList();
        OverflowNavItems = NavItems.Skip(4).ToList();

        IReadOnlyList<NavItem> Pick(params string[] keys) =>
            keys.Select(k => NavItems.First(i => i.Key == k)).ToList();

        if (services.Navigation is INotifyPropertyChanged navigationChanges)
            navigationChanges.PropertyChanged += OnNavigationChanged;
        if (services.Downloads is INotifyPropertyChanged downloadChanges)
            downloadChanges.PropertyChanged += OnDownloadsChanged;
        services.Localizer.PropertyChanged += OnLanguageChanged;

        services.Navigation.GoToSection(
            Environment.GetEnvironmentVariable("PFS_START_SECTION") is { Length: > 0 } startSection
                ? NavItems.FirstOrDefault(i => i.Key == startSection)?.Page ?? home
                : home);
        // Dev launch override, like PFS_START_SECTION/PFS_SKIP_WELCOME: start with
        // the sidebar collapsed to its rail (used for UI verification/screenshots).
        IsSidebarCollapsed =
            Environment.GetEnvironmentVariable("PFS_COLLAPSE_SIDEBAR") is { Length: > 0 };

        UpdateDownloadBadge();
    }

    public IReadOnlyList<NavItem> NavItems { get; }
    public IReadOnlyList<NavItem> CompactNavItems { get; }
    public IReadOnlyList<NavItem> OverflowNavItems { get; }

    /// <summary>Sidebar group: library-side destinations (our extras over Heroic).</summary>
    public IReadOnlyList<NavItem> LibraryNavItems { get; }

    /// <summary>Sidebar group: app management (download manager, settings).</summary>
    public IReadOnlyList<NavItem> ManageNavItems { get; }

    /// <summary>The "All stores" destination heading the sidebar's store group.</summary>
    public NavItem StoresNavItem { get; }

    /// <summary>One sidebar link per store, the way Heroic lists its storefronts.</summary>
    public ObservableCollection<GameStore> StoreLinks => _services.Stores.Stores;

    /// <summary>The drawer's Stores group: the "All stores" section, then <see cref="StoreLinks"/>.</summary>
    public ObservableCollection<object> StoreMenu { get; }

    /// <summary>The drawer's MANAGE group: <see cref="ManageNavItems"/>, then Play a ROM.</summary>
    public IReadOnlyList<object> ManageMenu => _manageMenu;

    private readonly ObservableCollection<object> _manageMenu;

    /// <summary>The drawer's last group: community and support links, then Quit on desktop.</summary>
    public IReadOnlyList<SidebarAction> LinkMenu => _linkMenu;

    private readonly ObservableCollection<SidebarAction> _linkMenu;

    private ITranslations T => _services.Localizer.Current;

    private void RebuildStoreMenu()
    {
        StoreMenu.Clear();
        StoreMenu.Add(StoresNavItem);
        foreach (var store in StoreLinks)
            StoreMenu.Add(store);
    }

    private SidebarAction BuildPlayRomAction() =>
        new(T.Home_PlayAROM, "IconPlay", T.Shell_OpenRomAndPlay,
            new RelayCommand(() => AppCommands.OpenRom.Execute(null)));

    private List<SidebarAction> BuildLinkMenu()
    {
        var links = new List<SidebarAction>();
        Link(T.Shell_Documentation, "IconBook", AppLinks.Documentation);
        Link(T.Shell_Community, "IconChat", AppLinks.Community);
        Link(T.Shell_ReportAProblem, "IconWarning", AppLinks.ReportProblem);
        Link(T.Shell_SupportTheProject, "IconHeart", AppLinks.Support);
        if (CanQuit)
            links.Add(new SidebarAction(T.Shell_Quit, "IconSignOut", T.Shell_Quit, QuitCommand));
        return links;

        // A link with no address yet (the app's repo does not exist) has no row.
        void Link(string title, string iconKey, string? url)
        {
            if (url is not null)
                links.Add(new(title, iconKey, string.Format(T.Shell_OpensInYourBrowser, title), OpenLinkCommand, url));
        }
    }

    /// <summary>
    /// The UI language changed: the nav items keep their instances (selection and badges ride on
    /// them) and take the new titles; the command rows are replaced in place.
    /// </summary>
    private void OnLanguageChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(Localizer.Current))
            return;
        foreach (var item in NavItems)
            item.Title = item.Key switch
            {
                "Home" => T.Shell_Home,
                "Library" => T.Library_Title,
                "Consoles" => T.Common_Consoles,
                "Stores" => T.Common_Stores,
                "Collections" => T.Common_Collections,
                "Downloads" => T.Common_Downloads,
                "Saves" => T.Common_Saves,
                "Achievements" => T.Common_Achievements,
                "Settings" => T.Settings_Settings,
                "Streaming" => T.Streaming_Title,
                _ => item.Title,
            };
        _manageMenu[_manageMenu.Count - 1] = BuildPlayRomAction();
        var links = BuildLinkMenu();
        for (var i = 0; i < links.Count && i < _linkMenu.Count; i++)
            _linkMenu[i] = links[i];
    }

    /// <summary>
    /// Manual rail toggle, independent of the width-driven layout classes: the
    /// sidebar can be collapsed on a wide window and stays collapsed.
    /// </summary>
    [ObservableProperty]
    private bool _isSidebarCollapsed;

    public string VersionText =>
        AppConfig.IsDataTest ? "FiliPlaySphere 0.1.0 · Data Test" : "FiliPlaySphere 0.1.0";

    /// <summary>Only desktop lifetimes can quit; browser/mobile heads cannot.</summary>
    public bool CanQuit =>
        Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime;

    public INavigationService Navigation => _services.Navigation;
    public IDownloadService Downloads => _services.Downloads;
    public IDialogService Dialogs => _services.Dialogs;
    public INotificationService Notifications => _services.Notifications;
    public ISettingsService Settings => _services.Settings;

    public bool HasPendingDownloads => Downloads.PendingCount > 0;

    [ObservableProperty]
    private bool _isNotificationsOpen;

    [ObservableProperty]
    private bool _isMoreMenuOpen;

    [RelayCommand]
    private void SelectSection(NavItem? item)
    {
        if (item == null)
            return;
        IsMoreMenuOpen = false;
        IsNotificationsOpen = false;
        _services.Navigation.GoToSection(item.Page);
    }

    [RelayCommand]
    private void GoBack()
    {
        if (_services.Dialogs.HasOpenDialog)
        {
            _services.Dialogs.DismissTop();
            return;
        }
        _services.Navigation.GoBack();
    }

    [RelayCommand]
    private void OpenSearch()
    {
        IsMoreMenuOpen = false;
        IsNotificationsOpen = false;
        _services.Navigation.GoToSection(_search);
    }

    [RelayCommand]
    private void OpenDownloads()
    {
        var item = NavItems.First(i => i.Page is DownloadsViewModel);
        SelectSection(item);
    }

    /// <summary>Called by the shell view once a TopLevel exists (file pickers and the gamepad need it).</summary>
    public void AttachTopLevel(Avalonia.Controls.TopLevel? topLevel)
    {
        _services.FilePicker.TopLevel = topLevel;
        _services.GamepadNavigator.Attach(topLevel);
    }

    /// <summary>Section jump used by AppCommands.OpenSection (Home links, empty states).</summary>
    public void OpenSectionByTitle(string title)
    {
        var item = NavItems.FirstOrDefault(i => i.Key == title);
        if (item != null)
            SelectSection(item);
    }

    /// <summary>
    /// Store submenu expansion, the way Heroic expands its storefront list under
    /// the Stores entry. In-memory only: it is a view preference, not app state.
    /// </summary>
    [ObservableProperty]
    private bool _isStoreListExpanded = true;


    /// <summary>
    /// Opens one of the sidebar community/support links in the system browser.
    /// Fail-soft: with no launcher (or a refusal) the address is shown instead so
    /// nothing is silently swallowed.
    /// </summary>
    [RelayCommand]
    private async Task OpenLink(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return;
        try
        {
            if (_services.FilePicker.TopLevel?.Launcher is { } launcher &&
                await launcher.LaunchUriAsync(new Uri(url)))
                return;
        }
        catch
        {
            // No browser, sandboxed platform, malformed URI: show the address.
        }
        await _services.Dialogs.ShowMessageAsync(T.Shell_OpenInYourBrowser, url, "IconGlobe");
    }

    [RelayCommand]
    private void ToggleSidebar() => IsSidebarCollapsed = !IsSidebarCollapsed;

    [RelayCommand]
    private Task ShowAbout() =>
        _services.Dialogs.ShowMessageAsync(
            string.Format(T.Shell_AboutTitle, "Fili.PlaySphere"),
            string.Format(T.Shell_AboutMessage, "FiliPlaySphere 0.1.0", AppConfig.ConfigDirectory),
            "IconInfo");

    [RelayCommand]
    private void Quit()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.Shutdown();
    }

    [RelayCommand]
    private void ToggleNotifications() => IsNotificationsOpen = !IsNotificationsOpen;

    [RelayCommand]
    private void ToggleMoreMenu() => IsMoreMenuOpen = !IsMoreMenuOpen;

    [RelayCommand]
    private Task OpenProfile() =>
        _services.Dialogs.ShowMessageAsync(
            T.Shell_PlayerOne,
            T.Shell_ProfilePlaceholder,
            "IconUser");

    [RelayCommand]
    private void ClearNotifications()
    {
        _services.Notifications.Clear();
        IsNotificationsOpen = false;
    }

    private void OnNavigationChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(INavigationService.Current))
            return;
        foreach (var item in NavItems)
            item.IsSelected = ReferenceEquals(item.Page, Navigation.Current);
        OnPropertyChanged(nameof(Navigation));
    }

    private void OnDownloadsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(IDownloadService.PendingCount) or nameof(IDownloadService.OverallProgress))
            UpdateDownloadBadge();
    }

    private void UpdateDownloadBadge()
    {
        var item = NavItems.FirstOrDefault(i => i.Page is DownloadsViewModel);
        if (item != null)
            item.BadgeText = Downloads.PendingCount > 0 ? Downloads.PendingCount.ToString() : "";
        OnPropertyChanged(nameof(HasPendingDownloads));
    }
}
