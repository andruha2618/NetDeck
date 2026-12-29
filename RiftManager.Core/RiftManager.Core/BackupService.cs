using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace RiftManager.Core;

public sealed class BackupService(ToolRunner runner)
{
	private static readonly Regex OverallPercent = new Regex("\\bBackup\\s+\\[[#.]+\\]\\s+(?<percent>\\d{1,3})\\s*%", RegexOptions.Compiled);

	private static readonly Regex RestorePercent = new Regex("\\bRestore\\s+\\[[#.]+\\]\\s+(?<percent>\\d{1,3})\\s*%", RegexOptions.Compiled);

	private static readonly string[] BackupNextFiles = new string[8] { "idevicebackup2.exe", "libimobiledevice-1.0.dll", "libplist-2.0.dll", "libusbmuxd-2.0.dll", "libimobiledevice-glue-1.0.dll", "libtatsu.dll", "libcrypto-3-x64.dll", "libssl-3-x64.dll" };

	public static string DefaultDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal), "Rift Manager", "Backups");

	private static string BackupBackend()
	{
		string nextDirectory = Path.Combine(ToolPaths.DirectoryPath, "BackupNext");
		bool flag = BackupNextFiles.All((string name) => File.Exists(Path.Combine(nextDirectory, name)));
		RiftLog.Info(flag ? "Backup backend: BackupNext" : "Backup backend: legacy libimobiledevice fallback");
		if (!flag)
		{
			return "idevicebackup2.exe";
		}
		return "BackupNext/idevicebackup2.exe";
	}

    public async Task<bool?> ReadEncryptionStateAsync(RiftDevice device, CancellationToken ct)
    {
        var result = await runner.RunAsync("ideviceinfo.exe", new[] { "-u", device.Udid, "-q", "com.apple.mobile.backup", "-k", "WillEncrypt" }, cancellationToken: ct);
        return result.Success ? BackupManifest.ParseDeviceEncryptionState(result.Output) : null;
    }
    public async Task EnableEncryptionAsync(RiftDevice device, string password, CancellationToken ct)
    {
        if (password.Length is 0 or > 4096) throw new ArgumentException("Введите пароль резервной копии (до 4096 символов).");
        var result = await runner.RunAsync(BackupBackend(), new[] { "-u", device.Udid, "encryption", "on" }, cancellationToken: ct,
            environment: new Dictionary<string, string> { ["BACKUP_PASSWORD_NEW"] = password });
        if (!result.Success || !result.Output.Contains("Backup encryption has been enabled successfully", StringComparison.OrdinalIgnoreCase))
            throw new IOException("Не удалось включить шифрование резервной копии. Подтвердите действие кодом на iPhone. " + result.Output.Trim());
        if (await ReadEncryptionStateAsync(device, ct) != true) throw new IOException("iPhone не подтвердил включение шифрования. Создание копии остановлено.");
    }

	public async Task<string> CreateAsync(RiftDevice device, string root, string displayName, Action<string, double?>? progress, CancellationToken ct, bool requireEncryption = false)
	{
		Directory.CreateDirectory(root);
		string destination = Path.Combine(root, $"{DateTime.Now:yyyy-MM-dd_HH-mm-ss}_{device.Udid}");
		Directory.CreateDirectory(destination);
		try
		{
			string backend = BackupBackend();
			double? lastOverall = null;
			ToolResult result = await runner.RunAsync(backend, new _003C_003Ez__ReadOnlyArray<string>(new string[5] { "-u", device.Udid, "backup", "--full", destination }), (string line) =>
			{
				double? num = ParseOverallProgress(line);
				if (num.HasValue)
				{
					double valueOrDefault = num.GetValueOrDefault();
					if (!lastOverall.HasValue || valueOrDefault > lastOverall.Value)
					{
						lastOverall = valueOrDefault;
						progress?.Invoke(line, valueOrDefault);
					}
				}
			}, ct);
			if (!result.Success || result.Output.Contains("Could not perform backup protocol version exchange", StringComparison.OrdinalIgnoreCase) || result.Output.Contains("Backup Failed", StringComparison.OrdinalIgnoreCase) || !result.Output.Contains("Backup Successful", StringComparison.OrdinalIgnoreCase))
			{
				throw new IOException((result.Output.Trim().Length > 0) ? result.Output.Trim() : "Утилита не подтвердила завершение резервного копирования.");
			}
			string deviceFolder = Path.Combine(destination, device.Udid);
			if (!new string[4] { "Info.plist", "Manifest.plist", "Status.plist", "Manifest.db" }.All((string name) => File.Exists(Path.Combine(deviceFolder, name)) && new FileInfo(Path.Combine(deviceFolder, name)).Length > 0))
			{
				throw new IOException("Утилита сообщила об успехе, но резервная копия неполная. Папка сохранена для диагностики.");
			}
            bool? encrypted = BackupManifest.IsEncrypted(Path.Combine(deviceFolder, "Manifest.plist"));
            if (requireEncryption && encrypted != true) throw new IOException("Шифрование готовой копии не подтверждено манифестом. Копия не помечена успешной.");
            if (BackupManifest.SnapshotState(Path.Combine(deviceFolder, "Status.plist")) != "finished") throw new IOException("iPhone не подтвердил завершение резервной копии.");
            long size = await Task.Run(() => Directory.EnumerateFiles(deviceFolder, "*", SearchOption.AllDirectories).Sum(file => new FileInfo(file).Length), ct);
            File.WriteAllText(Path.Combine(destination, "RiftBackup.json"), JsonSerializer.Serialize(new BackupMetadata(displayName, device.Name, device.SystemVersion, device.Udid, DateTimeOffset.Now, size, encrypted)));
			File.WriteAllText(Path.Combine(destination, "RiftBackup.complete"), $"{DateTimeOffset.Now:O}\n{device.Udid}\n");
			return destination;
		}
		catch
		{
			throw;
		}
	}

	public async Task RestoreAsync(RiftDevice device, BackupEntry backup, string password, Action<string, double?>? progress, CancellationToken ct)
	{
		string source = ValidateRestoreSource(backup);
		if (Version.TryParse(backup.IosVersion, out Version backupVersion) && Version.TryParse(device.SystemVersion, out Version deviceVersion) && backupVersion.CompareTo(deviceVersion) > 0)
		{
			throw new IOException("Копия создана на более новой версии iOS, чем установлена на выбранном iPhone.");
		}
		List<string> arguments = new List<string> { "-u", device.Udid, "-s", source, "restore", "--system", "--settings", backup.Path };
		Dictionary<string, string> environment = (string.IsNullOrEmpty(password) ? null : new Dictionary<string, string> { ["BACKUP_PASSWORD"] = password });
		double? lastOverall = null;
		ToolResult result = await runner.RunAsync(BackupBackend(), arguments, (string line) =>
		{
			double? num = ParseRestoreProgress(line);
			if (num.HasValue)
			{
				double valueOrDefault = num.GetValueOrDefault();
				if (!lastOverall.HasValue || valueOrDefault > lastOverall.Value)
				{
					lastOverall = valueOrDefault;
					progress?.Invoke(line, valueOrDefault);
				}
			}
		}, ct, environment);
		if (!result.Success || result.Output.Contains("Restore Failed", StringComparison.OrdinalIgnoreCase) || !result.Output.Contains("Restore Successful", StringComparison.OrdinalIgnoreCase))
		{
			throw new IOException((result.Output.Trim().Length > 0) ? result.Output.Trim() : "Утилита не подтвердила завершение восстановления.");
		}
	}

	public static string ValidateRestoreSource(BackupEntry backup)
	{
		if (!backup.Complete || !IsComplete(backup.Path))
		{
			throw new IOException("Эта резервная копия неполная и не может использоваться для восстановления.");
		}
		string metadataPath = Path.Combine(backup.Path, "RiftBackup.json");
		string source = (File.Exists(metadataPath) ? JsonSerializer.Deserialize<BackupMetadata>(File.ReadAllText(metadataPath)) : null)?.Udid;
		if (string.IsNullOrWhiteSpace(source) || source.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || source.Contains('/') || source.Contains('\\') || !Directory.Exists(Path.Combine(backup.Path, source)))
		{
			throw new IOException("Не удалось определить устройство, которому принадлежит копия.");
		}
		return source;
	}

	public static double? ParseRestoreProgress(string line)
	{
		Match match = RestorePercent.Match(line);
		if (!match.Success || !double.TryParse(match.Groups["percent"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var percent))
		{
			return null;
		}
		return Math.Clamp(percent, 0.0, 100.0);
	}

	public static double? ParseOverallProgress(string line)
	{
		Match match = OverallPercent.Match(line);
		if (!match.Success || !double.TryParse(match.Groups["percent"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var percent))
		{
			return null;
		}
		return Math.Clamp(percent, 0.0, 100.0);
	}

	public static Task<IReadOnlyList<BackupEntry>> ListAsync(string root)
	{
		return Task.Run((Func<IReadOnlyList<BackupEntry>>)(() =>
		{
			if (!Directory.Exists(root))
			{
				return Array.Empty<BackupEntry>();
			}
			List<BackupEntry> list = new List<BackupEntry>();
			string[] directories = Directory.GetDirectories(root);
			foreach (string text in directories)
			{
				try
				{
					if (IsComplete(text))
					{
						string path = Path.Combine(text, "RiftBackup.json");
						BackupMetadata backupMetadata = (File.Exists(path) ? JsonSerializer.Deserialize<BackupMetadata>(File.ReadAllText(path)) : null);
						DateTimeOffset date = backupMetadata?.CreatedAt ?? new DateTimeOffset(Directory.GetCreationTime(text));
						long num = backupMetadata?.SizeBytes ?? 0L;
						foreach (string current in backupMetadata?.SizeBytes is > 0 ? Array.Empty<string>() : Directory.EnumerateFiles(text, "*", SearchOption.AllDirectories))
						{
							try
							{
								num += new FileInfo(current).Length;
							}
							catch (IOException)
							{
							}
							catch (UnauthorizedAccessException)
							{
							}
						}
						list.Add(new BackupEntry(text, string.IsNullOrWhiteSpace(backupMetadata?.DisplayName) ? "—" : backupMetadata.DisplayName, backupMetadata?.DeviceName ?? "—", backupMetadata?.IosVersion ?? "—", date, num, Complete: true, IsEncrypted: backupMetadata?.Encrypted));
					}
				}
				catch (IOException)
				{
				}
				catch (UnauthorizedAccessException)
				{
				}
			}
			return list.OrderByDescending((BackupEntry entry) => entry.Date).ToArray();
		}));
	}

	public static Task<int> CountIncompleteAsync(string root)
	{
		return Task.Run(() => Directory.Exists(root) ? Directory.GetDirectories(root).Count((string path) => IsManagedBackupDirectory(path) && !IsComplete(path)) : 0);
	}

	private static bool IsManagedBackupDirectory(string path)
	{
		if (!File.Exists(Path.Combine(path, "RiftBackup.json")))
		{
			return Regex.IsMatch(Path.GetFileName(path), "^\\d{4}-\\d{2}-\\d{2}_\\d{2}-\\d{2}-\\d{2}_.+$");
		}
		return true;
	}

	private static bool IsComplete(string path)
	{
		try
		{
			if (!File.Exists(Path.Combine(path, "RiftBackup.complete")))
			{
				return false;
			}
			return Directory.GetDirectories(path).Any((string folder) => new string[4] { "Info.plist", "Manifest.plist", "Status.plist", "Manifest.db" }.All((string name) => File.Exists(Path.Combine(folder, name)) && new FileInfo(Path.Combine(folder, name)).Length > 0));
		}
		catch (IOException)
		{
			return false;
		}
		catch (UnauthorizedAccessException)
		{
			return false;
		}
	}
}
