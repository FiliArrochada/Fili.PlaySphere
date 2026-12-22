using System;
using Fili.PlaySphere.Emulation;

namespace Fili.PlaySphere.Emulation.GameBoy;

/// <summary>
/// IEmulatorCore adapter for the Game Boy family. One core covers the whole
/// SM83-based line: Game Boy, Game Boy Pocket/Light and Game Boy Color.
/// (Game Boy Advance is ARM-based hardware and needs its own core.)
/// </summary>
public sealed class GameBoyCore : IEmulatorCore
{
    private readonly GameBoyMachine _machine = new();

    public CoreMetadata Metadata { get; } = new()
    {
        Id = "filisphere-gb",
        Name = "FiliSphere GB",
        Version = "0.1.0",
        Systems = new[] { "Game Boy", "Game Boy Color" },
        FileExtensions = new[] { ".gb", ".gbc", ".sgb" }
    };

    public bool IsLoaded => _machine.Cartridge != null;

    public int VideoWidth => Ppu.ScreenWidth;
    public int VideoHeight => Ppu.ScreenHeight;
    public double FramesPerSecond => GameBoyMachine.RefreshRate;

    public ReadOnlySpan<uint> VideoBuffer => _machine.FrameBuffer;

    /// <summary>Cartridge title from the ROM header (available once loaded).</summary>
    public string? GameTitle => _machine.Cartridge?.Title;

    /// <summary>True when the loaded cartridge runs in Game Boy Color mode.</summary>
    public bool IsColorGame => _machine.ColorMode;

    public void LoadRom(ReadOnlySpan<byte> rom) => _machine.LoadCartridge(new Cartridge(rom));

    public void Reset()
    {
        if (IsLoaded)
            _machine.Reset();
    }

    public void RunFrame()
    {
        EnsureLoaded();
        _machine.RunFrame();
    }

    public void SetButton(EmulatorButton button, bool pressed) =>
        _machine.SetButton(button, pressed);

    public byte[]? GetBatteryRam() => _machine.Cartridge?.GetBatteryRam();

    public void SetBatteryRam(ReadOnlySpan<byte> data) =>
        _machine.Cartridge?.SetBatteryRam(data);

    public byte[] SaveState()
    {
        EnsureLoaded();
        return _machine.SaveState();
    }

    public bool LoadState(ReadOnlySpan<byte> state) => _machine.LoadState(state);

    public void Dispose()
    {
        // Fully managed; nothing to release.
    }

    private void EnsureLoaded()
    {
        if (!IsLoaded)
            throw new InvalidOperationException("Load a ROM before running the core.");
    }
}
