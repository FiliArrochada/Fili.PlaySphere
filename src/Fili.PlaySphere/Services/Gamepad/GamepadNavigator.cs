using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Fili.PlaySphere.Services.Gamepad;

/// <summary>
/// Turns gamepad buttons into the keys the UI already understands, so every screen, dialog and
/// overlay works from a controller without code of its own:
///
/// <list type="table">
///   <item><term>D-pad / left stick</term><description>arrow keys (XYFocus moves focus), repeating while held</description></item>
///   <item><term>South (A)</term><description>Enter: activate</description></item>
///   <item><term>East (B), Guide</term><description>Escape: close the top overlay, else go back</description></item>
///   <item><term>North (Y)</term><description>Ctrl+K: search</description></item>
///   <item><term>Left / right shoulder</term><description>Shift+Tab / Tab</description></item>
/// </list>
///
/// <para>
/// The keys are raised on the focused element exactly as the keyboard device raises them, marked
/// <see cref="KeyDeviceType.Gamepad"/>, so they tunnel through the shell's handlers and bubble to
/// XYFocus like a key press. A page that wants the raw buttons (the emulator player) takes them
/// with <see cref="Capture"/>; Guide still goes back from there, so a game can always be left.
/// Input is ignored while the app's window is not the active one, since a pad may be driving a
/// game the app launched.
/// </para>
/// </summary>
public sealed class GamepadNavigator
{
    private static readonly TimeSpan RepeatDelay = TimeSpan.FromMilliseconds(400);
    private static readonly TimeSpan RepeatInterval = TimeSpan.FromMilliseconds(110);

    private readonly Dictionary<GamepadButton, (Key Key, KeyModifiers Modifiers)> _sent = new();
    private readonly DispatcherTimer _repeat;
    private GamepadButton? _repeating;
    private TopLevel? _topLevel;
    private Action<GamepadButton, bool>? _capture;

    public GamepadNavigator(IGamepadService gamepad)
    {
        Gamepad = gamepad;
        _repeat = new DispatcherTimer { Interval = RepeatDelay };
        _repeat.Tick += (_, _) => OnRepeat();
        gamepad.ButtonChanged += OnButtonChanged;
    }

    public IGamepadService Gamepad { get; }

    /// <summary>
    /// Whether the app holds the foreground, so the pad is meant for it. Replaceable because the
    /// headless platform never deactivates a window.
    /// </summary>
    public Func<TopLevel, bool> IsForeground { get; set; } = topLevel => topLevel is not Window { IsActive: false };

    /// <summary>Called by the shell once it is in a TopLevel.</summary>
    public void Attach(TopLevel? topLevel) => _topLevel = topLevel;

    /// <summary>
    /// Sends every button except Guide to <paramref name="receiver"/> until the returned handle
    /// is disposed. A newer capture replaces an older one.
    /// </summary>
    public IDisposable Capture(Action<GamepadButton, bool> receiver)
    {
        StopRepeat();
        _capture = receiver;
        return new Release(this, receiver);
    }

    /// <summary>Feeds one button change in, as the service would. Public for tests.</summary>
    public void OnButtonChanged(GamepadButton button, bool pressed)
    {
        if (pressed && _topLevel is { } topLevel && !IsForeground(topLevel))
            return;

        if (_capture is { } capture && button != GamepadButton.Guide)
        {
            capture(button, pressed);
            return;
        }

        if (!pressed)
        {
            if (_repeating == button)
                StopRepeat();
            if (_sent.Remove(button, out var held))
                Send(held.Key, held.Modifiers, down: false);
            return;
        }

        if (Map(button) is not { } key)
            return;

        if (key.Key is Key.Up or Key.Down or Key.Left or Key.Right && FocusSomethingIfNothingIs())
            return;

        _sent[button] = key;
        Send(key.Key, key.Modifiers, down: true);

        if (key.Key is Key.Up or Key.Down or Key.Left or Key.Right)
        {
            _repeating = button;
            _repeat.Interval = RepeatDelay;
            _repeat.Start();
        }
    }

    private static (Key Key, KeyModifiers Modifiers)? Map(GamepadButton button) => button switch
    {
        GamepadButton.DPadUp => (Key.Up, KeyModifiers.None),
        GamepadButton.DPadDown => (Key.Down, KeyModifiers.None),
        GamepadButton.DPadLeft => (Key.Left, KeyModifiers.None),
        GamepadButton.DPadRight => (Key.Right, KeyModifiers.None),
        GamepadButton.South => (Key.Enter, KeyModifiers.None),
        GamepadButton.East or GamepadButton.Guide => (Key.Escape, KeyModifiers.None),
        GamepadButton.North => (Key.K, KeyModifiers.Control),
        GamepadButton.LeftShoulder => (Key.Tab, KeyModifiers.Shift),
        GamepadButton.RightShoulder => (Key.Tab, KeyModifiers.None),
        _ => null,
    };

    private void OnRepeat()
    {
        if (_repeating is not { } button || !_sent.TryGetValue(button, out var key)
            || _topLevel is not { } topLevel || !IsForeground(topLevel))
        {
            StopRepeat();
            return;
        }
        _repeat.Interval = RepeatInterval;
        Send(key.Key, key.Modifiers, down: true);
    }

    private void StopRepeat()
    {
        _repeat.Stop();
        _repeating = null;
    }

    private void Send(Key key, KeyModifiers modifiers, bool down)
    {
        if (_topLevel is not { } topLevel)
            return;
        var target = topLevel.FocusManager?.GetFocusedElement() as Interactive ?? topLevel;
        target.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = down ? InputElement.KeyDownEvent : InputElement.KeyUpEvent,
            Key = key,
            KeyModifiers = modifiers,
            KeyDeviceType = KeyDeviceType.Gamepad,
            Source = target,
        });
    }

    /// <summary>
    /// With nothing focused, XYFocus has nowhere to move from: the first direction pressed
    /// focuses the first control instead (the way a TV app lands on its first tile).
    /// </summary>
    private bool FocusSomethingIfNothingIs()
    {
        if (_topLevel is not { } topLevel || topLevel.FocusManager?.GetFocusedElement() is not null)
            return false;

        var first = topLevel.GetVisualDescendants().OfType<Control>().FirstOrDefault(control =>
            control.Focusable
            && control.IsEffectivelyVisible
            && control.IsEffectivelyEnabled
            && KeyboardNavigation.GetIsTabStop(control)
            && !TemplatedControl.GetIsTemplateFocusTarget(control));
        return first?.Focus(NavigationMethod.Directional) == true;
    }

    private sealed class Release(GamepadNavigator owner, Action<GamepadButton, bool> receiver) : IDisposable
    {
        public void Dispose()
        {
            if (owner._capture == receiver)
                owner._capture = null;
        }
    }
}
