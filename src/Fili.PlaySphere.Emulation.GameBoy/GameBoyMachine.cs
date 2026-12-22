using System;
using System.IO;
using System.Security.Cryptography;
using Fili.PlaySphere.Emulation;

namespace Fili.PlaySphere.Emulation.GameBoy;

/// <summary>
/// The assembled machine: CPU + MMU (PPU, timer, joypad, APU, cartridge).
/// Drives emulation one video frame at a time.
/// </summary>
public sealed class GameBoyMachine
{
    /// <summary>Base clock: 4 194 304 Hz; 70 224 cycles per frame ≈ 59.73 fps.</summary>
    public const double RefreshRate = 4_194_304.0 / 70_224.0;

    private readonly Mmu _mmu;
    private readonly Sm83Cpu _cpu;
    private int _pendingBaseCycles;

    public Cartridge? Cartridge { get; private set; }
    public bool ColorMode { get; private set; }

    public GameBoyMachine()
    {
        _mmu = new Mmu();
        _cpu = new Sm83Cpu(_mmu);
    }

    public uint[] FrameBuffer => _mmu.Ppu.FrameBuffer;

    /// <summary>Bytes the game sends out of the link port (nothing is connected).</summary>
    public event Action<byte>? SerialSent
    {
        add => _mmu.SerialSent += value;
        remove => _mmu.SerialSent -= value;
    }

    public void LoadCartridge(Cartridge cartridge)
    {
        Cartridge = cartridge;
        ColorMode = cartridge.SupportsColor;
        Reset();
    }

    public void Reset()
    {
        if (Cartridge == null)
            throw new InvalidOperationException("No cartridge loaded.");
        _mmu.Load(Cartridge, ColorMode);
        _cpu.Reset(ColorMode);
        _pendingBaseCycles = 0;
    }

    /// <summary>Identifies a snapshot from this core; the number after it is the layout version.</summary>
    private static ReadOnlySpan<byte> StateTag => "FPSGBST"u8;
    private const byte StateVersion = 1;
    private const int StateHeaderLength = 7 + 1 + 32;

    /// <summary>
    /// The whole machine as bytes, taken between frames: a header (tag, layout version, the ROM's
    /// SHA-256) and then the CPU, memory, video, timer, joypad lines, APU registers and cartridge.
    /// </summary>
    public byte[] SaveState()
    {
        if (Cartridge == null)
            throw new InvalidOperationException("No cartridge loaded.");
        using var stream = new MemoryStream();
        using (var w = new BinaryWriter(stream))
        {
            w.Write(StateTag);
            w.Write(StateVersion);
            w.Write(SHA256.HashData(Cartridge.Rom));
            w.Write(ColorMode);
            w.Write(_pendingBaseCycles);
            _cpu.Save(w);
            _mmu.Save(w);
            Cartridge.SaveState(w);
        }
        return stream.ToArray();
    }

    /// <summary>
    /// Resumes from <see cref="SaveState"/>. False, and the machine untouched, when the bytes are
    /// not a snapshot of this ROM in this layout or are cut short.
    /// </summary>
    public bool LoadState(ReadOnlySpan<byte> state)
    {
        if (Cartridge == null)
            return false;
        if (state.Length < StateHeaderLength
            || !state[..StateTag.Length].SequenceEqual(StateTag)
            || state[StateTag.Length] != StateVersion
            || !state.Slice(StateTag.Length + 1, 32).SequenceEqual(SHA256.HashData(Cartridge.Rom)))
            return false;

        var before = SaveState();
        try
        {
            ReadBody(state[StateHeaderLength..].ToArray());
            return true;
        }
        catch (EndOfStreamException)
        {
            ReadBody(before.AsSpan(StateHeaderLength).ToArray());
            return false;
        }
    }

    private void ReadBody(byte[] body)
    {
        using var r = new BinaryReader(new MemoryStream(body));
        ColorMode = r.ReadBoolean();
        _pendingBaseCycles = r.ReadInt32();
        _cpu.Load(r);
        _mmu.Load(r);
        Cartridge!.LoadState(r);
    }

    public void SetButton(EmulatorButton button, bool pressed) =>
        _mmu.Joypad.SetButton(button, pressed);

    /// <summary>Run until the PPU signals the end of a video frame.</summary>
    public void RunFrame()
    {
        if (Cartridge == null)
            throw new InvalidOperationException("No cartridge loaded.");

        // Safety net: never spin more than two frames' worth of cycles even
        // if the LCD is disabled (the PPU still counts frame time then).
        var safety = 70_224 * 4;

        while (!_mmu.Ppu.FrameReady && safety > 0)
        {
            var cpuCycles = _cpu.Step();

            // Timer runs at the CPU clock; PPU at the base clock. In CGB
            // double-speed mode two CPU cycles pass per base cycle.
            _mmu.Timer.Tick(cpuCycles);

            var baseCycles = cpuCycles;
            if (_mmu.DoubleSpeed)
            {
                _pendingBaseCycles += cpuCycles;
                baseCycles = _pendingBaseCycles >> 1;
                _pendingBaseCycles &= 1;
            }

            _mmu.Ppu.Tick(baseCycles);
            safety -= cpuCycles;
        }

        _mmu.Ppu.AcknowledgeFrame();
    }
}
