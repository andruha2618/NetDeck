using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace RiftManager.Core;

public static class StoreArtworkCatalog
{
    public static async Task<IReadOnlyDictionary<long, string>> LookupAsync(HttpClient client, IReadOnlyList<long> ids, string country, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (country.Length != 2 || !country.All(char.IsAsciiLetter)) throw new ArgumentException("Invalid catalog country.");
        if (ids.Count > 50 || ids.Any(id => id <= 0)) throw new ArgumentException("Invalid catalog IDs.");
        var found = new Dictionary<long, string>();
        foreach (string catalog in new[] { country.ToLowerInvariant(), "us" }.Distinct())
        {
            var pending = ids.Distinct().Where(id => !found.ContainsKey(id)).ToArray();
            if (pending.Length == 0) break;
            string url = "https://itunes.apple.com/lookup?id=" + string.Join(',', pending) + "&country=" + catalog;
            using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            var bytes = new byte[(2 << 20) + 1];
            int length = await stream.ReadAtLeastAsync(bytes, bytes.Length, throwOnEndOfStream: false, cancellationToken: ct);
            if (length == bytes.Length) throw new IOException("Catalog reply exceeds limit.");
            using var data = JsonDocument.Parse(bytes.AsMemory(0, length));
            if (!data.RootElement.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array)
                throw new JsonException("Invalid catalog reply.");
            foreach (var item in results.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty("trackId", out var id) || id.ValueKind != JsonValueKind.Number || !id.TryGetInt64(out long value) || !pending.Contains(value)) continue;
                string? artwork = ImageQuality.ArtworkUrl(item);
                if (artwork != null) found.TryAdd(value,artwork);
            }
        }
        return found;
    }
}
