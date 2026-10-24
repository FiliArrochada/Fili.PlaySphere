using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Fili.PlaySphere.Controls;

public partial class CoverArtView : UserControl
{
    public static readonly StyledProperty<IBrush?> CoverBrushProperty =
        AvaloniaProperty.Register<CoverArtView, IBrush?>(nameof(CoverBrush));

    public static readonly StyledProperty<IImage?> CoverImageProperty =
        AvaloniaProperty.Register<CoverArtView, IImage?>(nameof(CoverImage));

    public static readonly StyledProperty<string> InitialsProperty =
        AvaloniaProperty.Register<CoverArtView, string>(nameof(Initials), "");

    public static readonly StyledProperty<double> InitialsFontSizeProperty =
        AvaloniaProperty.Register<CoverArtView, double>(nameof(InitialsFontSize), 26d);

    public static readonly StyledProperty<CornerRadius> CoverCornerRadiusProperty =
        AvaloniaProperty.Register<CoverArtView, CornerRadius>(nameof(CoverCornerRadius), new CornerRadius(4)); // MudBlazor's default radius, the theme's FiliCornerRadius

    public CoverArtView()
    {
        InitializeComponent();
    }

    public IBrush? CoverBrush
    {
        get => GetValue(CoverBrushProperty);
        set => SetValue(CoverBrushProperty, value);
    }

    /// <summary>Real store artwork; when set it covers the generated placeholder.</summary>
    public IImage? CoverImage
    {
        get => GetValue(CoverImageProperty);
        set => SetValue(CoverImageProperty, value);
    }

    public string Initials
    {
        get => GetValue(InitialsProperty);
        set => SetValue(InitialsProperty, value);
    }

    public double InitialsFontSize
    {
        get => GetValue(InitialsFontSizeProperty);
        set => SetValue(InitialsFontSizeProperty, value);
    }

    public CornerRadius CoverCornerRadius
    {
        get => GetValue(CoverCornerRadiusProperty);
        set => SetValue(CoverCornerRadiusProperty, value);
    }
}
