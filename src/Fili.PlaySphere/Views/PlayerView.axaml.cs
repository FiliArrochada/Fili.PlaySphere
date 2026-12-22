using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Fili.PlaySphere.Emulation;
using Fili.PlaySphere.ViewModels;

namespace Fili.PlaySphere.Views;

/// <summary>
/// View-only code-behind: keyboard/touch input mapping and framebuffer
/// invalidation. Emulation logic lives in PlayerViewModel.
/// </summary>
public partial class PlayerView : UserControl
{
    private static readonly Dictionary<Key, EmulatorButton> KeyMap = new()
    {
        [Key.Up] = EmulatorButton.Up,
        [Key.Down] = EmulatorButton.Down,
        [Key.Left] = EmulatorButton.Left,
        [Key.Right] = EmulatorButton.Right,
        [Key.X] = EmulatorButton.A,
        [Key.Z] = EmulatorButton.B,
        [Key.Enter] = EmulatorButton.Start,
        [Key.Space] = EmulatorButton.Select,
    };

    private PlayerViewModel? _attachedViewModel;

    public PlayerView()
    {
        InitializeComponent();

        HookPadButton(BtnUp, EmulatorButton.Up);
        HookPadButton(BtnDown, EmulatorButton.Down);
        HookPadButton(BtnLeft, EmulatorButton.Left);
        HookPadButton(BtnRight, EmulatorButton.Right);
        HookPadButton(BtnA, EmulatorButton.A);
        HookPadButton(BtnB, EmulatorButton.B);
        HookPadButton(BtnStart, EmulatorButton.Start);
        HookPadButton(BtnSelect, EmulatorButton.Select);

        DataContextChanged += OnDataContextChanged;
    }

    private PlayerViewModel? ViewModel => DataContext as PlayerViewModel;

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_attachedViewModel != null)
            _attachedViewModel.FramePresented -= OnFramePresented;
        _attachedViewModel = ViewModel;
        if (_attachedViewModel != null)
            _attachedViewModel.FramePresented += OnFramePresented;
    }

    private void OnFramePresented() => ScreenImage.InvalidateVisual();

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        Focus(); // keyboard input goes straight to the console
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (ViewModel is { } vm)
        {
            if (KeyMap.TryGetValue(e.Key, out var button))
            {
                vm.SetButton(button, true);
                e.Handled = true;
                return;
            }
            if (e.Key == Key.P)
            {
                vm.TogglePauseCommand.Execute(null);
                e.Handled = true;
                return;
            }
            if (e.Key == Key.R)
            {
                vm.ResetMachineCommand.Execute(null);
                e.Handled = true;
                return;
            }
            if (e.Key == Key.F5)
            {
                vm.SaveStateCommand.Execute(null);
                e.Handled = true;
                return;
            }
            if (e.Key == Key.F8)
            {
                if (vm.LoadStateCommand.CanExecute(null))
                    vm.LoadStateCommand.Execute(null);
                e.Handled = true;
                return;
            }
        }
        base.OnKeyDown(e);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (ViewModel is { } vm && KeyMap.TryGetValue(e.Key, out var button))
        {
            vm.SetButton(button, false);
            e.Handled = true;
            return;
        }
        base.OnKeyUp(e);
    }

    private void HookPadButton(Button button, EmulatorButton emulatorButton)
    {
        button.AddHandler(PointerPressedEvent,
            (_, e) =>
            {
                ViewModel?.SetButton(emulatorButton, true);
                e.Handled = true;
            },
            RoutingStrategies.Tunnel);
        button.AddHandler(PointerReleasedEvent,
            (_, e) =>
            {
                ViewModel?.SetButton(emulatorButton, false);
                e.Handled = true;
            },
            RoutingStrategies.Tunnel);
        button.PointerCaptureLost += (_, _) => ViewModel?.SetButton(emulatorButton, false);
    }
}
