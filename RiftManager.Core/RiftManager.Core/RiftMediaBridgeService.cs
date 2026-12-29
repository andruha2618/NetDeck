using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace RiftManager.Core;

public sealed class RiftMediaBridgeService
{
	private sealed class ByteProgress(Action<long> callback) : IProgress<long>
	{
		public void Report(long value)
		{
			callback(value);
		}
	}

	private const string BundleId = "com.riftlauncher.photosbridge";

	private static readonly HashSet<string> Photos = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".heic", ".heif", ".png", ".gif", ".tif", ".tiff", ".dng" };

	private static readonly HashSet<string> Videos = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".mov", ".mp4", ".m4v", ".3gp" };

	public Task ImportAsync(string udid, IReadOnlyList<string> paths, IProgress<MediaImportProgress>? progress, CancellationToken ct)
	{
		return Task.Run(async () =>
		{
			if (paths.Count == 0)
			{
				throw new IOException("Выберите фото или видео для импорта.");
			}
			FileInfo[] files = paths.Select((string path) => new FileInfo(path)).ToArray();
			FileInfo[] array = files;
			foreach (FileInfo file in array)
			{
				if (!file.Exists)
				{
					throw new FileNotFoundException("Файл для импорта не найден.", file.FullName);
				}
				if (!Photos.Contains(file.Extension) && !Videos.Contains(file.Extension))
				{
					throw new IOException("Тип файла «" + file.Name + "» не поддерживается Rift Media.");
				}
			}
			string jobId = Guid.NewGuid().ToString("D");
			string temp = Path.Combine(Path.GetTempPath(), "rift-media-" + jobId);
			Directory.CreateDirectory(temp);
			try
			{
				progress?.Report(new MediaImportProgress("Ожидание Rift Media на iPhone…", 0L, 0L, 0, files.Length));
				using AfcClient device = OpenBridge(udid);
				bool ready = false;
				for (int attempt = 0; attempt < 20; attempt++)
				{
					ct.ThrowIfCancellationRequested();
					byte[] data = TryRead(device, "RiftBridge/ready.json", temp, ct);
					if (data != null && IsReady(data))
					{
						ready = true;
						break;
					}
					await Task.Delay(1000, ct);
				}
				if (!ready)
				{
					throw new IOException("Rift Media не готов. Установите и откройте его на iPhone, разрешите доступ к Фото и повторите импорт.");
				}
				string presenceId = Guid.NewGuid().ToString("D");
				string presence = Path.Combine(temp, "heartbeat.json");
				File.WriteAllText(presence, JsonSerializer.Serialize(new Dictionary<string, object>
				{
					["protocol"] = 1,
					["source"] = "rift-launcher",
					["heartbeat"] = (double)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0
				}));
				device.CreateFolder("RiftBridge/Presence/" + presenceId);
				device.UploadStaged(presence, "RiftBridge/Presence/" + presenceId + "/heartbeat.json", null, ct);
				string job = Path.Combine(temp, jobId);
				string payload = Path.Combine(job, "payload");
				Directory.CreateDirectory(payload);
				List<object> entries = new List<object>();
				long total = files.Sum((FileInfo fileInfo) => fileInfo.Length);
				long staged = 0L;
				for (int attempt = 0; attempt < files.Length; attempt++)
				{
					ct.ThrowIfCancellationRequested();
					FileInfo file2 = files[attempt];
					string remoteName = $"{attempt:0000}{file2.Extension.ToLowerInvariant()}";
					await using (FileStream input = file2.OpenRead())
					{
						await using FileStream output = File.Create(Path.Combine(payload, remoteName));
						await input.CopyToAsync(output, ct);
					}
					entries.Add(new
					{
						path = "payload/" + remoteName,
						name = file2.Name,
						kind = (Videos.Contains(file2.Extension) ? "video" : "photo")
					});
					staged += file2.Length;
					progress?.Report(new MediaImportProgress($"Подготовка {attempt + 1} из {files.Length}: {file2.Name}", staged, total, attempt, files.Length));
				}
				File.WriteAllText(Path.Combine(job, "manifest.json"), JsonSerializer.Serialize(new
				{
					protocol = 1,
					jobID = jobId,
					files = entries
				}));
				progress?.Report(new MediaImportProgress("Передача в Rift Media…", 0L, total, 0, files.Length));
				device.UploadDirectoryStaged(job, "RiftBridge/Incoming/" + jobId, new ByteProgress((long bytes) =>
				{
					progress?.Report(new MediaImportProgress("Передача в Rift Media…", bytes, total, 0, files.Length));
				}), ct);
				for (int attempt = 0; attempt < 600; attempt++)
				{
					ct.ThrowIfCancellationRequested();
					byte[] status = TryRead(device, "RiftBridge/Incoming/" + jobId + "/status.json", temp, ct);
					if (status != null)
					{
						using JsonDocument json = JsonDocument.Parse(status);
						JsonElement root = json.RootElement;
						string state = (root.TryGetProperty("state", out var stateValue) ? stateValue.GetString() : null);
						int done = ((root.TryGetProperty("completed", out var doneValue) && doneValue.TryGetInt32(out var count)) ? count : 0);
						progress?.Report(new MediaImportProgress($"Добавление в Фото: {done} из {files.Length}", total, total, done, files.Length));
						if (state == "success")
						{
							return;
						}
						JsonElement message;
						if (state == "failure")
						{
							throw new IOException(root.TryGetProperty("message", out message) ? (message.GetString() ?? "Rift Media не завершил импорт.") : "Rift Media не завершил импорт.");
						}
					}
					await Task.Delay(1000, ct);
				}
				throw new IOException("Rift Media не подтвердил импорт за 10 минут. Проверьте приложение на iPhone.");
			}
			finally
			{
				try
				{
					Directory.Delete(temp, recursive: true);
				}
				catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
				{
				}
			}
		}, ct);
	}

	private static AfcClient OpenBridge(string udid)
	{
		try
		{
			return new AfcClient(udid, "com.riftlauncher.photosbridge");
		}
		catch (IOException innerException)
		{
			throw new IOException("Не удалось открыть Rift Media на iPhone. Установите приложение, разблокируйте iPhone и подтвердите доверие к компьютеру.", innerException);
		}
	}

	private static bool IsReady(byte[] data)
	{
		bool flag;
		try
		{
			using JsonDocument json = JsonDocument.Parse(data);
			JsonElement root = json.RootElement;
			int @int = root.GetProperty("protocol").GetInt32();
			string text = root.GetProperty("authorization").GetString();
			flag = ((text == "authorized" || text == "limited") ? true : false);
			bool authorized = flag;
			double heartbeat = root.GetProperty("heartbeat").GetDouble();
			flag = ((@int == 1) & authorized) && root.GetProperty("ready").GetBoolean() && Math.Abs((double)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0 - heartbeat) < 12.0;
		}
		catch (Exception ex) when (((ex is JsonException || ex is KeyNotFoundException || ex is InvalidOperationException) ? 1 : 0) != 0)
		{
			flag = false;
		}
		return flag;
	}

	private static byte[]? TryRead(AfcClient device, string remote, string temp, CancellationToken ct)
	{
		string path = Path.Combine(temp, Guid.NewGuid().ToString("N") + ".json");
		try
		{
			device.Download(remote, path, null, ct);
			return File.ReadAllBytes(path);
		}
		catch (IOException)
		{
			return null;
		}
		finally
		{
			if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
	}
}
