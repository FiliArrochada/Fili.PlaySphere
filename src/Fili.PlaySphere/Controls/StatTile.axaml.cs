using Avalonia;
using Avalonia.Controls;

namespace Fili.PlaySphere.Controls;

public partial class StatTile : UserControl
{
    public static readonly StyledProperty<string> IconKeyProperty =
        AvaloniaProperty.Register<StatTile, string>(nameof(IconKey), "IconInfo");

    public static readonly StyledProperty<string> LabelProperty =
        AvaloniaProperty.Register<StatTile, string>(nameof(Label), "");

    public static readonly StyledProperty<string> ValueProperty =
        AvaloniaProperty.Register<StatTile, string>(nameof(Value), "");

    public StatTile()
    {
        InitializeComponent();
    }

    public string IconKey
    {
        get => GetValue(IconKeyProperty);
        set => SetValue(IconKeyProperty, value);
    }

    public string Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public string Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }
}
