using Fili.PlaySphere.Emulation.GameBoy;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.ViewModels;
using Xunit;

namespace Fili.PlaySphere.UnitTests;

/// <summary>
/// The player's quick-save slot, on the real Game Boy core and a throwaway saves folder.
/// </summary>
public sealed class PlayerSaveStateTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "fps-states-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    private (PlayerViewModel Player, GameBoyCore Core) Open(string romName, byte marker = 0)
    {
        var core = new GameBoyCore();
        // No battery, so leaving the player writes no .sav into the real app-data folder.
        core.LoadRom(GameBoySaveStateTests.Rom(marker, battery: false));
        var player = new PlayerViewModel(new AppServices(), core, romName, new SaveStateStore(_folder));
        player.OnDeactivated(); // stops the frame timer: the test steps frames itself
        return (player, core);
    }

    private static void Run(GameBoyCore core, int frames)
    {
        for (var i = 0; i < frames; i++)
            core.RunFrame();
    }

    [Fact]
    public Task AQuickSaveLoadsBackToWhereItWasTaken() => UiThread.RunAsync(() =>
    {
        var (player, core) = Open("moving.gb");
        Assert.False(player.HasSavedState);
        Assert.False(player.LoadStateCommand.CanExecute(null));

        Run(core, 10);
        var atSave = core.VideoBuffer.ToArray();
        player.SaveStateCommand.Execute(null);
        Assert.True(player.HasSavedState);
        Assert.Equal("State saved", player.StateMessage);

        Run(core, 5);
        Assert.NotEqual(atSave, core.VideoBuffer.ToArray());
        player.LoadStateCommand.Execute(null);

        Assert.Equal("State loaded", player.StateMessage);
        Assert.Equal(atSave, core.VideoBuffer.ToArray());
    });

    [Fact]
    public Task TheSlotOutlivesThePlayer() => UiThread.RunAsync(() =>
    {
        var (first, core) = Open("moving.gb");
        Run(core, 10);
        var atSave = core.VideoBuffer.ToArray();
        first.SaveStateCommand.Execute(null);

        var (again, fresh) = Open("moving.gb");
        Assert.True(again.HasSavedState);
        again.LoadStateCommand.Execute(null);

        Assert.Equal(atSave, fresh.VideoBuffer.ToArray());
        Assert.True(File.Exists(Path.Combine(_folder, "moving.state")));
    });

    [Fact]
    public Task AStateThatDoesNotFitTheGameIsReportedAndLeftAlone() => UiThread.RunAsync(() =>
    {
        var (other, otherCore) = Open("moving.gb", marker: 1);
        Run(otherCore, 10);
        other.SaveStateCommand.Execute(null);

        // Same file name, another ROM: a renamed or patched game.
        var (player, core) = Open("moving.gb");
        Run(core, 3);
        var before = core.SaveState();
        player.LoadStateCommand.Execute(null);

        Assert.Equal("The saved state does not fit this game", player.StateMessage);
        Assert.Equal(before, core.SaveState());
    });
}
