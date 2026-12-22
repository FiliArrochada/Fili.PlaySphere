using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;

namespace Fili.PlaySphere.Stores;

/// <summary>A game's play time as PlaySphere measured it: whole minutes, and when it last ran.</summary>
public sealed record PlayRecord(int Minutes, DateTime? LastPlayed);

/// <summary>
/// The play time of every game PlaySphere started, by library id (<c>gog:1207659234</c>), in
/// <c>playtime.json</c> in the app-data folder. The app and a <c>--launch</c> run from a streaming
/// host both add to it, so each change is read, added and written under an exclusive lock.
/// </summary>
public sealed class PlayTimeStore
{
    private readonly string _path;

    /// <param name="folder">The folder holding <c>playtime.json</c>; the app-data folder when null.</param>
    public PlayTimeStore(string? folder = null) =>
        _path = Path.Combine(folder ?? TokenStore.DefaultDirectory(), "playtime.json");

    /// <summary>What was recorded for a game; null when it never ran from PlaySphere.</summary>
    public PlayRecord? Get(string gameId) => Read().GetValueOrDefault(gameId);

    /// <summary>Every recorded game.</summary>
    public IReadOnlyDictionary<string, PlayRecord> All() => Read();

    /// <summary>
    /// Adds a session: its length, rounded to the nearest minute, and its end as the last time
    /// played. Returns the game's new record. A file that cannot be written leaves the record
    /// unsaved but still returned, so the session shows until the app closes.
    /// </summary>
    public PlayRecord Add(string gameId, PlaySession session)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                using var file = new FileStream(_path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                var records = Parse(file);
                var before = records.GetValueOrDefault(gameId) ?? new PlayRecord(0, null);
                var minutes = before.Minutes + Minutes(session);
                var last = before.LastPlayed is { } earlier && earlier > session.Ended ? earlier : session.Ended;
                var record = new PlayRecord(minutes, last);
                records[gameId] = record;
                file.SetLength(0);
                JsonSerializer.Serialize(file, records, PlayTimeJson.Default.DictionaryStringPlayRecord);
                return record;
            }
            catch (IOException) when (attempt < 20)
            {
                // The other process holds the file for a moment.
                Thread.Sleep(50);
            }
            catch (Exception)
            {
                var before = Get(gameId) ?? new PlayRecord(0, null);
                return new PlayRecord(before.Minutes + Minutes(session), session.Ended);
            }
        }
    }

    private static int Minutes(PlaySession session) =>
        (int)Math.Round(session.Length.TotalMinutes, MidpointRounding.AwayFromZero);

    private Dictionary<string, PlayRecord> Read()
    {
        try
        {
            using var file = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            return Parse(file);
        }
        catch (Exception)
        {
            return new Dictionary<string, PlayRecord>();
        }
    }

    private static Dictionary<string, PlayRecord> Parse(Stream file)
    {
        if (file.Length == 0)
            return new Dictionary<string, PlayRecord>();
        try
        {
            return JsonSerializer.Deserialize(file, PlayTimeJson.Default.DictionaryStringPlayRecord) ?? new Dictionary<string, PlayRecord>();
        }
        catch (JsonException)
        {
            // A damaged file starts over rather than stopping every launch.
            return new Dictionary<string, PlayRecord>();
        }
    }
}

[JsonSerializable(typeof(Dictionary<string, PlayRecord>))]
[JsonSourceGenerationOptions(WriteIndented = true)]
internal sealed partial class PlayTimeJson : JsonSerializerContext;
