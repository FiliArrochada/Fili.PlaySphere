using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PlayFiliSphere.Services;

/// <summary>
/// Persisted application configuration (config.json in the per-user app-data
/// folder). Controls which optional content loads at startup. All IO is
/// fail-soft so platforms without a writable filesystem (browser) fall back
/// to defaults.
/// </summary>
public sealed class AppConfig
{
    /// <summary>Load the fictional demo universe (PlayFiliSphere.DemoContent) at startup.</summary>
    public bool LoadDemoContent { get; set; } = true;

    public static string ConfigDirectory
    {
        get
        {
            try
            {
                var appData = Environment.GetFolderPath(
                    Environment.SpecialFolder.ApplicationData,
                    Environment.SpecialFolderOption.Create);
                return Path.Combine(appData, "PlayFiliSphere");
            }
            catch
            {
                return "PlayFiliSphere";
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
