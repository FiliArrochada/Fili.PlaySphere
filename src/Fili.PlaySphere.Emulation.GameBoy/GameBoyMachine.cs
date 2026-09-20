using System;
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
