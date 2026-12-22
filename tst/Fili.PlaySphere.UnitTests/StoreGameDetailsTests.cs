using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.ViewModels;
using Xunit;

namespace Fili.PlaySphere.UnitTests;

/// <summary>A store game's page states where the game really is.</summary>
public class StoreGameDetailsTests
{
    private static StoreGame G(bool real, string? installPath) => new()
    {
        Id = "g1", Title = "Game", StoreId = "gog", StoreName = "GOG", ReleaseYear = 0, Developer = "",
        Genres = Array.Empty<string>(), Description = "", SizeMb = 1, ColorA = "#000000", ColorB = "#FFFFFF",
        IsReal = real, InstallPath = installPath,
    };

    [Fact]
    public Task TheInstallLocationIsTheGamesOwnFolderOrSaysItIsNotInstalled() => UiThread.RunAsync(() =>
    {
        var services = new AppServices();

        Assert.Equal("D:/Games/Swan", new StoreGameDetailsViewModel(services, G(true, "D:/Games/Swan")).InstallPathText);
        Assert.Equal("Not installed", new StoreGameDetailsViewModel(services, G(true, null)).InstallPathText);
        Assert.Equal("~/Games/Fili.PlaySphere/gog/g1", new StoreGameDetailsViewModel(services, G(false, null)).InstallPathText);
    });
}
