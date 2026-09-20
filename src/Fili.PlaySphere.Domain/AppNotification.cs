using System;

namespace Fili.PlaySphere.Models;

public class AppNotification
{
    public required string Title { get; init; }
    public required string Message { get; init; }
    public required string IconKey { get; init; }
    public DateTime Timestamp { get; init; } = DateTime.Now;

    public string TimeText => (DateTime.Now - Timestamp).TotalMinutes switch
    {
        < 1 => "Just now",
        < 60 => $"{(int)(DateTime.Now - Timestamp).TotalMinutes}m ago",
        < 60 * 24 => $"{(int)(DateTime.Now - Timestamp).TotalHours}h ago",
        _ => Timestamp.ToString("d MMM")
    };
}
