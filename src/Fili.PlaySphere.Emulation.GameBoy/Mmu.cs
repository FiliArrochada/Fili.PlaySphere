using System;

namespace Fili.PlaySphere.Emulation.GameBoy;

/// <summary>
/// Memory map + IO register dispatch. Also owns OAM DMA, CGB HDMA and the
/// KEY1 double-speed switch.
/// </summary>
public sealed class Mmu
{
    private readonly byte[] _wram = new byte[0x8000]; // 8 banks of 4 KB (CGB)
    private readonly byte[] _hram = new byte[0x7F];

    private Cartridge? _cartridge;
    private bool _colorMode;
    private byte _wramBank = 1;
    private byte _serialData;
    private byte _serialControl;

    // CGB double speed
    private bool _speedSwitchArmed;
    public bool DoubleSpeed { get; private set; }

    // CGB HDMA
    private ushort _hdmaSource;
    private ushort _hdmaDestination;
    private int _hdmaBlocksRemaining;
    private bool _hdmaActive;

    /// <summary>
    /// A byte the game shifted out of the link port. Nothing is connected; hardware test ROMs
    /// print their results this way.
    /// </summary>
    public event Action<byte>? SerialSent;

    public byte InterruptFlags { get; set; } = 0xE1;
    public byte InterruptEnable { get; set; }

    public Ppu Ppu { get; }
    public GbTimer Timer { get; }
    public Joypad Joypad { get; }
    public Apu Apu { get; }

    public Mmu()
    {
        Ppu = new Ppu();
        Timer = new GbTimer();
        Joypad = new Joypad();
        Apu = new Apu();

        Timer.Overflow += () => RequestInterrupt(2);
        Joypad.ButtonPressed += () => RequestInterrupt(4);
        Ppu.InterruptRequested += RequestInterrupt;
        Ppu.HBlankStarted += PerformHdmaBlock;
    }

    public void Load(Cartridge cartridge, bool colorMode)
    {
        _cartridge = cartridge;
        _colorMode = colorMode;
        _wramBank = 1;
        _serialData = 0;
        _serialControl = 0x7E;
        DoubleSpeed = false;
        _speedSwitchArmed = false;
        _hdmaActive = false;
        _hdmaBlocksRemaining = 0;
        InterruptFlags = 0xE1;
        InterruptEnable = 0;
        Array.Clear(_wram);
        Array.Clear(_hram);
        Ppu.Reset(colorMode);
        Timer.Reset();
        Apu.Reset();
    }

    internal void Save(System.IO.BinaryWriter w)
    {
        w.Write(_wram); w.Write(_hram);
        w.Write(_colorMode); w.Write(_wramBank); w.Write(_serialData); w.Write(_serialControl);
        w.Write(_speedSwitchArmed); w.Write(DoubleSpeed);
        w.Write(_hdmaSource); w.Write(_hdmaDestination); w.Write(_hdmaBlocksRemaining); w.Write(_hdmaActive);
        w.Write(InterruptFlags); w.Write(InterruptEnable);
        Ppu.Save(w); Timer.Save(w); Joypad.Save(w); Apu.Save(w);
    }

    internal void Load(System.IO.BinaryReader r)
    {
        r.ReadBytes(_wram.Length).CopyTo(_wram, 0);
        r.ReadBytes(_hram.Length).CopyTo(_hram, 0);
        _colorMode = r.ReadBoolean(); _wramBank = r.ReadByte(); _serialData = r.ReadByte(); _serialControl = r.ReadByte();
        _speedSwitchArmed = r.ReadBoolean(); DoubleSpeed = r.ReadBoolean();
        _hdmaSource = r.ReadUInt16(); _hdmaDestination = r.ReadUInt16(); _hdmaBlocksRemaining = r.ReadInt32(); _hdmaActive = r.ReadBoolean();
        InterruptFlags = r.ReadByte(); InterruptEnable = r.ReadByte();
        Ppu.Load(r); Timer.Load(r); Joypad.Load(r); Apu.Load(r);
    }

    public void RequestInterrupt(int bit) => InterruptFlags = (byte)(InterruptFlags | (1 << bit));

    /// <summary>STOP instruction hook: performs a pending KEY1 speed switch.</summary>
    public void OnStop()
    {
        if (!_speedSwitchArmed)
            return;
        DoubleSpeed = !DoubleSpeed;
        _speedSwitchArmed = false;
    }

    public byte Read(ushort address)
    {
        switch (address)
        {
            case < 0x8000:
                return _cartridge?.ReadRom(address) ?? 0xFF;
            case < 0xA000:
                return Ppu.ReadVram(address);
            case < 0xC000:
                return _cartridge?.ReadRam(address) ?? 0xFF;
            case < 0xD000:
                return _wram[address - 0xC000];
            case < 0xE000:
                return _wram[_wramBank * 0x1000 + (address - 0xD000)];
            case < 0xFE00:
                return Read((ushort)(address - 0x2000)); // echo RAM
            case < 0xFEA0:
                return Ppu.Oam[address - 0xFE00];
            case < 0xFF00:
                return 0xFF; // unusable
            case < 0xFF80:
                return ReadIo(address);
            case < 0xFFFF:
                return _hram[address - 0xFF80];
            default:
                return InterruptEnable;
        }
    }

