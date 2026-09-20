using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Fili.PlaySphere.Models;

public partial class Achievement : ObservableObject
{
    public required string Id { get; init; }
    public required string GameId { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }

    /// <summary>Share of players who unlocked it, e.g. 3.2 (%).</summary>
    public required double RarityPercent { get; init; }

    public bool IsHidden { get; init; }

    /// <summary>Target for progressive achievements; 0 = simple unlock.</summary>
    public int ProgressTarget { get; init; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UnlockedDateText))]
    [NotifyPropertyChangedFor(nameof(DisplayTitle))]
    [NotifyPropertyChangedFor(nameof(DisplayDescription))]
    [NotifyPropertyChangedFor(nameof(IsMasked))]
    private bool _isUnlocked;

    /// <summary>Hidden achievements stay masked until unlocked.</summary>
    public bool IsMasked => IsHidden && !IsUnlocked;
    public string DisplayTitle => IsMasked ? "Hidden achievement" : Title;
    public string DisplayDescription => IsMasked ? "Keep playing to reveal this secret." : Description;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UnlockedDateText))]
    private DateTime? _unlockedDate;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProgressText))]
    private int _progressCurrent;

    public bool HasProgress => ProgressTarget > 0;
    public string ProgressText => HasProgress ? $"{ProgressCurrent}/{ProgressTarget}" : "";
    public double ProgressPercent => HasProgress ? 100.0 * ProgressCurrent / ProgressTarget : 0;

    public AchievementRarity Rarity => RarityPercent switch
    {
        < 5 => AchievementRarity.UltraRare,
        < 15 => AchievementRarity.Rare,
        < 40 => AchievementRarity.Uncommon,
        _ => AchievementRarity.Common
    };

    public string RarityText => Rarity switch
    {
        AchievementRarity.UltraRare => $"Ultra rare · {RarityPercent:0.#}%",
        AchievementRarity.Rare => $"Rare · {RarityPercent:0.#}%",
        AchievementRarity.Uncommon => $"Uncommon · {RarityPercent:0.#}%",
        _ => $"Common · {RarityPercent:0.#}%"
    };

    public string UnlockedDateText => IsUnlocked && UnlockedDate is { } d
        ? $"Unlocked {d:d MMM yyyy}"
        : "Locked";
}
