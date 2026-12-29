using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace RiftManager.Core;

public sealed class AfcService
{
	private static readonly HashSet<string> PhotoExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".heic", ".heif", ".png", ".gif", ".tif", ".tiff", ".dng" };

	private static readonly HashSet<string> VideoExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".mov", ".mp4", ".m4v", ".3gp" };

	public Task<IReadOnlyList<MediaItem>> ListMediaAsync(string udid, bool videos, CancellationToken ct)
	{
		return Task.Run((Func<IReadOnlyList<MediaItem>>)(() =>
		{
			AfcClient client = new AfcClient(udid);
			List<MediaItem> media;
			try
			{
				media = new List<MediaItem>();
				Visit("/DCIM", 0);
				return media.OrderBy((MediaItem item) => item.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
			}
			finally
			{
				if (client != null)
				{
					((IDisposable)client).Dispose();
				}
			}
			void Visit(string path, int depth)
			{
				ct.ThrowIfCancellationRequested();
				if (depth > 6)
				{
					return;
				}
				foreach (AfcItem item in client.List(path))
				{
					if (item.IsDirectory)
					{
						if (!item.Name.StartsWith('.'))
						{
							Visit(item.Path, depth + 1);
						}
					}
					else
					{
						string extension = Path.GetExtension(item.Name);
						if (videos ? VideoExtensions.Contains(extension) : PhotoExtensions.Contains(extension))
						{
							media.Add(new MediaItem(item, videos));
						}
					}
				}
			}
		}), ct);
	}

	public Task<IReadOnlyList<AfcItem>> ListAsync(string udid, string path, CancellationToken ct, string? appBundleId = null)
	{
		return Task.Run(() =>
		{
			using AfcClient afcClient = new AfcClient(udid, appBundleId);
			string path2 = RemotePath(path, appBundleId);
			IReadOnlyList<AfcItem> result = afcClient.List(path2);
			ct.ThrowIfCancellationRequested();
			return result;
		}, ct);
	}

	public Task ImportAsync(string udid, string localPath, string remoteDirectory, IProgress<long>? progress, CancellationToken ct, string? appBundleId = null)
	{
		return Task.Run(() =>
		{
			if (appBundleId == null)
			{
				throw new IOException("Для записи выберите приложение с File Sharing.");
			}
			using AfcClient afcClient = new AfcClient(udid, appBundleId);
			string text = RemotePath(remoteDirectory, appBundleId);
			string remote = ((text == ".") ? "" : (text.TrimEnd('/') + "/")) + Path.GetFileName(localPath);
			if (File.Exists(localPath))
			{
				afcClient.UploadStaged(localPath, remote, progress, ct);
			}
			else
			{
				if (!Directory.Exists(localPath))
				{
					throw new FileNotFoundException("Исходный файл или папка не найдены.", localPath);
				}
				afcClient.UploadDirectoryStaged(localPath, remote, progress, ct);
			}
		}, ct);
	}

	public Task CreateDirectoryAsync(string udid, string remoteDirectory, string name, string? appBundleId, CancellationToken ct)
	{
		return Task.Run(() =>
		{
			if (appBundleId == null)
			{
				throw new IOException("Создание папок доступно только в Documents приложения с File Sharing.");
			}
			bool flag = string.IsNullOrWhiteSpace(name);
			if (!flag)
			{
				string text = name;
				flag = ((text == "." || text == "..") ? true : false);
			}
			if (flag || name.Contains('/') || name.Contains('\\') || name.Contains('\0'))
			{
				throw new ArgumentException("Недопустимое имя папки.", "name");
			}
			using AfcClient afcClient = new AfcClient(udid, appBundleId);
			string text2 = RemotePath(remoteDirectory, appBundleId);
			ct.ThrowIfCancellationRequested();
			afcClient.CreateFolder(((text2 == ".") ? "" : (text2.TrimEnd('/') + "/")) + name);
		}, ct);
	}

	public Task ExportAsync(string udid, AfcItem item, string localPath, IProgress<long>? progress, CancellationToken ct, string? appBundleId = null)
	{
		return Task.Run(() =>
		{
			using AfcClient afcClient = new AfcClient(udid, appBundleId);
			string text = localPath + ".rift-partial-" + Guid.NewGuid().ToString("N");
			try
			{
				if (item.IsDirectory)
				{
					if (Directory.Exists(localPath))
					{
						throw new IOException("Папка назначения уже существует.");
					}
					afcClient.DownloadDirectory(item.Path, text, progress, ct);
					Directory.Move(text, localPath);
				}
				else
				{
					afcClient.Download(item.Path, text, progress, ct);
					File.Move(text, localPath, overwrite: true);
				}
			}
			finally
			{
				if (File.Exists(text))
				{
					File.Delete(text);
				}
				if (Directory.Exists(text))
				{
					Directory.Delete(text, recursive: true);
				}
			}
		}, ct);
	}

	public static string Clean(string path)
	{
		string[] parts = path.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
		if (parts.Any((string p) => p == "." || p == ".." || p.Contains('\0')))
		{
			throw new ArgumentException("Недопустимый путь на устройстве.", "path");
		}
		return "/" + string.Join('/', parts);
	}

	private static string RemotePath(string path, string? appBundleId)
	{
		string clean = Clean(path);
		if (appBundleId != null)
		{
			if (!(clean == "/"))
			{
				return clean.TrimStart('/');
			}
			return ".";
		}
		return clean;
	}
}
