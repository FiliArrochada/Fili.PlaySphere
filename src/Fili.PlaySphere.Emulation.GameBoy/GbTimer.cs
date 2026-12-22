namespace Fili.PlaySphere.Emulation.GameBoy;

/// <summary>
/// DIV/TIMA/TMA/TAC timer unit, built as the hardware is: one 16-bit counter runs at the CPU
/// clock, DIV is its upper byte, and TIMA counts each falling edge of the counter bit TAC selects
/// (ANDed with the enable bit). So writing DIV or TAC can tick TIMA, as on a real console, and an
/// overflow leaves TIMA at zero for one M-cycle before TMA is loaded and the interrupt raised.
/// </summary>
public sealed class GbTimer
{
    private ushort _counter;
    private byte _tima;
    private byte _tac;
    // M-cycles until an overflowed TIMA loads TMA (1 → reload on the next M-cycle); 0 when idle.
    private int _reloadIn;
    // True during the M-cycle in which TMA was just loaded: TIMA writes are ignored then.
    private bool _reloading;

    public byte Div => (byte)(_counter >> 8);

    public byte Tima
    {
        get => _tima;
        set
        {
            if (_reloading)
                return;
            _tima = value;
            _reloadIn = 0; // a write in the zero cycle cancels the reload and its interrupt
        }
    }

    private byte _tma;

    public byte Tma
    {
        get => _tma;
        set
        {
            _tma = value;
            if (_reloading)
                _tima = value; // TMA written in the reload cycle goes straight through
        }
    }

    public byte Tac
    {
        get => (byte)(0xF8 | _tac);
        set
        {
            var before = Signal();
            _tac = (byte)(value & 0x07);
            if (before && !Signal())
                Increment();
        }
    }

    /// <summary>Raised when TIMA overflows (requests the timer interrupt).</summary>
    public event System.Action? Overflow;

    public void Reset()
    {
        _counter = 0xABCC; // DIV reads 0xAB after the DMG boot ROM
        _tima = 0;
        _tma = 0;
        _tac = 0;
        _reloadIn = 0;
        _reloading = false;
    }

    public void ResetDiv()
    {
        var before = Signal();
        _counter = 0;
        if (before)
            Increment();
    }

    internal void Save(System.IO.BinaryWriter w)
    {
        w.Write(_counter); w.Write(_tima); w.Write(_tma); w.Write(_tac);
        w.Write(_reloadIn); w.Write(_reloading);
    }

    internal void Load(System.IO.BinaryReader r)
    {
        _counter = r.ReadUInt16(); _tima = r.ReadByte(); _tma = r.ReadByte(); _tac = r.ReadByte();
        _reloadIn = r.ReadInt32(); _reloading = r.ReadBoolean();
    }

    private int SelectedBit => (_tac & 0x03) switch
    {
        0 => 9, // 4096 Hz
        1 => 3, // 262144 Hz
        2 => 5, // 65536 Hz
        _ => 7  // 16384 Hz
    };

    private bool Signal() => (_tac & 0x04) != 0 && ((_counter >> SelectedBit) & 1) != 0;

    private void Increment()
    {
        if (_tima == 0xFF)
        {
            _tima = 0;
            _reloadIn = 1;
        }
        else
        {
            _tima++;
        }
    }

    /// <summary>Advances by CPU cycles, one M-cycle (4) at a time.</summary>
    public void Tick(int cycles)
    {
        for (var done = 0; done < cycles; done += 4)
        {
            _reloading = false;
            if (_reloadIn > 0 && --_reloadIn == 0)
            {
                _tima = _tma;
                _reloading = true;
                Overflow?.Invoke();
            }

            var before = Signal();
            _counter += 4;
            if (before && !Signal())
                Increment();
        }
    }
}
