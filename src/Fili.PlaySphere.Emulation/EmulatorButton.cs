namespace Fili.PlaySphere.Emulation;

/// <summary>
/// Abstract controller buttons. Cores map the subset they support;
/// the set covers pads up to the 16-bit era and can grow.
/// </summary>
public enum EmulatorButton
{
    Up,
    Down,
    Left,
    Right,
    A,
    B,
    X,
    Y,
    L,
    R,
    Start,
    Select
}
