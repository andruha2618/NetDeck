using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using RiftManager.Core;

namespace RiftManager.App;

internal static class StoreAppArtwork
{
    private const int CacheLimit = 256;
    private static readonly HttpClient Client = new(new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(15) };
    private static readonly ConcurrentDictionary<long, BitmapSource> Cache = new();
    private static readonly ConcurrentQueue<long> CacheOrder = new();
    private static readonly ConcurrentDictionary<long, byte> InFlight = new();
    private static readonly SemaphoreSlim FetchSlots = new(4, 4);

    public static async Task LoadAsync(IReadOnlyList<StoreAppTile> tiles, Action<StoreAppTile, BitmapSource> publish, CancellationToken ct, string country = "us")
    {
        try
        {
            var missing = new List<StoreAppTile>();
            foreach (var tile in tiles)
            {
                ct.ThrowIfCancellationRequested();
                if (Cache.TryGetValue(tile.AdamId, out var cached)) PublishBetter(tile, cached, publish);
                else if (tile.Icon is null || tile.Icon.PixelWidth < ImageQuality.IconPixels) missing.Add(tile);
            }
            var direct = missing.Where(tile => !string.IsNullOrEmpty(tile.App.ArtworkUrl)).ToArray();
            await Parallel.ForEachAsync(direct, new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = ct },
                async (tile, token) => await FetchAsync(tile, tile.App.ArtworkUrl!, publish, token));
            foreach (var batch in missing.Except(direct).Where(tile => tile.AdamId > 0).Chunk(50))
            {
                ct.ThrowIfCancellationRequested();
                var artwork = await StoreArtworkCatalog.LookupAsync(Client, batch.Select(tile => tile.AdamId).ToArray(), country, ct);
                await Parallel.ForEachAsync(batch, new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = ct }, async (tile, token) =>
                {
                    if (artwork.TryGetValue(tile.AdamId, out var url)) await FetchAsync(tile, url, publish, token);
                });
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException or IOException or OperationCanceledException) { }
    }
    private static void PublishBetter(StoreAppTile tile, BitmapSource image, Action<StoreAppTile, BitmapSource> publish)
    {
        if (tile.Icon is null || (long)image.PixelWidth * image.PixelHeight > (long)tile.Icon.PixelWidth * tile.Icon.PixelHeight) publish(tile, image);
    }
    private static bool IsArtwork(Uri uri) => uri.Scheme == "https" && uri.UserInfo.Length == 0 && uri.Host.EndsWith(".mzstatic.com", StringComparison.OrdinalIgnoreCase);
    private static async Task FetchAsync(StoreAppTile tile, string original, Action<StoreAppTile, BitmapSource> publish, CancellationToken ct)
    {
        if (!InFlight.TryAdd(tile.AdamId, 0)) return;
        bool entered = false;
        try
        {
            await FetchSlots.WaitAsync(ct); entered = true;
            foreach (string value in new[] { ImageQuality.LargerArtworkUrl(original), original }.Distinct())
            {
                if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || !IsArtwork(uri)) continue;
                using var response = await Client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, ct);
                if (!response.IsSuccessStatusCode || response.Content.Headers.ContentLength > 2 * 1024 * 1024) continue;
                await using var input = await response.Content.ReadAsStreamAsync(ct);
                byte[] bytes = new byte[2 * 1024 * 1024 + 1];
                int length = await input.ReadAtLeastAsync(bytes, bytes.Length, false, ct);
                if (length == 0 || length == bytes.Length) continue;
                var size = ImageQuality.PixelSize(bytes.AsSpan(0, length));
                if (size.Width is <= 0 or > 16384 || size.Height is <= 0 or > 16384) continue;
                using var memory = new MemoryStream(bytes, 0, length, false);
                var image = new BitmapImage(); image.BeginInit(); image.CacheOption = BitmapCacheOption.OnLoad;
                image.DecodePixelWidth = Math.Min(ImageQuality.IconPixels, size.Width); image.StreamSource = memory; image.EndInit(); image.Freeze();
                Cache[tile.AdamId] = image; CacheOrder.Enqueue(tile.AdamId);
                while (Cache.Count > CacheLimit && CacheOrder.TryDequeue(out long id)) Cache.TryRemove(id, out _);
                ct.ThrowIfCancellationRequested(); PublishBetter(tile, image, publish); return;
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or NotSupportedException or IOException or OperationCanceledException or FileFormatException) { }
        finally { InFlight.TryRemove(tile.AdamId, out _); if (entered) FetchSlots.Release(); }
    }
}
