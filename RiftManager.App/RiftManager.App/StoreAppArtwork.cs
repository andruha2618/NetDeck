using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace RiftManager.App;

internal static class StoreAppArtwork
{
	private static readonly HttpClient Client = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(15.0)
	};

	private static readonly ConcurrentDictionary<long, BitmapSource> Cache = new ConcurrentDictionary<long, BitmapSource>();

	public static async Task LoadAsync(IReadOnlyList<StoreAppTile> tiles, Action<StoreAppTile, BitmapSource> publish, CancellationToken ct)
	{
		try
		{
			List<StoreAppTile> missing = new List<StoreAppTile>();
			foreach (StoreAppTile tile in tiles)
			{
				if (tile.Icon == null)
				{
					if (Cache.TryGetValue(tile.AdamId, out var icon))
					{
						publish(tile, icon);
					}
					else
					{
						missing.Add(tile);
					}
				}
			}
			StoreAppTile[] direct = missing.Where((StoreAppTile storeAppTile) => !string.IsNullOrWhiteSpace(storeAppTile.App.ArtworkUrl)).ToArray();
			await Parallel.ForEachAsync(direct, new ParallelOptions
			{
				MaxDegreeOfParallelism = 4,
				CancellationToken = ct
			}, async (StoreAppTile storeAppTile, CancellationToken token) =>
			{
				await FetchAsync(storeAppTile, storeAppTile.App.ArtworkUrl, publish, token);
			});
			await Parallel.ForEachAsync((from storeAppTile in missing.Except(direct)
				where storeAppTile.AdamId > 0
				select storeAppTile).ToArray().Chunk(50), new ParallelOptions
			{
				MaxDegreeOfParallelism = 3,
				CancellationToken = ct
			}, async (StoreAppTile[] batch, CancellationToken token) =>
			{
				string ids = string.Join(',', batch.Select((StoreAppTile storeAppTile) => storeAppTile.AdamId));
				try
				{
					using HttpResponseMessage response = await Client.GetAsync("https://itunes.apple.com/lookup?id=" + ids + "&country=ru", token);
					if (!response.IsSuccessStatusCode)
					{
						return;
					}
					await using Stream stream = await response.Content.ReadAsStreamAsync(token);
					using (JsonDocument json = await JsonDocument.ParseAsync(stream, default, token))
					{
						if (!json.RootElement.TryGetProperty("results", out var results))
						{
							goto end_IL_0210;
						}
						Dictionary<long, string> artwork = new Dictionary<long, string>();
						foreach (JsonElement item in results.EnumerateArray())
						{
							if (item.TryGetProperty("trackId", out var id) && id.TryGetInt64(out var number) && item.TryGetProperty("artworkUrl100", out var url))
							{
								string value = url.GetString();
								if (value != null && value.Length > 0)
								{
									artwork[number] = value;
								}
							}
						}
						foreach (StoreAppTile tile2 in batch)
						{
							if (artwork.TryGetValue(tile2.AdamId, out var url2))
							{
								await FetchAsync(tile2, url2, publish, token);
							}
						}
						goto end_IL_018b;
						end_IL_0210:;
					}
					return;
					end_IL_018b:;
				}
				catch (Exception ex2) when (((ex2 is HttpRequestException || ex2 is JsonException || ex2 is TaskCanceledException || ex2 is OperationCanceledException) ? 1 : 0) != 0)
				{
				}
			});
		}
		catch (OperationCanceledException)
		{
		}
	}

	private static async Task FetchAsync(StoreAppTile tile, string url, Action<StoreAppTile, BitmapSource> publish, CancellationToken ct)
	{
		if (!Uri.TryCreate(url, UriKind.Absolute, out Uri uri) || uri.Scheme != Uri.UriSchemeHttps)
		{
			return;
		}
		try
		{
			using HttpResponseMessage response = await Client.GetAsync(uri, ct);
			if (!response.IsSuccessStatusCode)
			{
				return;
			}
			long? contentLength = response.Content.Headers.ContentLength;
			if (contentLength.HasValue && contentLength.GetValueOrDefault() > 2000000)
			{
				return;
			}
			byte[] bytes = await response.Content.ReadAsByteArrayAsync(ct);
			if (bytes.Length == 0 || bytes.Length > 2000000)
			{
				return;
			}
			using MemoryStream stream = new MemoryStream(bytes);
			BitmapImage image = new BitmapImage();
			image.BeginInit();
			image.CacheOption = BitmapCacheOption.OnLoad;
			image.StreamSource = stream;
			image.EndInit();
			image.Freeze();
			Cache[tile.AdamId] = image;
			publish(tile, image);
		}
		catch (Exception ex) when (((ex is HttpRequestException || ex is NotSupportedException || ex is IOException || ex is TaskCanceledException || ex is OperationCanceledException || ex is FileFormatException) ? 1 : 0) != 0)
		{
		}
	}
}
