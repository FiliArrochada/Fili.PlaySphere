using Fili.PlaySphere.Emulation.GameBoy;
using Xunit;

namespace Fili.PlaySphere.UnitTests;

/// <summary>
/// Save states of the Game Boy core: a snapshot resumes the machine exactly, in the same machine
/// and in a fresh one, and a snapshot that does not fit is refused without touching the machine.
/// </summary>
public class GameBoySaveStateTests
{
    /// <summary>
    /// A 32 KB MBC5+RAM ROM (with a battery unless told otherwise): turns the LCD off, writes a tile, turns it on, then forever
    /// increments SCX and writes DIV through cartridge RAM (A000-BFFF, wrapping), so every frame
    /// differs and the RAM keeps changing.
    /// </summary>
    internal static byte[] Rom(byte marker = 0, bool battery = true)
    {
        var rom = new byte[0x8000];
        new byte[] { 0x00, 0xC3, 0x50, 0x01 }.CopyTo(rom, 0x100);
        rom[0x147] = battery ? (byte)0x1B : (byte)0x1A; // MBC5 + RAM (+ battery)
        rom[0x149] = 0x02; // 8 KB RAM
        rom[0x7FFF] = marker;
        new byte[]
        {
            0x3E, 0x00, 0xE0, 0x40,             // LCD off
            0x21, 0x00, 0x80, 0x06, 0x10,       // HL = 8000, B = 16
            0x7D, 0x22, 0x05, 0x20, 0xFB,       // tile 0 = 00..0F
            0x3E, 0x91, 0xE0, 0x40,             // LCD on
            0x3E, 0x0A, 0xEA, 0x00, 0x00,       // RAM enable
            0x21, 0x00, 0xA0,                   // HL = A000
            0xF0, 0x43, 0x3C, 0xE0, 0x43,       // main: SCX++
            0xF0, 0x04, 0x22,                   // (HL+) = DIV, which drifts pass to pass
            0x7C, 0xE6, 0x1F, 0xF6, 0xA0, 0x67, // keep HL inside A000-BFFF
            0x18, 0xF0,                         // jr main
        }.CopyTo(rom, 0x150);
        return rom;
    }

    private static GameBoyCore Running(int frames, byte marker = 0)
    {
        var core = new GameBoyCore();
        core.LoadRom(Rom(marker));
        Run(core, frames);
        return core;
    }

    private static void Run(GameBoyCore core, int frames)
    {
        for (var i = 0; i < frames; i++)
            core.RunFrame();
    }

    [Fact]
    public void ResumingAStateInTheSameMachineReplaysTheSameFrames()
    {
        var core = Running(10);
        var state = core.SaveState();
        var atSave = core.VideoBuffer.ToArray();
        var ramAtSave = core.GetBatteryRam();
        Run(core, 5);
        var frame = core.VideoBuffer.ToArray();
        var ram = core.GetBatteryRam();
        // The ROM moves picture and RAM, so the comparisons below mean something.
        Assert.NotEqual(atSave, frame);
        Assert.NotEqual(ramAtSave, ram);

        Assert.True(core.LoadState(state));
        Assert.Equal(atSave, core.VideoBuffer.ToArray());
        Run(core, 5);

        Assert.Equal(frame, core.VideoBuffer.ToArray());
        Assert.Equal(ram, core.GetBatteryRam());
    }

    [Fact]
    public void AStateResumesInAFreshMachineToo()
    {
        var core = Running(10);
        var state = core.SaveState();
        Run(core, 5);

        var fresh = Running(0);
        Assert.True(fresh.LoadState(state));
        Run(fresh, 5);

        Assert.Equal(core.VideoBuffer.ToArray(), fresh.VideoBuffer.ToArray());
        Assert.Equal(core.GetBatteryRam(), fresh.GetBatteryRam());
        Assert.Equal(core.SaveState(), fresh.SaveState());
    }

    [Fact]
    public void AStateOfAnotherRomIsRefusedAndChangesNothing()
    {
        var other = Running(10, marker: 1).SaveState();
        var core = Running(3);
        var before = core.SaveState();

        Assert.False(core.LoadState(other));
        Assert.Equal(before, core.SaveState());
    }

    [Fact]
    public void ACutShortStateIsRefusedAndChangesNothing()
    {
        var state = Running(10).SaveState();
        var core = Running(3);
        var before = core.SaveState();

        Assert.False(core.LoadState(state.AsSpan(0, state.Length - 100)));
        Assert.Equal(before, core.SaveState());
    }

    [Theory]
    [InlineData(0)] // the tag
    [InlineData(7)] // the layout version
    public void AStateWithAnotherTagOrVersionIsRefused(int index)
    {
        var state = Running(10).SaveState();
        state[index] ^= 0xFF;
        var core = Running(3);
        var before = core.SaveState();

        Assert.False(core.LoadState(state));
        Assert.Equal(before, core.SaveState());
    }
}
