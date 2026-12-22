using System;

namespace Fili.PlaySphere.Emulation.GameBoy;

/// <summary>Memory bank controller: maps CPU addresses onto cartridge ROM/RAM.</summary>
internal interface IMbc
{
    byte ReadRom(ushort address);
    void WriteRom(ushort address, byte value);
    byte ReadRam(ushort address);
    void WriteRam(ushort address, byte value);
    void Save(System.IO.BinaryWriter w);
    void Load(System.IO.BinaryReader r);
}

/// <summary>ROM-only cartridges (optionally with a fixed RAM chip).</summary>
internal sealed class Mbc0 : IMbc
{
    private readonly Cartridge _cart;

    public Mbc0(Cartridge cart) => _cart = cart;

    public byte ReadRom(ushort address) =>
        address < _cart.Rom.Length ? _cart.Rom[address] : (byte)0xFF;

    public void WriteRom(ushort address, byte value)
    {
    }

    public byte ReadRam(ushort address)
    {
        var offset = address - 0xA000;
        return offset < _cart.Ram.Length ? _cart.Ram[offset] : (byte)0xFF;
    }

    public void WriteRam(ushort address, byte value)
    {
        var offset = address - 0xA000;
        if (offset < _cart.Ram.Length)
            _cart.Ram[offset] = value;
    }

    public void Save(System.IO.BinaryWriter w) { }

    public void Load(System.IO.BinaryReader r) { }
}

internal sealed class Mbc1 : IMbc
{
    private readonly Cartridge _cart;
    private bool _ramEnabled;
    private int _bankLow = 1;   // 5-bit ROM bank
    private int _bankHigh;      // 2-bit RAM bank / upper ROM bits
    private bool _advancedMode; // banking mode select

    public Mbc1(Cartridge cart) => _cart = cart;

    public byte ReadRom(ushort address)
    {
        int bank;
        if (address < 0x4000)
        {
            bank = _advancedMode ? (_bankHigh << 5) : 0;
        }
        else
        {
            bank = (_bankHigh << 5) | _bankLow;
            address -= 0x4000;
        }
        var offset = (bank * 0x4000 + address) % Math.Max(_cart.Rom.Length, 1);
        return _cart.Rom[offset];
    }

    public void WriteRom(ushort address, byte value)
    {
        switch (address & 0xE000)
        {
            case 0x0000:
                _ramEnabled = (value & 0x0F) == 0x0A;
                break;
            case 0x2000:
                _bankLow = value & 0x1F;
                if (_bankLow == 0)
                    _bankLow = 1;
                break;
            case 0x4000:
                _bankHigh = value & 0x03;
                break;
            case 0x6000:
                _advancedMode = (value & 1) != 0;
                break;
        }
    }

    public byte ReadRam(ushort address)
    {
        if (!_ramEnabled || _cart.Ram.Length == 0)
            return 0xFF;
        var bank = _advancedMode ? _bankHigh : 0;
        var offset = (bank * 0x2000 + (address - 0xA000)) % _cart.Ram.Length;
        return _cart.Ram[offset];
    }

    public void WriteRam(ushort address, byte value)
    {
        if (!_ramEnabled || _cart.Ram.Length == 0)
            return;
        var bank = _advancedMode ? _bankHigh : 0;
        var offset = (bank * 0x2000 + (address - 0xA000)) % _cart.Ram.Length;
        _cart.Ram[offset] = value;
    }

    public void Save(System.IO.BinaryWriter w) { w.Write(_ramEnabled); w.Write(_bankLow); w.Write(_bankHigh); w.Write(_advancedMode); }

    public void Load(System.IO.BinaryReader r) { _ramEnabled = r.ReadBoolean(); _bankLow = r.ReadInt32(); _bankHigh = r.ReadInt32(); _advancedMode = r.ReadBoolean(); }
}

/// <summary>MBC2: 4-bit internal RAM, bank select via address bit 8.</summary>
internal sealed class Mbc2 : IMbc
{
    private readonly Cartridge _cart;
    private bool _ramEnabled;
    private int _romBank = 1;

    public Mbc2(Cartridge cart) => _cart = cart;

    public byte ReadRom(ushort address)
    {
        var bank = address < 0x4000 ? 0 : _romBank;
        var offset = (bank * 0x4000 + (address & 0x3FFF)) % Math.Max(_cart.Rom.Length, 1);
        return _cart.Rom[offset];
    }

    public void WriteRom(ushort address, byte value)
    {
        if (address >= 0x4000)
            return;
        if ((address & 0x100) == 0)
        {
            _ramEnabled = (value & 0x0F) == 0x0A;
        }
        else
        {
            _romBank = value & 0x0F;
            if (_romBank == 0)
                _romBank = 1;
        }
    }

    public byte ReadRam(ushort address)
    {
        if (!_ramEnabled)
            return 0xFF;
        return (byte)(_cart.Ram[(address - 0xA000) & 0x1FF] | 0xF0);
    }

