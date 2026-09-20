using System;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Fili.PlaySphere.Models;

public partial class GameCollection : ObservableObject
{
    public required string Id { get; init; }

    /// <summary>Built-in collections cannot be renamed or deleted.</summary>
    public bool IsBuiltIn { get; init; }

    [ObservableProperty]
    private string _name = "";

    [ObservableProperty]
    private string _description = "";

    [ObservableProperty]
    private DateTime _lastUpdated = DateTime.Now;

    public ObservableCollection<string> GameIds { get; } = new();

    public string LastUpdatedText => (DateTime.Now - LastUpdated).TotalDays switch
    {
        < 1 => "Updated today",
        < 2 => "Updated yesterday",
        < 30 => $"Updated {(int)(DateTime.Now - LastUpdated).TotalDays} days ago",
        _ => $"Updated {LastUpdated:MMM yyyy}"
    };
}
