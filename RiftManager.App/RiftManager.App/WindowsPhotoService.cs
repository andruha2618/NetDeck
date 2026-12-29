using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using Microsoft.CSharp.RuntimeBinder;
using RiftManager.Core;

namespace RiftManager.App;

internal sealed class WindowsPhotoService : IDisposable
{
	private sealed class PhotoDeviceNotReadyException : IOException
	{
		public PhotoDeviceNotReadyException(string message)
			: base(message)
		{
		}
	}

	[CompilerGenerated]
	private static class _003C_003Eo__13
	{
		public static CallSite<Func<CallSite, object, object>> _003C_003Ep__0;

		public static CallSite<Func<CallSite, Type, object, object>> _003C_003Ep__1;

		public static CallSite<Func<CallSite, object, object>> _003C_003Ep__2;

		public static CallSite<Func<CallSite, object, bool>> _003C_003Ep__3;

		public static CallSite<Func<CallSite, Type, object, object>> _003C_003Ep__4;

		public static CallSite<Func<CallSite, object, object>> _003C_003Ep__5;

		public static CallSite<Func<CallSite, Type, object, object>> _003C_003Ep__6;

		public static CallSite<Func<CallSite, Type, object, object, PhotoFolder<object>>> _003C_003Ep__7;

		public static CallSite<Func<CallSite, object, object>> _003C_003Ep__8;

		public static CallSite<Func<CallSite, object, IEnumerable>> _003C_003Ep__9;
	}

