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

        NavItems = new List<NavItem>
        {
            new("Home", "IconHome", home),
            new("Library", "IconLibrary", library),
            new("Consoles", "IconGamepad", consoles),
            new("Stores", "IconStore", stores),
            new("Collections", "IconStack", collections),
            new("Downloads", "IconDownload", downloads),
            new("Saves", "IconSave", saves),
            new("Achievements", "IconTrophy", achievements),
            new("Settings", "IconSettings", settings),
        };

        // Sidebar groups, Heroic-style: library destinations, the store list,
        // then app management. These reuse the NavItem instances from NavItems,
        // so selection highlighting and badges stay in sync across sidebar,
        // rail and bottom nav.
        LibraryNavItems = Pick("Home", "Library", "Consoles", "Collections", "Saves", "Achievements");
        StoresNavItem = NavItems.First(i => i.Title == "Stores");
        ManageNavItems = Pick("Downloads", "Settings");

        // The drawer's nav menus. Stores is a group: "All stores" (the section) and one link per
        // storefront under it. MANAGE ends with Play a ROM, and the last group runs commands
        // rather than opening sections.
        StoreMenu = new ObservableCollection<object>();
        RebuildStoreMenu();
        services.Stores.Stores.CollectionChanged += (_, _) => RebuildStoreMenu();
        ManageMenu = [.. ManageNavItems, new SidebarAction("Play a ROM…", "IconPlay",
            "Open a ROM file and play it", new RelayCommand(() => AppCommands.OpenRom.Execute(null)))];
        LinkMenu = BuildLinkMenu();

        // Compact bottom bar: first four destinations plus a "More" flyout.
        CompactNavItems = NavItems.Take(4).ToList();
        OverflowNavItems = NavItems.Skip(4).ToList();

        IReadOnlyList<NavItem> Pick(params string[] titles) =>
            titles.Select(t => NavItems.First(i => i.Title == t)).ToList();

        if (services.Navigation is INotifyPropertyChanged navigationChanges)
            navigationChanges.PropertyChanged += OnNavigationChanged;
        if (services.Downloads is INotifyPropertyChanged downloadChanges)
            downloadChanges.PropertyChanged += OnDownloadsChanged;

        services.Navigation.GoToSection(
            Environment.GetEnvironmentVariable("PFS_START_SECTION") is { Length: > 0 } startSection
                ? NavItems.FirstOrDefault(i => i.Title == startSection)?.Page ?? home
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
    public IReadOnlyList<object> ManageMenu { get; }

    /// <summary>The drawer's last group: community and support links, then Quit on desktop.</summary>
    public IReadOnlyList<SidebarAction> LinkMenu { get; }

    private void RebuildStoreMenu()
    {
        StoreMenu.Clear();
        StoreMenu.Add(StoresNavItem);
        foreach (var store in StoreLinks)
            StoreMenu.Add(store);
    }

    private List<SidebarAction> BuildLinkMenu()
    {
        var links = new List<SidebarAction>
        {
            new("Documentation", "IconBook", "Documentation (opens in your browser)",
                OpenLinkCommand, AppLinks.Documentation),
            new("Community", "IconChat", "Community (opens in your browser)",
                OpenLinkCommand, AppLinks.Community),
            new("Report a problem", "IconWarning", "Report a problem (opens in your browser)",
                OpenLinkCommand, AppLinks.ReportProblem),
            new("Support the project", "IconHeart", "Support the project (opens in your browser)",
                OpenLinkCommand, AppLinks.Support),
        };
        if (CanQuit)
            links.Add(new SidebarAction("Quit", "IconSignOut", "Quit", QuitCommand));
        return links;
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
        var item = NavItems.FirstOrDefault(i => i.Title == title);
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
        await _services.Dialogs.ShowMessageAsync("Open in your browser", url, "IconGlobe");
    }

    [RelayCommand]
    private void ToggleSidebar() => IsSidebarCollapsed = !IsSidebarCollapsed;

    [RelayCommand]
    private Task ShowAbout() =>
        _services.Dialogs.ShowMessageAsync(
            "About Fili.PlaySphere",
            "FiliPlaySphere 0.1.0 — interactive interface prototype. Emulation, " +
            "downloads, accounts and cloud services are mocked.\n\n" +
            $"App data: {AppConfig.ConfigDirectory}",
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
            "Player One",
            "Profiles and accounts are placeholders in this prototype. Your library, saves and achievements are stored locally.",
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
