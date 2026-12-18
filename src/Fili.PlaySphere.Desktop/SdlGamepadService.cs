using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Avalonia.Threading;
using Fili.PlaySphere.Services.Gamepad;
using SDL;
using static SDL.SDL3;

namespace Fili.PlaySphere.Desktop;

/// <summary>
/// Reads every connected gamepad through SDL3 on a thread of its own and reports merged button
/// changes on the UI thread. This is also what picks up the virtual pad a game-streaming client
/// (Moonlight, through Sunshine) creates on the host, which the OS does not turn into keys.
///
/// <para>
/// Only SDL's gamepad subsystem is started: no SDL window, no video. SDL drops pad events while
/// none of its own windows has focus unless told otherwise, and it never has one here, so
/// background events are allowed and <see cref="GamepadNavigator"/> ignores input while the
/// app's window is inactive instead. Any failure (native library missing, init refused) leaves
/// the service silent rather than stopping the app.
/// </para>
/// </summary>
internal sealed unsafe class SdlGamepadService : IGamepadService
{
    // Stick → D-pad: a direction presses past PressAt and lets go below ReleaseAt, so a stick
    // resting near the threshold does not chatter.
    private const short PressAt = 16000;
    private const short ReleaseAt = 11000;
    private const uint StickSource = 0x8000_0000;

    private readonly Thread _thread;
    private volatile bool _stopping;

    // SDL thread only.
    private readonly Dictionary<SDL_JoystickID, nint> _pads = new();
    private readonly HashSet<(uint Source, GamepadButton Button)> _held = new();
    private readonly Dictionary<GamepadButton, int> _count = new();

    private string? _connectedName;

    public SdlGamepadService()
    {
        _thread = new Thread(Run) { IsBackground = true, Name = "SDL gamepad" };
        _thread.Start();
    }

    public event Action<GamepadButton, bool>? ButtonChanged;
    public event Action? ConnectionChanged;

    public string? ConnectedName => _connectedName;

    public void Dispose() => _stopping = true;

    private void Run()
    {
        try
        {
            SDL_SetHint(SDL_HINT_JOYSTICK_ALLOW_BACKGROUND_EVENTS, "1");
            if (!SDL_Init(SDL_InitFlags.SDL_INIT_GAMEPAD))
            {
                Trace.WriteLine($"Gamepad input off: SDL_Init failed: {SDL_GetError()}");
                return;
            }
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            Trace.WriteLine($"Gamepad input off: SDL3 could not be loaded: {ex.Message}");
            return;
        }

        try
        {
            SDL_Event e;
            while (!_stopping)
            {
                if (SDL_WaitEventTimeout(&e, 100))
                    Handle(e);
            }
        }
        finally
        {
            foreach (var pad in _pads.Values)
                SDL_CloseGamepad((SDL_Gamepad*)pad);
            _pads.Clear();
            SDL_Quit();
        }
    }

    private void Handle(SDL_Event e)
    {
        switch (e.Type)
        {
            case SDL_EventType.SDL_EVENT_GAMEPAD_ADDED:
                Open(e.gdevice.which);
                break;
            case SDL_EventType.SDL_EVENT_GAMEPAD_REMOVED:
                Close(e.gdevice.which);
                break;
            case SDL_EventType.SDL_EVENT_GAMEPAD_BUTTON_DOWN:
            case SDL_EventType.SDL_EVENT_GAMEPAD_BUTTON_UP:
                if (MapButton(e.gbutton.Button) is { } button)
                    Set((uint)e.gbutton.which, button, e.gbutton.down);
                break;
            case SDL_EventType.SDL_EVENT_GAMEPAD_AXIS_MOTION:
                Axis(e.gaxis.which, e.gaxis.Axis, e.gaxis.value);
                break;
        }
    }

    private void Open(SDL_JoystickID id)
    {
        if (_pads.ContainsKey(id))
            return;
        var pad = SDL_OpenGamepad(id);
        if (pad == null)
            return;
        _pads[id] = (nint)pad;
        var name = SDL_GetGamepadName(pad) ?? "Gamepad";
        Trace.WriteLine($"Gamepad connected: {name}");
        _connectedName = name;
        Dispatcher.UIThread.Post(() => ConnectionChanged?.Invoke());
    }

    private void Close(SDL_JoystickID id)
    {
        if (!_pads.Remove(id, out var pad))
            return;
        // Let go of whatever this pad was holding, buttons and stick alike.
        foreach (var held in new List<(uint Source, GamepadButton Button)>(_held))
            if (held.Source == (uint)id || held.Source == ((uint)id | StickSource))
                Set(held.Source, held.Button, false);
        SDL_CloseGamepad((SDL_Gamepad*)pad);

        _connectedName = null;
        foreach (var other in _pads.Values)
        {
            _connectedName = SDL_GetGamepadName((SDL_Gamepad*)other) ?? "Gamepad";
            break;
        }
        Dispatcher.UIThread.Post(() => ConnectionChanged?.Invoke());
    }

    private void Axis(SDL_JoystickID id, SDL_GamepadAxis axis, short value)
    {
        var source = (uint)id | StickSource;
        (GamepadButton Negative, GamepadButton Positive)? pair = axis switch
        {
            SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTX => (GamepadButton.DPadLeft, GamepadButton.DPadRight),
            SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTY => (GamepadButton.DPadUp, GamepadButton.DPadDown),
            _ => null,
        };
        if (pair is not { } directions)
            return;

        StickDirection(source, directions.Negative, -value);
        StickDirection(source, directions.Positive, value);
    }

    private void StickDirection(uint source, GamepadButton direction, int amount)
    {
        var held = _held.Contains((source, direction));
        if (!held && amount >= PressAt)
            Set(source, direction, true);
        else if (held && amount < ReleaseAt)
            Set(source, direction, false);
    }

    /// <summary>Records one source's state for a button and reports the merged change, if any.</summary>
    private void Set(uint source, GamepadButton button, bool pressed)
    {
        if (pressed ? !_held.Add((source, button)) : !_held.Remove((source, button)))
            return;

        var before = _count.GetValueOrDefault(button);
        var after = before + (pressed ? 1 : -1);
        _count[button] = after;
        if ((before == 0) != (after == 0))
            Dispatcher.UIThread.Post(() => ButtonChanged?.Invoke(button, pressed));
    }

    private static GamepadButton? MapButton(SDL_GamepadButton button) => button switch
    {
        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_UP => GamepadButton.DPadUp,
        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_DOWN => GamepadButton.DPadDown,
        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_LEFT => GamepadButton.DPadLeft,
        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_RIGHT => GamepadButton.DPadRight,
        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_SOUTH => GamepadButton.South,
        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_EAST => GamepadButton.East,
        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_WEST => GamepadButton.West,
        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_NORTH => GamepadButton.North,
        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_LEFT_SHOULDER => GamepadButton.LeftShoulder,
        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_RIGHT_SHOULDER => GamepadButton.RightShoulder,
        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_BACK => GamepadButton.Back,
        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_START => GamepadButton.Start,
        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_GUIDE => GamepadButton.Guide,
        _ => null,
    };
}