    public void WriteRam(ushort address, byte value)
    {
        if (_ramEnabled)
            _cart.Ram[(address - 0xA000) & 0x1FF] = (byte)(value & 0x0F);
    }

    public void Save(System.IO.BinaryWriter w) { w.Write(_ramEnabled); w.Write(_romBank); }

    public void Load(System.IO.BinaryReader r) { _ramEnabled = r.ReadBoolean(); _romBank = r.ReadInt32(); }
}

/// <summary>MBC3, with the real-time clock when the cartridge has one.</summary>
internal sealed class Mbc3 : IMbc
{
    private readonly Cartridge _cart;
    private readonly Rtc? _rtc;
    private bool _ramEnabled;
    private int _romBank = 1;
    private int _ramBank; // 0-3 RAM, 8-C RTC registers

    public Mbc3(Cartridge cart, Rtc? rtc = null)
    {
        _cart = cart;
        _rtc = rtc;
    }

    public byte ReadRom(ushort address)
    {
        var bank = address < 0x4000 ? 0 : _romBank;
        var offset = (bank * 0x4000 + (address & 0x3FFF)) % Math.Max(_cart.Rom.Length, 1);
        return _cart.Rom[offset];
    }

    public void WriteRom(ushort address, byte value)
    {
        switch (address & 0xE000)
        {
            case 0x0000:
                _ramEnabled = (value & 0x0F) == 0x0A;
                break;
            case 0x2000:
                _romBank = value & 0x7F;
                if (_romBank == 0)
                    _romBank = 1;
                break;
            case 0x4000:
                _ramBank = value & 0x0F;
                break;
            case 0x6000:
                _rtc?.WriteLatch(value);
                break;
        }
    }

    private bool RtcSelected => _ramBank is >= 0x08 and <= 0x0C;

    public byte ReadRam(ushort address)
    {
        if (!_ramEnabled)
            return 0xFF;
        if (_ramBank >= 0x08)
            return RtcSelected && _rtc != null ? _rtc.Read(_ramBank) : (byte)0xFF;
        if (_cart.Ram.Length == 0)
            return 0xFF;
        var offset = (_ramBank * 0x2000 + (address - 0xA000)) % _cart.Ram.Length;
        return _cart.Ram[offset];
    }

    public void WriteRam(ushort address, byte value)
    {
        if (!_ramEnabled)
            return;
        if (_ramBank >= 0x08)
        {
            if (RtcSelected)
                _rtc?.Write(_ramBank, value);
            return;
        }
        if (_cart.Ram.Length == 0)
            return;
        var offset = (_ramBank * 0x2000 + (address - 0xA000)) % _cart.Ram.Length;
        _cart.Ram[offset] = value;
    }

    public void Save(System.IO.BinaryWriter w) { w.Write(_ramEnabled); w.Write(_romBank); w.Write(_ramBank); }

    public void Load(System.IO.BinaryReader r) { _ramEnabled = r.ReadBoolean(); _romBank = r.ReadInt32(); _ramBank = r.ReadInt32(); }
}

/// <summary>MBC5: 9-bit ROM banks, 4-bit RAM banks (rumble bit ignored).</summary>
internal sealed class Mbc5 : IMbc
{
    private readonly Cartridge _cart;
    private bool _ramEnabled;
    private int _romBank = 1;
    private int _ramBank;

    public Mbc5(Cartridge cart) => _cart = cart;

    public byte ReadRom(ushort address)
    {
        var bank = address < 0x4000 ? 0 : _romBank;
        var offset = (bank * 0x4000 + (address & 0x3FFF)) % Math.Max(_cart.Rom.Length, 1);
        return _cart.Rom[offset];
    }

    public void WriteRom(ushort address, byte value)
    {
        switch (address & 0xF000)
        {
            case 0x0000:
            case 0x1000:
                _ramEnabled = (value & 0x0F) == 0x0A;
                break;
            case 0x2000:
                _romBank = (_romBank & 0x100) | value;
                break;
            case 0x3000:
                _romBank = (_romBank & 0xFF) | ((value & 1) << 8);
                break;
            case 0x4000:
            case 0x5000:
                _ramBank = value & 0x0F;
                break;
        }
    }

    public byte ReadRam(ushort address)
    {
        if (!_ramEnabled || _cart.Ram.Length == 0)
            return 0xFF;
        var offset = (_ramBank * 0x2000 + (address - 0xA000)) % _cart.Ram.Length;
        return _cart.Ram[offset];
    }

    public void WriteRam(ushort address, byte value)
    {
        if (!_ramEnabled || _cart.Ram.Length == 0)
            return;
        var offset = (_ramBank * 0x2000 + (address - 0xA000)) % _cart.Ram.Length;
        _cart.Ram[offset] = value;
    }

    public void Save(System.IO.BinaryWriter w) { w.Write(_ramEnabled); w.Write(_romBank); w.Write(_ramBank); }

    public void Load(System.IO.BinaryReader r) { _ramEnabled = r.ReadBoolean(); _romBank = r.ReadInt32(); _ramBank = r.ReadInt32(); }
}
