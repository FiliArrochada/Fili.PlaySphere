using System;
using Fili.PlaySphere.Emulation;

namespace Fili.PlaySphere.Emulation.GameBoy;

/// <summary>
/// A parsed Game Boy cartridge: header metadata plus the mapper (MBC) that
/// banks ROM/RAM into the CPU address space.
/// </summary>
public sealed class Cartridge
{
    public byte[] Rom { get; }
    public byte[] Ram { get; }
    public string Title { get; }
    public bool SupportsColor { get; }
    public bool RequiresColor { get; }
    public bool HasBattery { get; }
    public byte MapperType { get; }

    /// <summary>True for MBC3 cartridges with the real-time clock (mapper 0x0F or 0x10).</summary>
    public bool HasRtc => _rtc != null;

    private readonly IMbc _mbc;
    private readonly Rtc? _rtc;

    /// <param name="image">The ROM file.</param>
    /// <param name="clock">Wall time for the cartridge clock; the system clock when omitted.</param>
    public Cartridge(ReadOnlySpan<byte> image, Func<DateTimeOffset>? clock = null)
    {
        if (image.Length < 0x150)
            throw new RomLoadException("File is too small to be a Game Boy ROM.");

        Rom = image.ToArray();

        // Header fields.
        var cgbFlag = Rom[0x143];
        SupportsColor = (cgbFlag & 0x80) != 0;
        RequiresColor = cgbFlag == 0xC0;
        MapperType = Rom[0x147];

        var titleEnd = SupportsColor ? 0x143 : 0x144;
        var titleChars = new char[titleEnd - 0x134];
        var length = 0;
        for (var i = 0x134; i < titleEnd; i++)
        {
            if (Rom[i] == 0)
                break;
            titleChars[length++] = (char)Rom[i];
        }
        Title = new string(titleChars, 0, length).Trim();

        Ram = new byte[RamSizeFromHeader(Rom[0x149], MapperType)];

        if (MapperType is 0x0F or 0x10)
            _rtc = new Rtc(clock ?? (() => DateTimeOffset.UtcNow));
        (_mbc, HasBattery) = CreateMapper(MapperType);
    }

    private (IMbc mbc, bool battery) CreateMapper(byte type) => type switch
    {
        0x00 => (new Mbc0(this), false),
        0x08 or 0x09 => (new Mbc0(this), type == 0x09),
        0x01 or 0x02 => (new Mbc1(this), false),
        0x03 => (new Mbc1(this), true),
        0x05 => (new Mbc2(this), false),
        0x06 => (new Mbc2(this), true),
        0x0F or 0x10 => (new Mbc3(this, _rtc), true),
        0x13 => (new Mbc3(this), true),
        0x11 or 0x12 => (new Mbc3(this), false),
        0x19 or 0x1A or 0x1C or 0x1D => (new Mbc5(this), false),
        0x1B or 0x1E => (new Mbc5(this), true),
        _ => throw new RomLoadException(
            $"Unsupported cartridge mapper 0x{type:X2}. Supported: ROM only, MBC1, MBC2, MBC3, MBC5.")
    };

    private static int RamSizeFromHeader(byte code, byte mapper)
    {
        // MBC2 has 512x4-bit internal RAM regardless of the header.
        if (mapper is 0x05 or 0x06)
            return 512;

        return code switch
        {
            0x01 => 2 * 1024,
            0x02 => 8 * 1024,
            0x03 => 32 * 1024,
            0x04 => 128 * 1024,
            0x05 => 64 * 1024,
            _ => 0
        };
    }

    public byte ReadRom(ushort address) => _mbc.ReadRom(address);
    public void WriteRom(ushort address, byte value) => _mbc.WriteRom(address, value);
    public byte ReadRam(ushort address) => _mbc.ReadRam(address);
    public void WriteRam(ushort address, byte value) => _mbc.WriteRam(address, value);

    // For a save state: the mapper's banks, the RAM and the clock (whose trailer carries the wall
    // time, so a loaded state's clock catches up like a battery save's does).
    internal void SaveState(System.IO.BinaryWriter w)
    {
        _mbc.Save(w);
        w.Write(Ram);
        w.Write(_rtc != null);
        if (_rtc != null) w.Write(_rtc.Save());
    }

    internal void LoadState(System.IO.BinaryReader r)
    {
        _mbc.Load(r);
        r.ReadBytes(Ram.Length).CopyTo(Ram, 0);
        if (r.ReadBoolean())
        {
            var clock = r.ReadBytes(Rtc.SaveLength);
            _rtc?.Load(clock);
        }
    }

    /// <summary>
    /// What a battery keeps: the cartridge RAM, followed by the clock's 48-byte trailer on a
    /// cartridge with a real-time clock. Null when there is nothing to keep.
    /// </summary>
    public byte[]? GetBatteryRam()
    {
        if (!HasBattery || (Ram.Length == 0 && _rtc == null))
            return null;
        if (_rtc == null)
            return (byte[])Ram.Clone();

        var data = new byte[Ram.Length + Rtc.SaveLength];
        Ram.CopyTo(data, 0);
        _rtc.Save().CopyTo(data, Ram.Length);
        return data;
    }

    /// <summary>Restores what <see cref="GetBatteryRam"/> returned; a save with no clock trailer
    /// restores the RAM and leaves the clock running from now.</summary>
    public void SetBatteryRam(ReadOnlySpan<byte> data)
    {
        if (Ram.Length > 0)
            data[..Math.Min(data.Length, Ram.Length)].CopyTo(Ram);
        if (_rtc != null && data.Length >= Ram.Length + Rtc.SaveLength)
            _rtc.Load(data.Slice(Ram.Length, Rtc.SaveLength));
    }
}
