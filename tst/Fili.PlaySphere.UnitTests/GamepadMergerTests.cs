using Fili.PlaySphere.Services.Gamepad;
using Xunit;

namespace Fili.PlaySphere.UnitTests;

/// <summary>The merged pad: any pad holding a button holds it, and the stick has hysteresis.</summary>
public class GamepadMergerTests
{
    private readonly List<(GamepadButton Button, bool Pressed)> _changes = new();
    private readonly GamepadMerger _merger;

    public GamepadMergerTests() => _merger = new GamepadMerger((b, p) => _changes.Add((b, p)));

    [Fact]
    public void AButtonHeldOnTwoPadsGoesUpOnlyWhenBothLetGo()
    {
        _merger.Button(1, GamepadButton.South, true);
        _merger.Button(2, GamepadButton.South, true);
        _merger.Button(1, GamepadButton.South, false);
        Assert.Equal(new[] { (GamepadButton.South, true) }, _changes);

        _merger.Button(2, GamepadButton.South, false);
        Assert.Equal((GamepadButton.South, false), _changes[^1]);
        Assert.Equal(2, _changes.Count);
    }

    [Fact]
    public void ARepeatedDownFromOnePadStillLetsGoOnOneUp()
    {
        _merger.Button(1, GamepadButton.East, true);
        _merger.Button(1, GamepadButton.East, true);
        _merger.Button(1, GamepadButton.East, false);
        Assert.Equal(new[] { (GamepadButton.East, true), (GamepadButton.East, false) }, _changes);
    }

    [Fact]
    public void TheStickPressesAtTheThresholdAndLetsGoOnlyBelowTheLowerOne()
    {
        _merger.LeftStick(1, vertical: false, GamepadMerger.PressAt - 1);
        Assert.Empty(_changes);

        _merger.LeftStick(1, vertical: false, GamepadMerger.PressAt);
        Assert.Equal(new[] { (GamepadButton.DPadRight, true) }, _changes);

        // Resting between the two thresholds keeps it held: no chatter.
        _merger.LeftStick(1, vertical: false, GamepadMerger.ReleaseAt);
        _merger.LeftStick(1, vertical: false, GamepadMerger.PressAt + 500);
        Assert.Single(_changes);

        _merger.LeftStick(1, vertical: false, GamepadMerger.ReleaseAt - 1);
        Assert.Equal((GamepadButton.DPadRight, false), _changes[^1]);
    }

    [Fact]
    public void NegativeDeflectionIsLeftAndUp()
    {
        _merger.LeftStick(1, vertical: false, short.MinValue);
        _merger.LeftStick(1, vertical: true, -20000);
        Assert.Equal(new[] { (GamepadButton.DPadLeft, true), (GamepadButton.DPadUp, true) }, _changes);
    }

    [Fact]
    public void TheStickAndTheDPadOfOnePadAreSeparateHolders()
    {
        _merger.Button(1, GamepadButton.DPadDown, true);
        _merger.LeftStick(1, vertical: true, 20000);
        _merger.Button(1, GamepadButton.DPadDown, false);
        Assert.Equal(new[] { (GamepadButton.DPadDown, true) }, _changes);

        _merger.LeftStick(1, vertical: true, 0);
        Assert.Equal((GamepadButton.DPadDown, false), _changes[^1]);
    }

    [Fact]
    public void RemovingAPadLetsGoOfEverythingItHeldButNotOtherPads()
    {
        _merger.Button(1, GamepadButton.Start, true);
        _merger.LeftStick(1, vertical: false, 20000);
        _merger.Button(2, GamepadButton.North, true);
        _changes.Clear();

        _merger.Remove(1);
        Assert.Equal(2, _changes.Count);
        Assert.Contains((GamepadButton.Start, false), _changes);
        Assert.Contains((GamepadButton.DPadRight, false), _changes);
        Assert.DoesNotContain(_changes, c => c.Button == GamepadButton.North);
    }
}
