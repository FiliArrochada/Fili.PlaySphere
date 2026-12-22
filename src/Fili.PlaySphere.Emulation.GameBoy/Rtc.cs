using System;
using System.Buffers.Binary;

namespace Fili.PlaySphere.Emulation.GameBoy;

/// <summary>
/// The MBC3 real-time clock: seconds, minutes, hours and a 9-bit day counter that keep counting
/// on wall time, as the cartridge's own battery-powered crystal does, also while the game is off.
/// The game reads a latched copy: writing 0 then 1 to 0x6000-0x7FFF copies the live registers.
///
/// <para>
/// It persists as the 48-byte trailer after the battery RAM that other Game Boy emulators also
/// write: ten little-endian 32-bit values (seconds, minutes, hours, day low, day high, live then
/// latched) and the 64-bit Unix time the save was written, so a save moves between them.
/// </para>
/// </summary>
internal sealed class Rtc
{
    public const int SaveLength = 48;

    private const byte DayHighBit = 0x01;
    private const byte HaltBit = 0x40;
    private const byte CarryBit = 0x80;

    private readonly Func<DateTimeOffset> _clock;
    private readonly byte[] _live = new byte[5];    // S, M, H, DL, DH
    private readonly byte[] _latched = new byte[5];
    private DateTimeOffset _lastSync;
    private bool _latchArmed;

    public Rtc(Func<DateTimeOffset> clock)
    {
        _clock = clock;
        _lastSync = clock();
    }

    /// <summary>Reads latched register 0x08 (seconds) to 0x0C (day high).</summary>
    public byte Read(int register) => _latched[register - 0x08];

    /// <summary>Writes live register 0x08 to 0x0C; the game sets the time this way.</summary>
    public void Write(int register, byte value)
    {
        Sync();
        var index = register - 0x08;
        _live[index] = (byte)(value & Mask(index));
        if (index == 0)
            _lastSync = _clock(); // writing the seconds restarts the second in progress
    }

    /// <summary>A write to 0x6000-0x7FFF: 0 arms the latch, then 1 copies the live registers.</summary>
    public void WriteLatch(byte value)
    {
        if (value == 0)
        {
            _latchArmed = true;
            return;
        }
        if (value == 1 && _latchArmed)
        {
            Sync();
            _live.CopyTo(_latched, 0);
        }
        _latchArmed = false;
    }

    public byte[] Save()
    {
        Sync();
        var data = new byte[SaveLength];
        for (var i = 0; i < 5; i++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(i * 4), _live[i]);
            BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(20 + i * 4), _latched[i]);
        }
        BinaryPrimitives.WriteInt64LittleEndian(data.AsSpan(40), _lastSync.ToUnixTimeSeconds());
        return data;
    }

    /// <summary>Restores a saved clock and runs it forward by the time that has passed since.</summary>
    public void Load(ReadOnlySpan<byte> data)
    {
        if (data.Length < SaveLength)
            return;
        for (var i = 0; i < 5; i++)
        {
            _live[i] = (byte)(BinaryPrimitives.ReadUInt32LittleEndian(data[(i * 4)..]) & Mask(i));
            _latched[i] = (byte)(BinaryPrimitives.ReadUInt32LittleEndian(data[(20 + i * 4)..]) & Mask(i));
        }
        _lastSync = DateTimeOffset.FromUnixTimeSeconds(BinaryPrimitives.ReadInt64LittleEndian(data[40..]));
        Sync();
    }

    private static int Mask(int index) => index switch
    {
        0 or 1 => 0x3F,
        2 => 0x1F,
        3 => 0xFF,
        _ => DayHighBit | HaltBit | CarryBit,
    };

    /// <summary>Moves the live registers on by the whole seconds since the last sync.</summary>
    private void Sync()
    {
        var now = _clock();
        if ((_live[4] & HaltBit) != 0)
        {
            _lastSync = now;
            return;
        }

        var elapsed = (long)Math.Floor((now - _lastSync).TotalSeconds);
        if (elapsed <= 0)
            return;
        _lastSync = _lastSync.AddSeconds(elapsed);

        var total = elapsed + _live[0];
        _live[0] = (byte)(total % 60);
        total = total / 60 + _live[1];
        _live[1] = (byte)(total % 60);
        total = total / 60 + _live[2];
        _live[2] = (byte)(total % 24);
        total = total / 24 + (_live[3] | ((_live[4] & DayHighBit) << 8));

        var dayHigh = (byte)(_live[4] & (HaltBit | CarryBit));
        if (total > 511)
        {
            dayHigh |= CarryBit; // stays set until the game clears it
            total %= 512;
        }
        _live[3] = (byte)(total & 0xFF);
        _live[4] = (byte)(dayHigh | (total >> 8));
    }
}
