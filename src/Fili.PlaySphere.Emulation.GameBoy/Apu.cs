namespace Fili.PlaySphere.Emulation.GameBoy;

/// <summary>
/// Audio unit register stub. Registers are stored and read back so games
/// that poll them behave correctly, but no sound is synthesised yet.
/// Full channel synthesis is the next milestone for this core.
/// </summary>
public sealed class Apu
{
    private readonly byte[] _registers = new byte[0x30]; // FF10-FF3F

    public void Reset()
    {
        System.Array.Clear(_registers);
        _registers[0x16] = 0xF1; // NR52 power-on
    }

    public byte Read(ushort address) => _registers[address - 0xFF10];

    public void Write(ushort address, byte value) => _registers[address - 0xFF10] = value;

    internal void Save(System.IO.BinaryWriter w) => w.Write(_registers);

    internal void Load(System.IO.BinaryReader r) => r.ReadBytes(_registers.Length).CopyTo(_registers, 0);
}
