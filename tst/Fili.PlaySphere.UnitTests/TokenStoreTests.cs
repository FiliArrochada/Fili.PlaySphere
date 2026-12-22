using System.Text;
using Fili.PlaySphere.Stores;
using Xunit;

namespace Fili.PlaySphere.UnitTests;

/// <summary>Saved store sign-ins: encrypted for the user where the platform allows, never lost on upgrade.</summary>
public sealed class TokenStoreTests : IDisposable
{
    private const string Secret = "access-token-that-must-not-show";
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "playsphere-tokens-" + Guid.NewGuid().ToString("N"));

    public TokenStoreTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { }
    }

    private static StoreSession Session() => new()
    {
        AccessToken = Secret, RefreshToken = "refresh", AccountName = "Player One",
        ExpiresAt = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc),
    };

    /// <summary>A reversible stand-in for an OS protector, so the store's own logic runs anywhere.</summary>
    private sealed class XorProtector : ISessionProtector
    {
        public byte[] Protect(byte[] data) => data.Select(b => (byte)(b ^ 0x5A)).Prepend((byte)0xEE).ToArray();

        public byte[] Unprotect(byte[] data) =>
            data.Length > 0 && data[0] == 0xEE ? data.Skip(1).Select(b => (byte)(b ^ 0x5A)).ToArray()
                : throw new InvalidDataException("not ours");
    }

    [Fact]
    public void AProtectedStoreWritesNoReadableTokenAndReadsItBack()
    {
        new TokenStore(_dir, new XorProtector()).Set("gog", Session());

        var file = Path.Combine(_dir, "store-sessions.dat");
        Assert.True(File.Exists(file));
        Assert.DoesNotContain(Secret, Encoding.UTF8.GetString(File.ReadAllBytes(file)));
        Assert.False(File.Exists(Path.Combine(_dir, "store-sessions.json")));

        var loaded = new TokenStore(_dir, new XorProtector()).Get("gog");
        Assert.Equal(Secret, loaded.AccessToken);
        Assert.Equal("Player One", loaded.AccountName);
    }

    [Fact]
    public void AnOlderPlainFileIsTakenOverEncryptedAndRemoved()
    {
        new TokenStore(_dir, protector: null).Set("epic", Session());
        Assert.True(File.Exists(Path.Combine(_dir, "store-sessions.json")));

        var upgraded = new TokenStore(_dir, new XorProtector());

        Assert.Equal(Secret, upgraded.Get("epic").AccessToken);
        Assert.False(File.Exists(Path.Combine(_dir, "store-sessions.json")));
        Assert.DoesNotContain(Secret, Encoding.UTF8.GetString(File.ReadAllBytes(Path.Combine(_dir, "store-sessions.dat"))));
        Assert.Equal(Secret, new TokenStore(_dir, new XorProtector()).Get("epic").AccessToken);
    }

    [Fact]
    public void AFileThatWillNotDecryptStartsEmptyInsteadOfFailing()
    {
        File.WriteAllBytes(Path.Combine(_dir, "store-sessions.dat"), new byte[] { 1, 2, 3 });

        var store = new TokenStore(_dir, new XorProtector());

        Assert.False(store.Get("gog").HasToken);
        store.Set("gog", Session());
        Assert.Equal(Secret, new TokenStore(_dir, new XorProtector()).Get("gog").AccessToken);
    }

    [Fact]
    public void ClearingASessionRemovesItFromTheFile()
    {
        var store = new TokenStore(_dir, new XorProtector());
        store.Set("gog", Session());
        store.Set("epic", Session());
        store.Clear("gog");

        var loaded = new TokenStore(_dir, new XorProtector());
        Assert.False(loaded.Get("gog").HasToken);
        Assert.True(loaded.Get("epic").HasToken);
    }

    [Fact]
    public void OnWindowsDpapiEncryptsForThisUser()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "DPAPI is Windows only");

        Assert.Equal("DpapiSessionProtector", SessionProtector.ForThisPlatform()?.GetType().Name);
        new TokenStore(_dir, SessionProtector.ForThisPlatform()).Set("gog", Session());

        Assert.DoesNotContain(Secret, Encoding.UTF8.GetString(File.ReadAllBytes(Path.Combine(_dir, "store-sessions.dat"))));
        Assert.Equal(Secret, new TokenStore(_dir, SessionProtector.ForThisPlatform()).Get("gog").AccessToken);
    }
}
