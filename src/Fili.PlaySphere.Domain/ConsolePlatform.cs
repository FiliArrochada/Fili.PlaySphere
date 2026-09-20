using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Fili.PlaySphere.Models;

/// <summary>A fictional emulated console platform.</summary>
public partial class ConsolePlatform : ObservableObject
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Manufacturer { get; init; }
    public required string Era { get; init; }
    public required string Category { get; init; }
    public required string Description { get; init; }
    public required string ColorA { get; init; }
    public required string ColorB { get; init; }

    /// <summary>Key of a PathIcon geometry resource used as the platform illustration.</summary>
    public required string IconKey { get; init; }

    public string EmulatorCore { get; init; } = "filisphere-core";
    public string CoreVersion { get; init; } = "1.0.0";
    public string ControllerProfile { get; init; } = "Standard Pad";
    public string RenderBackend { get; init; } = "Auto";

    [ObservableProperty]
    private bool _isFavourite;

    private IBrush? _coverBrush;
    public IBrush CoverBrush => _coverBrush ??= CoverArt.Gradient(ColorA, ColorB);

    private string? _initials;
    public string Initials => _initials ??= CoverArt.Initials(Name);
}
