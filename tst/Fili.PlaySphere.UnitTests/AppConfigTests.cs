using Fili.PlaySphere.Services;
using Xunit;

namespace Fili.PlaySphere.UnitTests;

/// <summary>config.json: what is saved comes back, and anything unreadable falls back to defaults.</summary>
public sealed class AppConfigTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "playsphere-config-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { }
    }

    [Fact]
    public void ANewConfigKeepsStoreAccountsOutAndArtworkOn()
    {
        var config = new AppConfig();
        Assert.False(config.AutoSyncStoresOnLaunch);
        Assert.True(config.DownloadCoverArt);
        Assert.Empty(config.GogOfflineFolders);
    }

    [Fact]
    public void WhatIsSavedIsWhatLoads()
    {
        var saved = new AppConfig { AutoSyncStoresOnLaunch = true, DownloadCoverArt = false, LoadDemoContent = false };
        saved.GogOfflineFolders.Add("D:/GOG");
        saved.EpicOfflineFolders.Add("E:/Epic");
        saved.Save(_dir);

        var loaded = AppConfig.Load(_dir);

        Assert.True(loaded.AutoSyncStoresOnLaunch);
        Assert.False(loaded.DownloadCoverArt);
        Assert.False(loaded.LoadDemoContent);
        Assert.Equal(new[] { "D:/GOG" }, loaded.GogOfflineFolders);
        Assert.Equal(new[] { "E:/Epic" }, loaded.EpicOfflineFolders);
    }

    [Fact]
    public void AMissingOrCorruptFileGivesTheDefaults()
    {
        Assert.True(AppConfig.Load(_dir).DownloadCoverArt);

        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "config.json"), "{ not json");
        var loaded = AppConfig.Load(_dir);

        Assert.True(loaded.DownloadCoverArt);
        Assert.False(loaded.AutoSyncStoresOnLaunch);
    }

    [Fact]
    public void OfflineFoldersAreKeptPerStore()
    {
        var config = new AppConfig();
        config.OfflineFoldersFor("gog").Add("G");
        config.OfflineFoldersFor("epic").Add("E");
        config.OfflineFoldersFor("steam").Add("ignored");

        Assert.Equal(new[] { "G" }, config.GogOfflineFolders);
        Assert.Equal(new[] { "E" }, config.EpicOfflineFolders);
        Assert.Empty(config.OfflineFoldersFor("steam"));
    }
}
