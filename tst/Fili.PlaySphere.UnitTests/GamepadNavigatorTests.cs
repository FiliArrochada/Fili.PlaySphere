using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Emulation;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.Services.Gamepad;
using Fili.PlaySphere.ViewModels;
using Fili.PlaySphere.Views;
using Xunit;

namespace Fili.PlaySphere.UnitTests;

/// <summary>
/// The navigator turns pad buttons into the keys the UI already handles. These pin the mapping
/// end to end (a real Window, real focus), the capture a page takes for raw buttons, and that a
/// pad does nothing while the window is not the active one.
/// </summary>
public class GamepadNavigatorTests
{
    private static void Pump(Window window)
    {
        for (var i = 0; i < 3; i++)
        {
            Dispatcher.UIThread.RunJobs();
            window.Measure(new Size(window.Width, window.Height));
            window.Arrange(new Rect(0, 0, window.Width, window.Height));
        }
        Dispatcher.UIThread.RunJobs();
    }

    private static (Window Window, GamepadNavigator Navigator, Button First, Button Second) TwoButtons()
    {
        var first = new Button { Content = "First" };
        var second = new Button { Content = "Second" };
        var window = new Window
        {
            Width = 400,
            Height = 300,
            Content = new StackPanel { Children = { first, second } },
        };
        XYFocus.SetNavigationModes(window, XYFocusNavigationModes.Enabled);
        window.Show();
        window.Activate();
        Pump(window);

        var navigator = new GamepadNavigator(new NullGamepadService());
        navigator.Attach(window);
        return (window, navigator, first, second);
    }

    private static void Tap(GamepadNavigator navigator, GamepadButton button)
    {
        navigator.OnButtonChanged(button, true);
        navigator.OnButtonChanged(button, false);
        Dispatcher.UIThread.RunJobs();
    }

    [Fact]
    public Task TheFirstDirectionFocusesAControlWhenNothingHasFocus() => UiThread.RunAsync(() =>
    {
        var (window, navigator, first, _) = TwoButtons();
        Assert.Null(window.FocusManager?.GetFocusedElement());

        Tap(navigator, GamepadButton.DPadDown);

        Assert.Same(first, window.FocusManager?.GetFocusedElement());
        window.Close();
    });

    [Fact]
    public Task TheDPadMovesFocusLikeTheArrowKeys() => UiThread.RunAsync(() =>
    {
        var (window, navigator, first, second) = TwoButtons();
        first.Focus();

        Tap(navigator, GamepadButton.DPadDown);

        Assert.Same(second, window.FocusManager?.GetFocusedElement());
        window.Close();
    });

    [Fact]
    public Task SouthActivatesTheFocusedButton() => UiThread.RunAsync(() =>
    {
        var (window, navigator, first, _) = TwoButtons();
        var clicks = 0;
        first.Command = new RelayCommand(() => clicks++);
        first.Focus();

        Tap(navigator, GamepadButton.South);

        Assert.Equal(1, clicks);
        window.Close();
    });

    [Fact]
    public Task TheKeysAreMarkedAsComingFromAGamepad() => UiThread.RunAsync(() =>
    {
        var (window, navigator, first, _) = TwoButtons();
        first.Focus();
        var seen = new List<(Key Key, KeyModifiers Modifiers, KeyDeviceType? Device)>();
        window.AddHandler(InputElement.KeyDownEvent,
            (_, e) => seen.Add((e.Key, e.KeyModifiers, e.KeyDeviceType)),
            RoutingStrategies.Tunnel, handledEventsToo: true);

        Tap(navigator, GamepadButton.East);
        Tap(navigator, GamepadButton.North);
        Tap(navigator, GamepadButton.RightShoulder);

        Assert.Equal(
            [
                (Key.Escape, KeyModifiers.None, KeyDeviceType.Gamepad),
                (Key.K, KeyModifiers.Control, KeyDeviceType.Gamepad),
                (Key.Tab, KeyModifiers.None, KeyDeviceType.Gamepad),
            ],
            seen);
        window.Close();
    });

