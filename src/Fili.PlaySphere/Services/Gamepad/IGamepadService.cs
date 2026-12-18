using System;

namespace Fili.PlaySphere.Services.Gamepad;

/// <summary>
/// The buttons the app reads, named by position (SDL's convention) rather than by label, since
/// A/B and X/Y swap places between controller makers. The left stick arrives as the D-pad.
/// </summary>
public enum GamepadButton
{
    DPadUp,
    DPadDown,
    DPadLeft,
    DPadRight,
    /// <summary>Bottom face button: A on an Xbox pad, Cross on a PlayStation pad.</summary>
    South,
    /// <summary>Right face button: B on an Xbox pad, Circle on a PlayStation pad.</summary>
    East,
    /// <summary>Left face button: X on an Xbox pad, Square on a PlayStation pad.</summary>
    West,
    /// <summary>Top face button: Y on an Xbox pad, Triangle on a PlayStation pad.</summary>
    North,
    LeftShoulder,
    RightShoulder,
    Back,
    Start,
    Guide,
}

/// <summary>
/// Gamepad input, supplied by a head that can read controllers (the Desktop head, through SDL3).
/// Every connected pad is merged into one: a button reads pressed while any pad holds it.
/// Events are raised on the UI thread.
/// </summary>
public interface IGamepadService : IDisposable
{
    /// <summary>A button went down (<c>true</c>) or up (<c>false</c>).</summary>
    event Action<GamepadButton, bool>? ButtonChanged;

    /// <summary>A pad was connected or disconnected.</summary>
    event Action? ConnectionChanged;

    /// <summary>The name of a connected pad, or <c>null</c> when none is connected.</summary>
    string? ConnectedName { get; }
}

/// <summary>The service where no head supplies one (browser, mobile, tests): never any input.</summary>
public sealed class NullGamepadService : IGamepadService
{
    public event Action<GamepadButton, bool>? ButtonChanged { add { } remove { } }
    public event Action? ConnectionChanged { add { } remove { } }
    public string? ConnectedName => null;
    public void Dispose() { }
}

/// <summary>
/// How a head hands its gamepad service to the shared app: it sets <see cref="Factory"/> before
/// the app starts. Left unset, the app runs with <see cref="NullGamepadService"/>.
/// </summary>
public static class GamepadInput
{
    public static Func<IGamepadService>? Factory { get; set; }
}
