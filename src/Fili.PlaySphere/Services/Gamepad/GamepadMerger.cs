using System;
using System.Collections.Generic;

namespace Fili.PlaySphere.Services.Gamepad;

/// <summary>
/// Merges every connected pad into one, the way <see cref="IGamepadService"/> promises: a button
/// reads pressed while any pad (or any pad's left stick) holds it. It also turns the left stick
/// into the D-pad with hysteresis. Pure state, no threading and no SDL, so a head's service feeds
/// it raw events and forwards what it reports.
/// </summary>
public sealed class GamepadMerger
{
    /// <summary>A stick direction presses at this deflection or more.</summary>
    public const short PressAt = 16000;

    /// <summary>A pressed stick direction lets go below this deflection, so a stick resting near
    /// <see cref="PressAt"/> does not chatter.</summary>
    public const short ReleaseAt = 11000;

    private readonly HashSet<(uint Pad, bool Stick, GamepadButton Button)> _held = new();
    private readonly Dictionary<GamepadButton, int> _count = new();
    private readonly Action<GamepadButton, bool> _changed;

    /// <param name="changed">Called when the merged state of a button changes.</param>
    public GamepadMerger(Action<GamepadButton, bool> changed) => _changed = changed;

    /// <summary>A button on one pad went down or up.</summary>
    public void Button(uint pad, GamepadButton button, bool pressed) => Set(pad, false, button, pressed);

    /// <summary>One pad's left stick moved on one axis; <paramref name="value"/> is SDL's signed
    /// 16-bit deflection, negative for left or up.</summary>
    public void LeftStick(uint pad, bool vertical, short value)
    {
        var (negative, positive) = vertical
            ? (GamepadButton.DPadUp, GamepadButton.DPadDown)
            : (GamepadButton.DPadLeft, GamepadButton.DPadRight);
        StickDirection(pad, negative, -value);
        StickDirection(pad, positive, value);
    }

    /// <summary>A pad was disconnected: let go of everything it held, buttons and stick alike.</summary>
    public void Remove(uint pad)
    {
        foreach (var held in new List<(uint Pad, bool Stick, GamepadButton Button)>(_held))
            if (held.Pad == pad)
                Set(held.Pad, held.Stick, held.Button, false);
    }

    private void StickDirection(uint pad, GamepadButton direction, int amount)
    {
        var held = _held.Contains((pad, true, direction));
        if (!held && amount >= PressAt)
            Set(pad, true, direction, true);
        else if (held && amount < ReleaseAt)
            Set(pad, true, direction, false);
    }

    private void Set(uint pad, bool stick, GamepadButton button, bool pressed)
    {
        if (pressed ? !_held.Add((pad, stick, button)) : !_held.Remove((pad, stick, button)))
            return;

        var before = _count.GetValueOrDefault(button);
        var after = before + (pressed ? 1 : -1);
        _count[button] = after;
        if ((before == 0) != (after == 0))
            _changed(button, pressed);
    }
}
