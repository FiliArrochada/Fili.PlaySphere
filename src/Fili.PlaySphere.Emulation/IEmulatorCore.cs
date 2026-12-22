using System;

namespace Fili.PlaySphere.Emulation;

/// <summary>
/// Contract every Fili.PlaySphere console core implements. The frontend drives
/// the core one video frame at a time and presents the framebuffer.
/// </summary>
public interface IEmulatorCore : IDisposable
{
    CoreMetadata Metadata { get; }

    /// <summary>True once a ROM is loaded and the machine can run.</summary>
    bool IsLoaded { get; }

    /// <summary>Parse and load a ROM image, resetting the machine.</summary>
    void LoadRom(ReadOnlySpan<byte> rom);

    /// <summary>Hard-reset the machine, keeping the loaded ROM.</summary>
    void Reset();

    /// <summary>Advance emulation by exactly one video frame.</summary>
    void RunFrame();

    /// <summary>Framebuffer dimensions in pixels.</summary>
    int VideoWidth { get; }
    int VideoHeight { get; }

    /// <summary>
    /// The current frame, one pixel per element, packed as 0xAARRGGBB.
    /// Valid until the next <see cref="RunFrame"/> call.
    /// </summary>
    ReadOnlySpan<uint> VideoBuffer { get; }

    /// <summary>Video frames per second the core targets (e.g. ~59.7 for Game Boy).</summary>
    double FramesPerSecond { get; }

    /// <summary>Update the pressed state of a controller button.</summary>
    void SetButton(EmulatorButton button, bool pressed);

    /// <summary>
    /// Battery-backed cartridge RAM for persistent saves, or null when the
    /// cartridge has none. Call after <see cref="RunFrame"/>, persist to disk.
    /// </summary>
    byte[]? GetBatteryRam();

    /// <summary>Restore previously persisted battery RAM (call after LoadRom).</summary>
    void SetBatteryRam(ReadOnlySpan<byte> data);

    /// <summary>
    /// A snapshot of the whole machine between two frames (CPU, memory, video, timers,
    /// cartridge), to resume from exactly there with <see cref="LoadState"/>.
    /// </summary>
    byte[] SaveState();

    /// <summary>
    /// Resume from a <see cref="SaveState"/> snapshot of the same ROM. Returns false, leaving the
    /// machine as it was, when the snapshot is from another ROM, another core or unreadable.
    /// </summary>
    bool LoadState(ReadOnlySpan<byte> state);
}
