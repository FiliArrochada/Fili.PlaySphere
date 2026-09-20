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
/// Persists store sessions to disk.
///
/// SECURITY NOTE: tokens are stored as plain JSON in the per-user app-data
/// folder (readable by anything running as this user). Moving them to the OS
/// credential store (DPAPI / Keychain / libsecret) is tracked as follow-up work
/// before this is anything but a prototype.
/// </summary>
public sealed class TokenStore
{
    private readonly string? _path;
    private readonly Dictionary<string, StoreSession> _sessions;

    public TokenStore(string? pathOverride = null)
    {
        _path = pathOverride ?? DefaultPath();
        _sessions = Load();
    }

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

    private static string DefaultPath()
    {
        try
        {
            var appData = Environment.GetFolderPath(
                Environment.SpecialFolder.ApplicationData,
                Environment.SpecialFolderOption.Create);
            return Path.Combine(appData, AppDataFolderName, "store-sessions.json");
        }
        catch
        {
            return "store-sessions.json";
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
                var json = File.ReadAllText(_path);
                return JsonSerializer.Deserialize<Dictionary<string, StoreSession>>(json)
                       ?? new Dictionary<string, StoreSession>();
            }
        }
        catch
        {
            // Corrupt or unreadable: start fresh rather than blocking startup.
        }
        return new Dictionary<string, StoreSession>();
    }

    private void Save()
    {
        if (_path == null)
            return;
        try
        {
            var directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
            File.WriteAllText(_path,
                JsonSerializer.Serialize(_sessions, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // No writable filesystem (browser): session stays in memory only.
        }
    }
}
