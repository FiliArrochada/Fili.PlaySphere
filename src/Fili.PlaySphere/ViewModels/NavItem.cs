using CommunityToolkit.Mvvm.ComponentModel;

namespace Fili.PlaySphere.ViewModels;

/// <summary>A primary navigation destination shown in the sidebar / bottom bar.</summary>
public partial class NavItem : ObservableObject
{
    public NavItem(string title, string iconKey, PageViewModel page)
    {
        Title = title;
        IconKey = iconKey;
        Page = page;
    }

    public string Title { get; }
    public string IconKey { get; }
    public PageViewModel Page { get; }

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private string _badgeText = "";

    public bool HasBadge => !string.IsNullOrEmpty(BadgeText);

    partial void OnBadgeTextChanged(string value) => OnPropertyChanged(nameof(HasBadge));
}
