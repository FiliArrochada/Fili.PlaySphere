using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Fili.PlaySphere.Stores;

/// <summary>OAuth tokens for one store.</summary>
public sealed class StoreSession
{
    public string? AccessToken { get; set; }
    public string? RefreshToken { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public string? AccountId { get; set; }
    public string? AccountName { get; set; }

    [JsonIgnore]
    public bool HasToken => !string.IsNullOrEmpty(AccessToken);

    [JsonIgnore]
    public bool IsExpired => ExpiresAt == null || ExpiresAt <= DateTime.UtcNow.AddMinutes(2);
}

/// <summary>
/// Persists store sessions to disk, in the per-user app-data folder.
///
/// <para>
/// With a protector (DPAPI on Windows) the file is <c>store-sessions.dat</c>, encrypted for the
/// signed-in user; a plain <c>store-sessions.json</c> left by an older version is read once,
/// rewritten encrypted and deleted. Without one (macOS, Linux, mobile, until their credential
/// stores are wired) the sessions stay plain JSON, readable by anything running as this user.
/// </para>
/// </summary>
public sealed class TokenStore
{
    private const string PlainFileName = "store-sessions.json";
    private const string ProtectedFileName = "store-sessions.dat";

    private readonly string? _path;
    private readonly string? _legacyPlainPath;
    private readonly ISessionProtector? _protector;
    private readonly Dictionary<string, StoreSession> _sessions;

    /// <summary>The sessions in the app-data folder, protected as this platform allows.</summary>
    public TokenStore() : this(DefaultDirectory(), SessionProtector.ForThisPlatform())
    {
    }

    /// <param name="directory">The folder holding the sessions file.</param>
    /// <param name="protector">Encrypts the file; <c>null</c> keeps it plain JSON.</param>
    public TokenStore(string directory, ISessionProtector? protector)
    {
        _protector = protector;
        _path = Path.Combine(directory, protector == null ? PlainFileName : ProtectedFileName);
        _legacyPlainPath = protector == null ? null : Path.Combine(directory, PlainFileName);
        _sessions = Load();
    }

    /// <summary>Where the sessions are kept, for display and tests.</summary>
    public string? FilePath => _path;

    private TokenStore(bool _)
    {
        _path = null; // memory only
        _sessions = new Dictionary<string, StoreSession>();
    }

    /// <summary>
    /// A session store that never touches disk. Used when a backend is
    /// constructed with explicit path overrides so tests and custom setups
    /// can never pick up the real user's saved sessions.
    /// </summary>
    public static TokenStore InMemory() => new(true);

    /// <summary>
    /// App-data folder name; mirrors <c>AppConfig.AppDataFolderName</c> in the UI
    /// project (which this library must not reference) so a Debug_DataTest run
    /// keeps its store sessions apart from a normal Debug/Release install's.
    /// </summary>
    private const string AppDataFolderName =
#if DATATEST
        "FiliPlaySphere.DataTest";
#else
        "FiliPlaySphere";
#endif

    /// <summary>The app-data folder every store file lives in (play time too).</summary>
    internal static string DefaultDirectory()
    {
        try
        {
            var appData = Environment.GetFolderPath(
                Environment.SpecialFolder.ApplicationData,
                Environment.SpecialFolderOption.Create);
            return Path.Combine(appData, AppDataFolderName);
        }
        catch
        {
            return AppDataFolderName;
        }
    }

    public StoreSession Get(string storeId) =>
        _sessions.TryGetValue(storeId, out var session) ? session : new StoreSession();

    public void Set(string storeId, StoreSession session)
    {
        _sessions[storeId] = session;
        Save();
    }

    public void Clear(string storeId)
    {
        if (_sessions.Remove(storeId))
            Save();
    }

    private Dictionary<string, StoreSession> Load()
    {
        if (_path == null)
            return new Dictionary<string, StoreSession>();
        try
        {
            if (File.Exists(_path))
            {
                var bytes = File.ReadAllBytes(_path);
                return Parse(_protector == null ? bytes : _protector.Unprotect(bytes));
            }

            // An older version's plain file: take its sessions, keep them encrypted from now on
            // and remove the plain copy.
            if (_legacyPlainPath != null && File.Exists(_legacyPlainPath))
            {
                var sessions = Parse(File.ReadAllBytes(_legacyPlainPath));
                if (Write(sessions))
                    File.Delete(_legacyPlainPath);
                return sessions;
            }
        }
        catch
        {
            // Corrupt, unreadable or another user's file: start fresh rather than blocking startup.
        }
        return new Dictionary<string, StoreSession>();
    }

    private static Dictionary<string, StoreSession> Parse(byte[] json) =>
        JsonSerializer.Deserialize<Dictionary<string, StoreSession>>(json) ?? new Dictionary<string, StoreSession>();

    private void Save() => Write(_sessions);

    private bool Write(Dictionary<string, StoreSession> sessions)
    {
        if (_path == null)
            return false;
        try
        {
            var directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
            var json = JsonSerializer.SerializeToUtf8Bytes(sessions, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllBytes(_path, _protector == null ? json : _protector.Protect(json));
            return true;
        }
        catch
        {
            // No writable filesystem (browser): session stays in memory only.
            return false;
        }
    }
}
