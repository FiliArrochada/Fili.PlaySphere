namespace Fili.PlaySphere.Emulation.GameBoy;

/// <summary>DIV/TIMA/TMA/TAC timer unit. Runs at the CPU clock.</summary>
public sealed class GbTimer
{
    private int _divCounter;
    private int _timaCounter;

    public byte Div { get; private set; }
    public byte Tima { get; set; }
    public byte Tma { get; set; }
    public byte Tac { get; set; }

    /// <summary>Raised when TIMA overflows (requests the timer interrupt).</summary>
    public event System.Action? Overflow;

    public void Reset()
    {
        Div = 0xAB;
        Tima = 0;
        Tma = 0;
        Tac = 0xF8;
        _divCounter = 0;
        _timaCounter = 0;
    }

    public void ResetDiv()
    {
        Div = 0;
        _divCounter = 0;
    }

    internal void Save(System.IO.BinaryWriter w)
    {
        w.Write(_divCounter); w.Write(_timaCounter);
        w.Write(Div); w.Write(Tima); w.Write(Tma); w.Write(Tac);
    }

    internal void Load(System.IO.BinaryReader r)
    {
        _divCounter = r.ReadInt32(); _timaCounter = r.ReadInt32();
        Div = r.ReadByte(); Tima = r.ReadByte(); Tma = r.ReadByte(); Tac = r.ReadByte();
    }

    private int TimaPeriod => (Tac & 0x03) switch
    {
        0 => 1024, // 4096 Hz
        1 => 16,   // 262144 Hz
        2 => 64,   // 65536 Hz
        _ => 256   // 16384 Hz
    };

    public void Tick(int cycles)
    {
        _divCounter += cycles;
        while (_divCounter >= 256)
        {
            _divCounter -= 256;
            Div++;
        }

        if ((Tac & 0x04) == 0)
            return;

        _timaCounter += cycles;
        var period = TimaPeriod;
        while (_timaCounter >= period)
        {
            _timaCounter -= period;
            if (Tima == 0xFF)
            {
                Tima = Tma;
                Overflow?.Invoke();
            }
            else
            {
                Tima++;
            }
        }
    }
}
