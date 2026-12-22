using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Fili.PlaySphere.Services;

/// <summary>
/// Persisted application configuration (config.json in the per-user app-data
/// folder). Controls which optional content loads at startup. All IO is
/// fail-soft so platforms without a writable filesystem (browser) fall back
/// to defaults.
/// </summary>
public sealed class AppConfig
{
    /// <summary>
    /// Load the fictional demo universe (Fili.PlaySphere.DemoContent) at startup.
    /// Only honoured in Debug_DataTest builds (see <see cref="IsDataTest"/>): Debug
    /// and Release never load demo content, whatever this says.
    /// </summary>
    public bool LoadDemoContent { get; set; } = true;

    /// <summary>
    /// Contact signed-in store accounts at launch to refresh their libraries.
    /// Off by default: nothing reaches out to a store account unless asked.
    /// </summary>
    public bool AutoSyncStoresOnLaunch { get; set; }

    /// <summary>
    /// Download store artwork for real store games (public CDN / metadata URLs,
    /// never an account endpoint), cached under the app-data folder. Artwork that
    /// already sits in a game folder is used regardless of this flag.
    /// </summary>
    public bool DownloadCoverArt { get; set; } = true;

    /// <summary>
    /// The UI language as an ISO 639-2 code (<c>eng</c>), chosen in Settings; null follows the
    /// operating system's language.
    /// </summary>
    public string? Language { get; set; }

    /// <summary>
    /// The port of Sunshine's web UI on this machine, when its base port was changed: one above it.
    /// </summary>
    public int SunshinePort { get; set; } = 47990;

    /// <summary>Folders scanned for offline GOG installs.</summary>
    public List<string> GogOfflineFolders { get; set; } = new();

    /// <summary>Folders scanned for offline Epic installs.</summary>
    public List<string> EpicOfflineFolders { get; set; } = new();

    public List<string> OfflineFoldersFor(string storeId) => storeId switch
    {
        "gog" => GogOfflineFolders,
        "epic" => EpicOfflineFolders,
        _ => new List<string>()
    };

    /// <summary>
    /// Name of the app-data folder holding config.json, battery saves and store
    /// sessions. The Debug_DataTest configuration uses a separate folder so
    /// throwaway test data never touches a normal Debug/Release install's state
    /// (kept in sync with <c>TokenStore</c>, which cannot reference this project).
    /// </summary>
    public const string AppDataFolderName =
#if DATATEST
        "FiliPlaySphere.DataTest";
#else
        "FiliPlaySphere";
#endif

    /// <summary>True in Debug_DataTest builds: isolated app-data, safe to wipe.</summary>
    public static bool IsDataTest =>
#if DATATEST
        true;
#else
        false;
#endif

    public static string ConfigDirectory
    {
        get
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
    }

    public static AppConfig Load() => Load(ConfigDirectory);

    /// <summary>Reads config.json from <paramref name="directory"/>; defaults when it is missing or unreadable.</summary>
    public static AppConfig Load(string directory)
    {
        try
        {
            var path = Path.Combine(directory, "config.json");
            if (File.Exists(path))
            {
                var json = File.ReadAllText(path);
                return JsonSerializer.Deserialize(json, AppConfigJsonContext.Default.AppConfig)
                       ?? new AppConfig();
            }
        }
        catch
        {
            // Unreadable/corrupt config or no filesystem: use defaults.
        }
        return new AppConfig();
    }

    public void Save() => Save(ConfigDirectory);

    /// <summary>Writes config.json into <paramref name="directory"/>, creating it.</summary>
    public void Save(string directory)
    {
        try
        {
            Directory.CreateDirectory(directory);
            var json = JsonSerializer.Serialize(this, AppConfigJsonContext.Default.AppConfig);
            File.WriteAllText(Path.Combine(directory, "config.json"), json);
        }
        catch
        {
            // No writable filesystem (e.g. browser): setting applies in-memory only.
        }
    }
}

/// <summary>Source-generated serializer context (trim/AOT safe on all heads).</summary>
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(AppConfig))]
internal partial class AppConfigJsonContext : JsonSerializerContext
{
}
