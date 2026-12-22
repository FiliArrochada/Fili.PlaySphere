using System;
using Avalonia.Controls;
using Fili.PlaySphere.ViewModels;

namespace Fili.PlaySphere.Views;

/// <summary>View-only code-behind: redraws the picture when a new one is copied in.</summary>
public partial class StreamPlayerView : UserControl
{
    private StreamPlayerViewModel? _attached;

    public StreamPlayerView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_attached != null)
            _attached.FramePresented -= OnFramePresented;
        _attached = DataContext as StreamPlayerViewModel;
        if (_attached != null)
            _attached.FramePresented += OnFramePresented;
    }

    private void OnFramePresented() => ScreenImage.InvalidateVisual();
}