	private static readonly HashSet<string> PhotoExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".heic", ".heif", ".png", ".gif", ".tif", ".tiff", ".dng" };

	private static readonly HashSet<string> VideoExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".mov", ".mp4", ".m4v", ".3gp" };

	private readonly TaskCompletionSource<Dispatcher> _ready = new TaskCompletionSource<Dispatcher>(TaskCreationOptions.RunContinuationsAsynchronously);

	private readonly Thread _thread;

	private readonly Dictionary<string, object> _items = new Dictionary<string, object>(StringComparer.Ordinal);

	private object? _shell;

	private string? _deviceUdid;

	private bool _disposed;

	public WindowsPhotoService()
	{
		_thread = new Thread(() =>
		{
			try
			{
				Type type = Type.GetTypeFromProgID("Shell.Application") ?? throw new IOException("Проводник Windows недоступен.");
				_shell = Activator.CreateInstance(type) ?? throw new IOException("Не удалось открыть Проводник Windows.");
				Dispatcher currentDispatcher = Dispatcher.CurrentDispatcher;
				_ready.TrySetResult(currentDispatcher);
				Dispatcher.Run();
			}
			catch (Exception exception)
			{
				_ready.TrySetException(exception);
			}
		})
		{
			IsBackground = true,
			Name = "Rift Windows Photos"
		};
		_thread.SetApartmentState(ApartmentState.STA);
		_thread.Start();
	}

	public async Task<IReadOnlyList<MediaItem>> ListAsync(string udid, bool videos, CancellationToken ct)
	{
		Dispatcher dispatcher = await _ready.Task.WaitAsync(ct);
		int attempt = 0;
		while (true)
		{
			try
			{
				return await dispatcher.InvokeAsync(() => Scan(udid, videos, ct), DispatcherPriority.Background, ct).Task;
			}
			catch (PhotoDeviceNotReadyException) when (attempt < 2)
			{
				await Task.Delay((attempt == 0) ? 600 : 1400, ct);
			}
			attempt++;
		}
	}

	private IReadOnlyList<MediaItem> Scan(string udid, bool videos, CancellationToken ct)
	{
		ct.ThrowIfCancellationRequested();
		dynamic shell = _shell ?? throw new ObjectDisposedException("WindowsPhotoService");
		dynamic computer = shell.NameSpace(17) ?? throw new IOException("Не удалось открыть «Этот компьютер».");
		List<(object, object, string, string)> candidates = new List<(object, object, string, string)>();
		foreach (dynamic item in computer.Items())
		{
			ct.ThrowIfCancellationRequested();
			string name = Convert.ToString(item.Name) ?? "";
			if (!name.Contains("iPhone", StringComparison.OrdinalIgnoreCase) && !name.Contains("iPad", StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			object folder = GetFolder(item);
			if (folder != null)
			{
				object dcim = PortablePhotoFolders.FindRoot(folder, ReadFolders, ct);
				if (dcim != null)
				{
					candidates.Add((item, dcim, name, (string)(object)(Convert.ToString(item.Path) ?? "")));
				}
			}
		}
		if (candidates.Count == 0)
		{
			throw new PhotoDeviceNotReadyException("Windows пока не открыла медиатеку выбранного iPhone. Разблокируйте телефон и разрешите доступ к фото. Если iPhone уже виден в Проводнике, нажмите «Обновить» в Rift.");
		}
		string normalizedUdid = Normalize(udid);
		(object, object, string, string)[] matching = candidates.Where(((object Item, object Dcim, string Name, string Path) candidate) => normalizedUdid.Length > 0 && Normalize(candidate.Path).Contains(normalizedUdid, StringComparison.OrdinalIgnoreCase)).ToArray();
		if (matching.Length == 0 && candidates.Count > 1)
		{
			throw new IOException("В Windows подключено несколько iPhone. Оставьте подключённым выбранный телефон и обновите фото.");
		}
		(object, object, string, string) selected = ((matching.Length == 1) ? matching[0] : candidates[0]);
		List<MediaItem> found = new List<MediaItem>();
		Dictionary<string, object> newItems = new Dictionary<string, object>(StringComparer.Ordinal);
		Visit(selected.Item2, 0);
		ct.ThrowIfCancellationRequested();
		_items.Clear();
		foreach (KeyValuePair<string, object> pair in newItems)
		{
			_items.Add(pair.Key, pair.Value);
		}
		_deviceUdid = udid;
		return found.OrderByDescending((MediaItem mediaItem) => mediaItem.File.Modified).ThenBy((MediaItem mediaItem) => mediaItem.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
		void Visit(object folderObject, int depth)
		{
			ct.ThrowIfCancellationRequested();
			if (depth > 7)
			{
				return;
			}
			foreach (dynamic item2 in ((dynamic)folderObject).Items())
			{
				ct.ThrowIfCancellationRequested();
				string name2 = Convert.ToString(item2.Name) ?? "";
				if (name2.Length != 0 && !name2.StartsWith('.'))
				{
					if (Convert.ToBoolean(item2.IsFolder))
					{
						object child = GetFolder(item2);
						if (child != null)
						{
							Visit(child, depth + 1);
						}
					}
					else
					{
						bool isVideo = VideoExtensions.Contains(Path.GetExtension(name2));
						if (!(videos ? (!isVideo) : (!PhotoExtensions.Contains(Path.GetExtension(name2)))))
						{
							string key = "wpd:" + Guid.NewGuid().ToString("N");
							long size = GetSize(item2);
							DateTimeOffset? modified = GetDate(item2);
							found.Add(new MediaItem(new AfcItem(name2, key, IsDirectory: false, size, modified), isVideo, IsPortablePhoto: true));
							newItems.Add(key, item2);
						}
					}
				}
			}
		}
	}

	public async Task ExportAsync(string udid, MediaItem media, string destination, IProgress<long>? progress, CancellationToken ct)
	{
		if (!media.IsPortablePhoto)
		{
			throw new ArgumentException("Файл не принадлежит медиатеке Windows.", "media");
		}
		if (File.Exists(destination))
		{
			throw new IOException("Файл назначения уже существует.");
		}
		string parent = Path.GetDirectoryName(destination);
		if (parent == null || !Directory.Exists(parent))
		{
			throw new DirectoryNotFoundException("Папка для экспорта не найдена.");
		}
		string temporaryFolder = Path.Combine(parent, ".rift-photo-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(temporaryFolder);
		try
		{
			await (await _ready.Task.WaitAsync(ct)).InvokeAsync(() =>
			{
				ct.ThrowIfCancellationRequested();
				if (!string.Equals(_deviceUdid, udid, StringComparison.OrdinalIgnoreCase) || !_items.TryGetValue(media.File.Path, out var value))
				{
					throw new IOException("Список фотографий изменился. Нажмите «Обновить» и повторите экспорт.");
				}
				dynamic val = _shell ?? throw new ObjectDisposedException("WindowsPhotoService");
				dynamic val2 = val.NameSpace(temporaryFolder) ?? throw new IOException("Не удалось открыть папку экспорта.");
				val2.CopyHere(value, 1044);
			}, DispatcherPriority.Background, ct).Task;
			string copied = Path.Combine(temporaryFolder, media.Name);
			long lastSize = -1L;
			int stableTicks = 0;
			TimeSpan timeout = TimeSpan.FromSeconds(Math.Max(90L, media.File.Size / 500000 + 60));
			DateTime deadline = DateTime.UtcNow + timeout;
			while (DateTime.UtcNow < deadline)
			{
				ct.ThrowIfCancellationRequested();
				if (!File.Exists(copied))
				{
					string alternate = Directory.EnumerateFiles(temporaryFolder).FirstOrDefault((string file) => Path.GetFileNameWithoutExtension(file).Equals(Path.GetFileNameWithoutExtension(media.Name), StringComparison.OrdinalIgnoreCase));
					if (alternate != null)
					{
						copied = alternate;
					}
				}
				if (File.Exists(copied))
				{
					long size = new FileInfo(copied).Length;
					progress?.Report(size);
					stableTicks = ((size > 0 && size == lastSize) ? (stableTicks + 1) : 0);
					lastSize = size;
					if ((media.File.Size > 0 && size == media.File.Size && stableTicks >= 2) || stableTicks >= 6)
					{
						try
						{
							using (new FileStream(copied, FileMode.Open, FileAccess.Read, FileShare.None))
							{
							}
							if (!Path.GetExtension(copied).Equals(Path.GetExtension(destination), StringComparison.OrdinalIgnoreCase))
							{
								throw new IOException("Windows изменила формат файла при копировании. На iPhone выберите «Сохранить оригиналы» в настройке «Перенос на Mac или ПК», затем обновите список.");
							}
							File.Move(copied, destination);
							return;
						}
						catch (IOException) when (IsFileLocked(copied))
						{
						}
					}
				}
				await Task.Delay(500, ct);
			}
			throw new IOException("Windows не завершила копирование фотографии с iPhone. Разблокируйте телефон и повторите экспорт.");
		}
		finally
		{
			try
			{
				Directory.Delete(temporaryFolder, recursive: true);
			}
			catch (IOException)
			{
			}
			catch (UnauthorizedAccessException)
			{
			}
		}
	}

	private static IEnumerable<PhotoFolder<object>> ReadFolders(object folderObject)
	{
		if (_003C_003Eo__13._003C_003Ep__8 == null)
		{
			_003C_003Eo__13._003C_003Ep__8 = CallSite<Func<CallSite, object, object>>.Create(Binder.InvokeMember(CSharpBinderFlags.None, "Items", null, typeof(WindowsPhotoService), new CSharpArgumentInfo[1] { CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.None, null) }));
		}
		foreach (dynamic item in (dynamic)_003C_003Eo__13._003C_003Ep__8.Target(_003C_003Eo__13._003C_003Ep__8, folderObject))
		{
			if (_003C_003Eo__13._003C_003Ep__3 == null)
			{
				_003C_003Eo__13._003C_003Ep__3 = CallSite<Func<CallSite, object, bool>>.Create(Binder.UnaryOperation(CSharpBinderFlags.None, ExpressionType.IsTrue, typeof(WindowsPhotoService), new CSharpArgumentInfo[1] { CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.None, null) }));
			}
			Func<CallSite, object, bool> target = _003C_003Eo__13._003C_003Ep__3.Target;
			CallSite<Func<CallSite, object, bool>> arg = _003C_003Eo__13._003C_003Ep__3;
			if (_003C_003Eo__13._003C_003Ep__2 == null)
			{
				_003C_003Eo__13._003C_003Ep__2 = CallSite<Func<CallSite, object, object>>.Create(Binder.UnaryOperation(CSharpBinderFlags.None, ExpressionType.Not, typeof(WindowsPhotoService), new CSharpArgumentInfo[1] { CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.None, null) }));
			}
			Func<CallSite, object, object> target2 = _003C_003Eo__13._003C_003Ep__2.Target;
			CallSite<Func<CallSite, object, object>> arg2 = _003C_003Eo__13._003C_003Ep__2;
			if (_003C_003Eo__13._003C_003Ep__1 == null)
			{
				_003C_003Eo__13._003C_003Ep__1 = CallSite<Func<CallSite, Type, object, object>>.Create(Binder.InvokeMember(CSharpBinderFlags.None, "ToBoolean", null, typeof(WindowsPhotoService), new CSharpArgumentInfo[2]
				{
					CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.UseCompileTimeType | CSharpArgumentInfoFlags.IsStaticType, null),
					CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.None, null)
				}));
			}
			Func<CallSite, Type, object, object> target3 = _003C_003Eo__13._003C_003Ep__1.Target;
			CallSite<Func<CallSite, Type, object, object>> arg3 = _003C_003Eo__13._003C_003Ep__1;
			Type? typeFromHandle = typeof(Convert);
			if (_003C_003Eo__13._003C_003Ep__0 == null)
			{
				_003C_003Eo__13._003C_003Ep__0 = CallSite<Func<CallSite, object, object>>.Create(Binder.GetMember(CSharpBinderFlags.None, "IsFolder", typeof(WindowsPhotoService), new CSharpArgumentInfo[1] { CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.None, null) }));
			}
			if (target(arg, target2(arg2, target3(arg3, typeFromHandle, _003C_003Eo__13._003C_003Ep__0.Target(_003C_003Eo__13._003C_003Ep__0, (object)item)))))
			{
				continue;
			}
			if (_003C_003Eo__13._003C_003Ep__4 == null)
			{
				_003C_003Eo__13._003C_003Ep__4 = CallSite<Func<CallSite, Type, object, object>>.Create(Binder.InvokeMember(CSharpBinderFlags.None, "GetFolder", null, typeof(WindowsPhotoService), new CSharpArgumentInfo[2]
				{
					CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.UseCompileTimeType | CSharpArgumentInfoFlags.IsStaticType, null),
					CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.None, null)
				}));
			}
			object child = _003C_003Eo__13._003C_003Ep__4.Target(_003C_003Eo__13._003C_003Ep__4, typeof(WindowsPhotoService), (object)item);
			if (child != null)
			{
				if (_003C_003Eo__13._003C_003Ep__7 == null)
				{
					_003C_003Eo__13._003C_003Ep__7 = CallSite<Func<CallSite, Type, object, object, PhotoFolder<object>>>.Create(Binder.InvokeConstructor(CSharpBinderFlags.None, typeof(WindowsPhotoService), new CSharpArgumentInfo[3]
					{
						CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.UseCompileTimeType | CSharpArgumentInfoFlags.IsStaticType, null),
						CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.None, null),
						CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.UseCompileTimeType, null)
					}));
				}
				Func<CallSite, Type, object, object, PhotoFolder<object>> target4 = _003C_003Eo__13._003C_003Ep__7.Target;
				CallSite<Func<CallSite, Type, object, object, PhotoFolder<object>>> arg4 = _003C_003Eo__13._003C_003Ep__7;
				Type? typeFromHandle2 = typeof(PhotoFolder<object>);
				if (_003C_003Eo__13._003C_003Ep__6 == null)
				{
					_003C_003Eo__13._003C_003Ep__6 = CallSite<Func<CallSite, Type, object, object>>.Create(Binder.InvokeMember(CSharpBinderFlags.None, "ToString", null, typeof(WindowsPhotoService), new CSharpArgumentInfo[2]
					{
						CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.UseCompileTimeType | CSharpArgumentInfoFlags.IsStaticType, null),
						CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.None, null)
					}));
				}
				Func<CallSite, Type, object, object> target5 = _003C_003Eo__13._003C_003Ep__6.Target;
				CallSite<Func<CallSite, Type, object, object>> arg5 = _003C_003Eo__13._003C_003Ep__6;
				Type? typeFromHandle3 = typeof(Convert);
				if (_003C_003Eo__13._003C_003Ep__5 == null)
				{
					_003C_003Eo__13._003C_003Ep__5 = CallSite<Func<CallSite, object, object>>.Create(Binder.GetMember(CSharpBinderFlags.None, "Name", typeof(WindowsPhotoService), new CSharpArgumentInfo[1] { CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.None, null) }));
				}
				yield return target4(arg4, typeFromHandle2, target5(arg5, typeFromHandle3, _003C_003Eo__13._003C_003Ep__5.Target(_003C_003Eo__13._003C_003Ep__5, (object)item)) ?? "", child);
			}
		}
	}

	private static object? GetFolder(dynamic item)
	{
		try
		{
			return item.GetFolder;
		}
		catch
		{
			return null;
		}
	}

	private static long GetSize(dynamic item)
	{
		try
		{
			if (long.TryParse(Convert.ToString((object?)item.ExtendedProperty("System.Size"), CultureInfo.InvariantCulture), out var value))
			{
				return Math.Max(0L, value);
			}
		}
		catch
		{
		}
		try
		{
			return Math.Max(0, Convert.ToInt64(item.Size));
		}
		catch
		{
			return 0L;
		}
	}

	private static DateTimeOffset? GetDate(dynamic item)
	{
		try
		{
			if (item.ModifyDate is DateTime date)
			{
				return new DateTimeOffset(date);
			}
		}
		catch
		{
		}
		return null;
	}

	private static bool IsFileLocked(string path)
	{
		try
		{
			using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
			{
				return false;
			}
		}
		catch (IOException)
		{
			return true;
		}
	}

	private static string Normalize(string text)
	{
		return new string(text.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
	}

	public void Dispose()
	{
		if (!_disposed)
		{
			_disposed = true;
			if (_ready.Task.IsCompletedSuccessfully)
			{
				_ready.Task.Result.BeginInvokeShutdown(DispatcherPriority.Background);
			}
		}
	}
}
