using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FiliPlaySphere.Services;

namespace FiliPlaySphere.ViewModels;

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

        // Compact bottom bar: first four destinations plus a "More" flyout.
        CompactNavItems = NavItems.Take(4).ToList();
        OverflowNavItems = NavItems.Skip(4).ToList();

        if (services.Navigation is INotifyPropertyChanged navigationChanges)
            navigationChanges.PropertyChanged += OnNavigationChanged;
        if (services.Downloads is INotifyPropertyChanged downloadChanges)
            downloadChanges.PropertyChanged += OnDownloadsChanged;

        services.Navigation.GoToSection(
            Environment.GetEnvironmentVariable("PFS_START_SECTION") is { Length: > 0 } startSection
                ? NavItems.FirstOrDefault(i => i.Title == startSection)?.Page ?? home
                : home);
        UpdateDownloadBadge();
    }

    public IReadOnlyList<NavItem> NavItems { get; }
    public IReadOnlyList<NavItem> CompactNavItems { get; }
    public IReadOnlyList<NavItem> OverflowNavItems { get; }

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

    /// <summary>Called by the shell view once a TopLevel exists (file pickers need it).</summary>
    public void AttachTopLevel(Avalonia.Controls.TopLevel? topLevel) =>
        _services.FilePicker.TopLevel = topLevel;

    /// <summary>Section jump used by AppCommands.OpenSection (Home links, empty states).</summary>
    public void OpenSectionByTitle(string title)
    {
        var item = NavItems.FirstOrDefault(i => i.Title == title);
        if (item != null)
            SelectSection(item);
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
