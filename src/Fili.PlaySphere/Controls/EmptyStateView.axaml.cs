using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;

namespace Fili.PlaySphere.Controls;

/// <summary>Reusable empty / no-results / error state block.</summary>
public partial class EmptyStateView : UserControl
{
    public static readonly StyledProperty<string> IconKeyProperty =
        AvaloniaProperty.Register<EmptyStateView, string>(nameof(IconKey), "IconInfo");

    public static readonly StyledProperty<string> TitleProperty =
        AvaloniaProperty.Register<EmptyStateView, string>(nameof(Title), "");

    public static readonly StyledProperty<string> MessageProperty =
        AvaloniaProperty.Register<EmptyStateView, string>(nameof(Message), "");

    public static readonly StyledProperty<string> ActionTextProperty =
        AvaloniaProperty.Register<EmptyStateView, string>(nameof(ActionText), "");

    /// <summary>The icon leading the action's label, a key in Styles/Icons.axaml.</summary>
    public static readonly StyledProperty<string> ActionIconKeyProperty =
        AvaloniaProperty.Register<EmptyStateView, string>(nameof(ActionIconKey), "");

    public static readonly StyledProperty<ICommand?> ActionCommandProperty =
        AvaloniaProperty.Register<EmptyStateView, ICommand?>(nameof(ActionCommand));

    public static readonly StyledProperty<object?> ActionCommandParameterProperty =
        AvaloniaProperty.Register<EmptyStateView, object?>(nameof(ActionCommandParameter));

    public EmptyStateView()
    {
        InitializeComponent();
    }

    public string IconKey
    {
        get => GetValue(IconKeyProperty);
        set => SetValue(IconKeyProperty, value);
    }

    public string Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Message
    {
        get => GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public string ActionText
    {
        get => GetValue(ActionTextProperty);
        set => SetValue(ActionTextProperty, value);
    }

    public string ActionIconKey
    {
        get => GetValue(ActionIconKeyProperty);
        set => SetValue(ActionIconKeyProperty, value);
    }

    public ICommand? ActionCommand
    {
        get => GetValue(ActionCommandProperty);
        set => SetValue(ActionCommandProperty, value);
    }

    public object? ActionCommandParameter
    {
        get => GetValue(ActionCommandParameterProperty);
        set => SetValue(ActionCommandParameterProperty, value);
    }
}