    public void Write(ushort address, byte value)
    {
        switch (address)
        {
            case < 0x8000:
                _cartridge?.WriteRom(address, value);
                break;
            case < 0xA000:
                Ppu.WriteVram(address, value);
                break;
            case < 0xC000:
                _cartridge?.WriteRam(address, value);
                break;
            case < 0xD000:
                _wram[address - 0xC000] = value;
                break;
            case < 0xE000:
                _wram[_wramBank * 0x1000 + (address - 0xD000)] = value;
                break;
            case < 0xFE00:
                Write((ushort)(address - 0x2000), value); // echo RAM
                break;
            case < 0xFEA0:
                Ppu.Oam[address - 0xFE00] = value;
                break;
            case < 0xFF00:
                break; // unusable
            case < 0xFF80:
                WriteIo(address, value);
                break;
            case < 0xFFFF:
                _hram[address - 0xFF80] = value;
                break;
            default:
                InterruptEnable = value;
                break;
        }
    }

    private byte ReadIo(ushort address) => address switch
    {
        0xFF00 => Joypad.Read(),
        0xFF01 => _serialData,
        0xFF02 => _serialControl,
        0xFF04 => Timer.Div,
        0xFF05 => Timer.Tima,
        0xFF06 => Timer.Tma,
        0xFF07 => Timer.Tac,
        0xFF0F => (byte)(InterruptFlags | 0xE0),
        >= 0xFF10 and <= 0xFF3F => Apu.Read(address),
        >= 0xFF40 and <= 0xFF4B => Ppu.ReadRegister(address),
        0xFF4D when _colorMode => (byte)((DoubleSpeed ? 0x80 : 0) | (_speedSwitchArmed ? 1 : 0) | 0x7E),
        0xFF4F => Ppu.ReadRegister(address),
        0xFF55 when _colorMode => _hdmaActive ? (byte)(_hdmaBlocksRemaining - 1) : (byte)0xFF,
        >= 0xFF68 and <= 0xFF6B when _colorMode => Ppu.ReadRegister(address),
        0xFF70 when _colorMode => _wramBank,
        _ => 0xFF
    };

    private void WriteIo(ushort address, byte value)
    {
        switch (address)
        {
            case 0xFF00: Joypad.Write(value); break;
            case 0xFF01: _serialData = value; break;
            case 0xFF02:
                _serialControl = value;
                // No link cable: a started transfer completes instantly with 0xFF.
                if ((value & 0x80) != 0)
                {
                    SerialSent?.Invoke(_serialData);
                    _serialData = 0xFF;
                    _serialControl = (byte)(value & 0x7F);
                    RequestInterrupt(3);
                }
                break;
            case 0xFF04: Timer.ResetDiv(); break;
            case 0xFF05: Timer.Tima = value; break;
            case 0xFF06: Timer.Tma = value; break;
            case 0xFF07: Timer.Tac = value; break;
            case 0xFF0F: InterruptFlags = (byte)(value & 0x1F); break;
            case >= 0xFF10 and <= 0xFF3F: Apu.Write(address, value); break;
            case 0xFF46: OamDma(value); break;
            case >= 0xFF40 and <= 0xFF4B: Ppu.WriteRegister(address, value); break;
            case 0xFF4D when _colorMode: _speedSwitchArmed = (value & 1) != 0; break;
            case 0xFF4F: Ppu.WriteRegister(address, value); break;
            case 0xFF51 when _colorMode: _hdmaSource = (ushort)((_hdmaSource & 0x00FF) | (value << 8)); break;
            case 0xFF52 when _colorMode: _hdmaSource = (ushort)((_hdmaSource & 0xFF00) | (value & 0xF0)); break;
            case 0xFF53 when _colorMode: _hdmaDestination = (ushort)((_hdmaDestination & 0x00FF) | ((value & 0x1F) << 8)); break;
            case 0xFF54 when _colorMode: _hdmaDestination = (ushort)((_hdmaDestination & 0xFF00) | (value & 0xF0)); break;
            case 0xFF55 when _colorMode: StartHdma(value); break;
            case >= 0xFF68 and <= 0xFF6B when _colorMode: Ppu.WriteRegister(address, value); break;
            case 0xFF70 when _colorMode:
                _wramBank = (byte)(value & 0x07);
                if (_wramBank == 0)
                    _wramBank = 1;
                break;
        }
    }

    private void OamDma(byte page)
    {
        var source = (ushort)(page << 8);
        for (var i = 0; i < 0xA0; i++)
            Ppu.Oam[i] = Read((ushort)(source + i));
    }

    private void StartHdma(byte value)
    {
        var blocks = (value & 0x7F) + 1;

        if ((value & 0x80) == 0)
        {
            if (_hdmaActive)
            {
                // Writing with bit 7 clear cancels an active HBlank DMA.
                _hdmaActive = false;
                return;
            }
            // General-purpose DMA: transfer everything immediately.
            for (var i = 0; i < blocks; i++)
                TransferHdmaBlock();
        }
        else
        {
            _hdmaActive = true;
            _hdmaBlocksRemaining = blocks;
        }
    }

    private void PerformHdmaBlock()
    {
        if (!_hdmaActive)
            return;
        TransferHdmaBlock();
        if (--_hdmaBlocksRemaining <= 0)
            _hdmaActive = false;
    }

    private void TransferHdmaBlock()
    {
        for (var i = 0; i < 0x10; i++)
        {
            var destination = (ushort)(0x8000 | ((_hdmaDestination + i) & 0x1FFF));
            Ppu.WriteVram(destination, Read((ushort)(_hdmaSource + i)));
        }
        _hdmaSource += 0x10;
        _hdmaDestination += 0x10;
    }
}
