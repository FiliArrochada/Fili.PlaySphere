using Fili.PlaySphere.Emulation;

namespace Fili.PlaySphere.Emulation.GameBoy;

/// <summary>P1/JOYP register: 2 select lines × 4 button lines, active-low.</summary>
public sealed class Joypad
{
    private byte _select = 0x30;
    private bool _a, _b, _start, _select2, _up, _down, _left, _right;

    /// <summary>Raised on a fresh button press (requests the joypad interrupt).</summary>
    public event System.Action? ButtonPressed;

    public void SetButton(EmulatorButton button, bool pressed)
    {
        var wasAnyPressed = pressed;
        switch (button)
        {
            case EmulatorButton.A: _a = pressed; break;
            case EmulatorButton.B: _b = pressed; break;
            case EmulatorButton.Start: _start = pressed; break;
            case EmulatorButton.Select: _select2 = pressed; break;
            case EmulatorButton.Up: _up = pressed; break;
            case EmulatorButton.Down: _down = pressed; break;
            case EmulatorButton.Left: _left = pressed; break;
            case EmulatorButton.Right: _right = pressed; break;
            default: return;
        }
        if (wasAnyPressed)
            ButtonPressed?.Invoke();
    }

    public void Write(byte value) => _select = (byte)(value & 0x30);

    // Only the select lines: which buttons are held belongs to the person, not to the snapshot.
    internal void Save(System.IO.BinaryWriter w) => w.Write(_select);

    internal void Load(System.IO.BinaryReader r) => _select = r.ReadByte();

    public byte Read()
    {
        var result = (byte)(0xC0 | _select | 0x0F);

        if ((_select & 0x10) == 0) // d-pad selected
        {
            if (_right) result &= 0xFE;
            if (_left) result &= 0xFD;
            if (_up) result &= 0xFB;
            if (_down) result &= 0xF7;
        }
        if ((_select & 0x20) == 0) // buttons selected
        {
            if (_a) result &= 0xFE;
            if (_b) result &= 0xFD;
            if (_select2) result &= 0xFB;
            if (_start) result &= 0xF7;
        }
        return result;
    }
}
