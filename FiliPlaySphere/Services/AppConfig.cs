using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FiliPlaySphere.Services;

/// <summary>
/// Persisted application configuration (config.json in the per-user app-data
/// folder). Controls which optional content loads at startup. All IO is
/// fail-soft so platforms without a writable filesystem (browser) fall back
/// to defaults.
/// </summary>
public sealed class AppConfig
{
    /// <summary>Load the fictional demo universe (FiliPlaySphere.DemoContent) at startup.</summary>
    public bool LoadDemoContent { get; set; } = true;

    /// <summary>
    /// Contact signed-in store accounts at launch to refresh their libraries.
    /// Off by default: nothing reaches out to a store account unless asked.
    /// </summary>
    public bool AutoSyncStoresOnLaunch { get; set; }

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

    public static string ConfigDirectory
    {
        get
        {
            try
            {
                var appData = Environment.GetFolderPath(
                    Environment.SpecialFolder.ApplicationData,
                    Environment.SpecialFolderOption.Create);
                return Path.Combine(appData, "FiliPlaySphere");
            }
            catch
            {
                return "FiliPlaySphere";
            }
        }
    }

    private static string ConfigPath => Path.Combine(ConfigDirectory, "config.json");

    public static AppConfig Load()
    {
        try
        {
            if (File.Exists(ConfigPath))
            {
                var json = File.ReadAllText(ConfigPath);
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

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(ConfigDirectory);
            var json = JsonSerializer.Serialize(this, AppConfigJsonContext.Default.AppConfig);
            File.WriteAllText(ConfigPath, json);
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