    [Fact]
    public Task ACaptureTakesEveryButtonButGuide() => UiThread.RunAsync(() =>
    {
        var (window, navigator, first, _) = TwoButtons();
        first.Focus();
        var captured = new List<(GamepadButton, bool)>();
        var keys = new List<Key>();
        window.AddHandler(InputElement.KeyDownEvent, (_, e) => keys.Add(e.Key),
            RoutingStrategies.Tunnel, handledEventsToo: true);

        using (navigator.Capture((button, pressed) => captured.Add((button, pressed))))
        {
            Tap(navigator, GamepadButton.South);
            Tap(navigator, GamepadButton.Guide);
        }
        Tap(navigator, GamepadButton.South);

        Assert.Equal([(GamepadButton.South, true), (GamepadButton.South, false)], captured);
        Assert.Equal([Key.Escape, Key.Enter], keys);
        window.Close();
    });

    [Fact]
    public Task GuideLeavesThePlayer() => UiThread.RunAsync(() =>
    {
        var services = new AppServices();
        AppCommands.Initialize(services);
        var model = new MainViewModel(services);
        AppCommands.AttachShell(model);
        var window = new Window { Content = new MainView { DataContext = model }, Width = 1440, Height = 900 };
        window.Show();
        window.Activate();
        Pump(window);

        var core = new Emulation.GameBoy.GameBoyCore();
        core.LoadRom(BlankRom());
        var player = new PlayerViewModel(services, core, "blank.gb");
        services.Navigation.Push(player);
        Pump(window);
        Assert.Same(player, services.Navigation.Current);

        Tap(services.GamepadNavigator, GamepadButton.Guide);

        Assert.NotSame(player, services.Navigation.Current);
        window.Close();
    });

    [Fact]
    public Task AnInactiveWindowIgnoresThePad() => UiThread.RunAsync(() =>
    {
        var (window, navigator, first, _) = TwoButtons();
        var clicks = 0;
        first.Command = new RelayCommand(() => clicks++);
        first.Focus();
        // The headless platform never deactivates a window, so the check is stood in for.
        navigator.IsForeground = _ => false;

        Tap(navigator, GamepadButton.South);
        Tap(navigator, GamepadButton.DPadDown);

        Assert.Equal(0, clicks);
        Assert.Same(first, window.FocusManager?.GetFocusedElement());
        window.Close();
    });

    [Fact]
    public Task ThePlayerTakesFaceButtonsByPositionAndLetsGoOnLeaving() => UiThread.RunAsync(() =>
    {
        var services = new AppServices();
        var core = new RecordingCore();
        var player = new PlayerViewModel(services, core, "fake.gb");
        services.Navigation.Push(player);

        services.GamepadNavigator.OnButtonChanged(GamepadButton.East, true);
        services.GamepadNavigator.OnButtonChanged(GamepadButton.South, true);
        services.GamepadNavigator.OnButtonChanged(GamepadButton.Back, true);
        Assert.Equal([EmulatorButton.A, EmulatorButton.B, EmulatorButton.Select], core.Held);

        player.OnDeactivated();
        Assert.Empty(core.Held);

        // Once the player is gone the pad no longer reaches the core.
        services.GamepadNavigator.OnButtonChanged(GamepadButton.East, true);
        Assert.Empty(core.Held);
    });

    private sealed class RecordingCore : IEmulatorCore
    {
        public List<EmulatorButton> Held { get; } = [];
        public CoreMetadata Metadata { get; } = new Emulation.GameBoy.GameBoyCore().Metadata;
        public bool IsLoaded => true;
        public int VideoWidth => 160;
        public int VideoHeight => 144;
        public ReadOnlySpan<uint> VideoBuffer => new uint[160 * 144];
        public double FramesPerSecond => 60;
        public void SetButton(EmulatorButton button, bool pressed)
        {
            Held.Remove(button);
            if (pressed)
                Held.Add(button);
        }
        public void LoadRom(ReadOnlySpan<byte> rom) { }
        public void Reset() { }
        public void RunFrame() { }
        public byte[]? GetBatteryRam() => null;
        public void SetBatteryRam(ReadOnlySpan<byte> data) { }
        public byte[] SaveState() => Array.Empty<byte>();
        public bool LoadState(ReadOnlySpan<byte> state) => false;
        public void Dispose() { }
    }

    /// <summary>A 32 KB ROM-only cartridge whose code loops forever: enough to construct a core.</summary>
    private static byte[] BlankRom()
    {
        var rom = new byte[0x8000];
        rom[0x100] = 0x18; // JR -2
        rom[0x101] = 0xFE;
        return rom;
    }
}
