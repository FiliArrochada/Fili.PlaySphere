using Fili.PlaySphere.Emulation.GameBoy;
using Xunit;

namespace Fili.PlaySphere.UnitTests;

/// <summary>
/// The MBC3 real-time clock, driven through the cartridge's bus the way a game does: enable RAM,
/// select register 0x08-0x0C, write it, latch with 0 then 1 at 0x6000, read the latched copy.
/// </summary>
public class GameBoyRtcTests
{
    private const int S = 0x08, M = 0x09, H = 0x0A, DL = 0x0B, DH = 0x0C;

    private DateTimeOffset _now = new(2026, 12, 22, 10, 0, 0, TimeSpan.Zero);

    private Cartridge Cart(byte mapper = 0x10, byte ramCode = 0x03)
    {
        var rom = new byte[0x8000];
        rom[0x147] = mapper;
        rom[0x149] = ramCode;
        var cart = new Cartridge(rom, () => _now);
        cart.WriteRom(0x0000, 0x0A); // enable RAM and clock
        return cart;
    }

    private static void Set(Cartridge cart, int register, byte value)
    {
        cart.WriteRom(0x4000, (byte)register);
        cart.WriteRam(0xA000, value);
    }

    private static void Latch(Cartridge cart)
    {
        cart.WriteRom(0x6000, 0);
        cart.WriteRom(0x6000, 1);
    }

    private static byte Get(Cartridge cart, int register)
    {
        cart.WriteRom(0x4000, (byte)register);
        return cart.ReadRam(0xA000);
    }

    private static (int Day, int H, int M, int S) Time(Cartridge cart)
    {
        Latch(cart);
        return (Get(cart, DL) | ((Get(cart, DH) & 1) << 8), Get(cart, H), Get(cart, M), Get(cart, S));
    }

    [Fact]
    public void TheClockCarriesSecondsIntoMinutesHoursAndTheNinthDayBit()
    {
        var cart = Cart();
        Set(cart, S, 58);
        Set(cart, M, 59);
        Set(cart, H, 23);
        Set(cart, DL, 0xFF);

        _now = _now.AddSeconds(2);

        Assert.Equal((256, 0, 0, 0), Time(cart));
    }

    [Fact]
    public void TheGameReadsTheLatchedCopyUntilItLatchesAgain()
    {
        var cart = Cart();
        Assert.Equal((0, 0, 0, 0), Time(cart));

        _now = _now.AddSeconds(75);
        Set(cart, H, 5); // a write brings the live registers up to date
        Assert.Equal(0, Get(cart, S));
        Assert.Equal(0, Get(cart, M));
        Assert.Equal(0, Get(cart, H));

        Assert.Equal((0, 5, 1, 15), Time(cart));
    }

    [Fact]
    public void LatchingNeedsAZeroBeforeTheOne()
    {
        var cart = Cart();
        _now = _now.AddSeconds(5);
        cart.WriteRom(0x6000, 1);
        Assert.Equal(0, Get(cart, S));

        cart.WriteRom(0x6000, 0);
        cart.WriteRom(0x6000, 1);
        Assert.Equal(5, Get(cart, S));
    }

    [Fact]
    public void TheHaltBitStopsTheClock()
    {
        var cart = Cart();
        _now = _now.AddSeconds(3);
        Set(cart, DH, 0x40);
        _now = _now.AddHours(5);
        Assert.Equal((0, 0, 0, 3), Time(cart));

        Set(cart, DH, 0x00);
        _now = _now.AddSeconds(2);
        Assert.Equal((0, 0, 0, 5), Time(cart));
    }

    [Fact]
    public void PassingDay511WrapsToZeroAndSetsTheCarryUntilTheGameClearsIt()
    {
        var cart = Cart();
        Set(cart, S, 59);
        Set(cart, M, 59);
        Set(cart, H, 23);
        Set(cart, DL, 0xFF);
        Set(cart, DH, 0x01);

        _now = _now.AddSeconds(1);

        Assert.Equal((0, 0, 0, 0), Time(cart));
        Assert.Equal(0x80, Get(cart, DH) & 0x80);

        _now = _now.AddDays(1);
        Assert.Equal(1, Time(cart).Day);
        Assert.Equal(0x80, Get(cart, DH) & 0x80);
    }

    [Fact]
    public void ASaveKeepsTheRamAndTheClockAndTheClockRunsOnWhileTheGameIsOff()
    {
        var cart = Cart();
        cart.WriteRom(0x4000, 0x00);
        cart.WriteRam(0xA123, 0x5A);
        Set(cart, H, 7);
        Set(cart, M, 30);

        var save = cart.GetBatteryRam()!;
        Assert.Equal(32 * 1024 + 48, save.Length);

        _now = _now.AddHours(26);
        var later = Cart();
        later.SetBatteryRam(save);

        later.WriteRom(0x4000, 0x00);
        Assert.Equal(0x5A, later.ReadRam(0xA123));
        Assert.Equal((1, 9, 30, 0), Time(later));
    }

    [Fact]
    public void OnlyClockCartridgesCarryTheClockTrailer()
    {
        var clockNoRam = Cart(mapper: 0x0F, ramCode: 0x00);
        Assert.True(clockNoRam.HasRtc);
        Assert.Equal(48, clockNoRam.GetBatteryRam()!.Length);

        var noClock = Cart(mapper: 0x13, ramCode: 0x03);
        Assert.False(noClock.HasRtc);
        Assert.Equal(32 * 1024, noClock.GetBatteryRam()!.Length);
        Assert.Equal(0xFF, Get(noClock, S));
    }

    [Fact]
    public void ASaveWithoutAClockTrailerRestoresTheRamAndKeepsTheClockAtNow()
    {
        var cart = Cart();
        var ramOnly = new byte[32 * 1024];
        ramOnly[0] = 0x11;
        cart.SetBatteryRam(ramOnly);

        cart.WriteRom(0x4000, 0x00);
        Assert.Equal(0x11, cart.ReadRam(0xA000));
        Assert.Equal((0, 0, 0, 0), Time(cart));
    }
}
