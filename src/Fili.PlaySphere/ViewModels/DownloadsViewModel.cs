using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;

namespace Fili.PlaySphere.ViewModels;

public partial class DownloadsViewModel : PageViewModel
{
    private readonly AppServices _services;

    public DownloadsViewModel(AppServices services)
    {
        _services = services;
        services.Downloads.Downloads.CollectionChanged += OnDownloadsChanged;
        foreach (var task in services.Downloads.Downloads)
            task.PropertyChanged += OnTaskChanged;
        Rebuild();
    }

    public override string Title => "Downloads";

    public IDownloadService Downloads => _services.Downloads;

    public ObservableCollection<DownloadTask> VisibleDownloads { get; } = new();

    [ObservableProperty] private string _selectedTab = "Active";
    [ObservableProperty] private string _activeTabLabel = "Active";
    [ObservableProperty] private string _queuedTabLabel = "Queued";
    [ObservableProperty] private string _completedTabLabel = "Completed";
    [ObservableProperty] private string _failedTabLabel = "Failed";
    [ObservableProperty] private bool _hasAnyDownloads;
    [ObservableProperty] private bool _isTabEmpty;

    // Mock storage summary: installed library size against a fixed capacity.
    [ObservableProperty] private string _storageText = "";
    [ObservableProperty] private double _storagePercent;

    public bool IsActiveTab => SelectedTab == "Active";
    public bool IsQueuedTab => SelectedTab == "Queued";
    public bool IsCompletedTab => SelectedTab == "Completed";
    public bool IsFailedTab => SelectedTab == "Failed";

    [RelayCommand]
    private void SelectTab(string? tab)
    {
        if (string.IsNullOrEmpty(tab))
            return;
        SelectedTab = tab;
        OnPropertyChanged(nameof(IsActiveTab));
        OnPropertyChanged(nameof(IsQueuedTab));
        OnPropertyChanged(nameof(IsCompletedTab));
        OnPropertyChanged(nameof(IsFailedTab));
        Rebuild();
    }

    [RelayCommand] private void PauseAll() => _services.Downloads.PauseAll();
    [RelayCommand] private void ResumeAll() => _services.Downloads.ResumeAll();
    [RelayCommand] private void ClearCompleted() => _services.Downloads.ClearCompleted();

    public override void OnActivated() => Rebuild();

    private void OnDownloadsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems != null)
            foreach (DownloadTask task in e.NewItems)
                task.PropertyChanged += OnTaskChanged;
        if (e.OldItems != null)
            foreach (DownloadTask task in e.OldItems)
                task.PropertyChanged -= OnTaskChanged;
        Rebuild();
    }

    private void OnTaskChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DownloadTask.State))
            Rebuild();
    }

    private void Rebuild()
    {
        var all = _services.Downloads.Downloads;

        var wanted = SelectedTab switch
        {
            "Queued" => all.Where(d => d.IsQueued),
            "Completed" => all.Where(d => d.IsCompleted),
            "Failed" => all.Where(d => d.IsFailed),
            _ => all.Where(d => d.IsActive || d.IsPaused)
        };

        VisibleDownloads.Clear();
        foreach (var task in wanted)
            VisibleDownloads.Add(task);

        HasAnyDownloads = all.Count > 0;
        IsTabEmpty = HasAnyDownloads && VisibleDownloads.Count == 0;

        ActiveTabLabel = $"Active ({all.Count(d => d.IsActive || d.IsPaused)})";
        QueuedTabLabel = $"Queued ({all.Count(d => d.IsQueued)})";
        CompletedTabLabel = $"Completed ({all.Count(d => d.IsCompleted)})";
        FailedTabLabel = $"Failed ({all.Count(d => d.IsFailed)})";

        var usedMb = _services.Library.Games.Where(g => g.IsInstalled).Sum(g => g.SizeMb) + 52_000;
        const double totalMb = 512_000;
        StoragePercent = 100 * usedMb / totalMb;
        StorageText = $"{DownloadTask.Format(usedMb)} used of {DownloadTask.Format(totalMb)}";
    }
}
