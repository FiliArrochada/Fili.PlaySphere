using CommunityToolkit.Mvvm.ComponentModel;

namespace Fili.PlaySphere.ViewModels;

/// <summary>A primary navigation destination shown in the sidebar / bottom bar.</summary>
public partial class NavItem : ObservableObject
{
    /// <param name="key">The section's stable English name, used to jump to it; never shown.</param>
    /// <param name="title">The label shown, in the UI language.</param>
    public NavItem(string key, string title, string iconKey, PageViewModel page)
    {
        Key = key;
        _title = title;
        IconKey = iconKey;
        Page = page;
    }

    /// <summary>The section's stable English name (<c>"Settings"</c>), whatever the UI language.</summary>
    public string Key { get; }

    /// <summary>The label shown; the shell rewrites it when the language changes.</summary>
    [ObservableProperty]
    private string _title;

    public string IconKey { get; }
    public PageViewModel Page { get; }

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private string _badgeText = "";

    public bool HasBadge => !string.IsNullOrEmpty(BadgeText);

    partial void OnBadgeTextChanged(string value) => OnPropertyChanged(nameof(HasBadge));
}
