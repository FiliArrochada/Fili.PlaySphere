using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Fili.PlaySphere.Models;
using GogNet.Api;
using GogNet.Client;
using Refit;

namespace Fili.PlaySphere.Services;

/// <summary>
/// Resolves the store artwork a backend reported for a game (Heroic's art_square
/// equivalent) into an image the cards can show. Downloads are anonymous — a public
/// store CDN or a metadata URL, never an account endpoint — cached on disk next to
/// config.json, and gated on <see cref="AppConfig.DownloadCoverArt"/>. Local files
/// (artwork inside an install folder) load whatever that setting says.
/// Every failure is soft: the game simply keeps its generated placeholder art.
/// </summary>
public sealed class CoverImageService
{
    private const int DecodeWidth = 360;

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };

    /// <summary>
    /// GOG API clients from the GogNet SDK, built lazily so nothing is created for users
    /// with no GOG games. They share one HttpClient pointed at api.gog.com.
    /// </summary>
    private static readonly Lazy<HttpClient> GogHttp = new(GogRefitSettings.CreateHttpClient);

    private static readonly Lazy<IGamesApi> GogGames =
        new(() => RestService.For<IGamesApi>(GogHttp.Value, GogRefitSettings.Create()));

    private static readonly Lazy<IProductsApi> GogProducts =
        new(() => RestService.For<IProductsApi>(GogHttp.Value, GogRefitSettings.Create()));

    private readonly AppConfig _config;
    private readonly Dictionary<string, Task<IImage?>> _inFlight = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim _gate = new(4);

    public CoverImageService(AppConfig config) => _config = config;

    private static string CacheDirectory => Path.Combine(AppConfig.ConfigDirectory, "covers");

    /// <summary>
    /// Fills artwork for everything in <paramref name="games"/> and keeps doing it as
    /// the collection changes, so imports and store refreshes pick art up on their own.
    /// </summary>
    public void Watch(ObservableCollection<StoreGame> games)
    {
        Load(games);
        games.CollectionChanged += (_, e) =>
        {
            if (e.NewItems != null)
                Load(e.NewItems.OfType<StoreGame>());
        };
    }

    public void Load(IEnumerable<StoreGame> games)
    {
        foreach (var game in games.ToList())
            _ = LoadAsync(game);
    }

    public async Task LoadAsync(StoreGame game)
    {
        if (game.CoverImage != null || string.IsNullOrWhiteSpace(game.CoverImageUrl))
            return;

        var image = await ResolveAsync(game.CoverImageUrl);
        if (image == null)
            return;

        if (Dispatcher.UIThread.CheckAccess())
            game.CoverImage = image;
        else
            await Dispatcher.UIThread.InvokeAsync(() => game.CoverImage = image);
    }

    /// <summary>A game's store artwork as a PNG, or null when it has none (or it may not be downloaded).</summary>
    public async Task<byte[]?> GetPngAsync(StoreGame game)
    {
        if (string.IsNullOrWhiteSpace(game.CoverImageUrl) ||
            await ResolveAsync(game.CoverImageUrl) is not Bitmap bitmap)
            return null;
        using var stream = new MemoryStream();
        bitmap.Save(stream, PngBitmapEncoderOptions.Default);
        return stream.ToArray();
    }

    private Task<IImage?> ResolveAsync(string source)
    {
        lock (_inFlight)
        {
            if (_inFlight.TryGetValue(source, out var existing))
                return existing;

            var task = Task.Run(() => LoadCoreAsync(source));
            _inFlight[source] = task;
            return task;
        }
    }

    private async Task<IImage?> LoadCoreAsync(string source)
    {
        await _gate.WaitAsync();
        try
        {
            if (source.StartsWith("gog:", StringComparison.OrdinalIgnoreCase))
            {
                if (!_config.DownloadCoverArt)
                    return null;
                var resolved = await ResolveGogArtAsync(source["gog:".Length..]);
                if (resolved == null)
                    return null;
                source = resolved;
            }

            if (!source.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                return Decode(source);

            if (!_config.DownloadCoverArt)
                return null;

            var cached = Path.Combine(CacheDirectory, CacheName(source));
            if (File.Exists(cached))
                return Decode(cached);

            var bytes = await Http.GetByteArrayAsync(source);
            try
            {
                Directory.CreateDirectory(CacheDirectory);
                File.WriteAllBytes(cached, bytes);
            }
            catch
            {
                // No writable cache (browser head): decode from memory anyway.
            }

            using var stream = new MemoryStream(bytes);
            return Bitmap.DecodeToWidth(stream, DecodeWidth);
        }
        catch
        {
            // 404, offline, CORS, undecodable payload: keep the placeholder.
            return null;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// Turns a "gog:&lt;productId&gt;" token into a real artwork URL through the GogNet SDK:
    /// the v2 games endpoint carries portrait box art, and the older v1 product endpoint is
    /// the fallback for products that only have a Galaxy tile logo. GOG installs ship just an
    /// icon on disk, so this is the only way to get a cover for them. Both endpoints are
    /// anonymous — no token, no account.
    /// </summary>
    private async Task<string?> ResolveGogArtAsync(string productId)
    {
        try
        {
            var boxArt = (await GogGames.Value.GetGameAsync(productId)).BoxArtUrl;
            if (!string.IsNullOrWhiteSpace(boxArt))
                return boxArt;
        }
        catch
        {
            // Unknown id, network refusal, shape change: fall through to v1.
        }

        try
        {
            return (await GogProducts.Value.GetProductAsync(productId, expand: "images")).TileLogoUrl;
        }
        catch
        {
            return null;
        }
    }

    private static IImage? Decode(string path)
    {
        try
        {
            if (!File.Exists(path))
                return null;
            using var stream = File.OpenRead(path);
            return Bitmap.DecodeToWidth(stream, DecodeWidth);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Stable cache file name for a URL (the URL itself is not path-safe).</summary>
    private static string CacheName(string url)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(url));
        return Convert.ToHexString(hash, 0, 10) + ".img";
    }
}
