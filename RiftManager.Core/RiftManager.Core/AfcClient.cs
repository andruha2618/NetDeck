using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace RiftManager.Core;

internal sealed class AfcClient : IDisposable
{
	private sealed class CallbackProgress(Action<long> callback) : IProgress<long>
	{
		public void Report(long value)
		{
			callback(value);
		}
	}

	private static class Native
	{
		private const string Library = "libimobiledevice-1.0.dll";

		[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int idevice_new(out nint device, [MarshalAs(UnmanagedType.LPUTF8Str)] string udid);

		[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int idevice_free(nint device);

		[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int lockdownd_client_new_with_handshake(nint device, out nint client, [MarshalAs(UnmanagedType.LPUTF8Str)] string label);

		[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int lockdownd_client_free(nint client);

		[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int lockdownd_start_service(nint client, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, out nint service);

		[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int lockdownd_service_descriptor_free(nint service);

		[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int afc_client_new(nint device, nint service, out nint client);

		[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int afc_client_free(nint client);

		[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int afc_read_directory(nint client, [MarshalAs(UnmanagedType.LPUTF8Str)] string path, out nint names);

		[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int afc_get_file_info(nint client, [MarshalAs(UnmanagedType.LPUTF8Str)] string path, out nint info);

		[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int afc_dictionary_free(nint dictionary);

		[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int afc_file_open(nint client, [MarshalAs(UnmanagedType.LPUTF8Str)] string path, ulong mode, out ulong handle);

		[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int afc_file_close(nint client, ulong handle);

		[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int afc_file_read(nint client, ulong handle, [Out] byte[] buffer, uint length, out uint read);

		[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int afc_file_write(nint client, ulong handle, byte[] buffer, uint length, out uint written);

		[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int afc_rename_path(nint client, [MarshalAs(UnmanagedType.LPUTF8Str)] string from, [MarshalAs(UnmanagedType.LPUTF8Str)] string to);

		[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int afc_remove_path(nint client, [MarshalAs(UnmanagedType.LPUTF8Str)] string path);

		[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int afc_make_directory(nint client, [MarshalAs(UnmanagedType.LPUTF8Str)] string path);

		[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int house_arrest_client_start_service(nint device, out nint client, [MarshalAs(UnmanagedType.LPUTF8Str)] string label);

		[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int house_arrest_send_command(nint client, [MarshalAs(UnmanagedType.LPUTF8Str)] string command, [MarshalAs(UnmanagedType.LPUTF8Str)] string appid);

		[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int house_arrest_get_result(nint client, out nint result);

		[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int house_arrest_client_free(nint client);

		[DllImport("libplist-2.0.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern nint plist_dict_get_item(nint plist, [MarshalAs(UnmanagedType.LPUTF8Str)] string key);

		[DllImport("libplist-2.0.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern void plist_free(nint plist);

		[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int afc_client_new_from_house_arrest_client(nint houseArrest, out nint afc);
	}

	private nint _device;

	private nint _lockdown;

	private nint _service;

	private nint _afc;

	private nint _houseArrest;

	public AfcClient(string udid, string? appBundleId = null)
	{
		try
		{
			Check(Native.idevice_new(out _device, udid), "Подключение устройства");
			if (appBundleId == null)
			{
				Check(Native.lockdownd_client_new_with_handshake(_device, out _lockdown, "Rift Manager"), "Доверие к компьютеру");
				Check(Native.lockdownd_start_service(_lockdown, "com.apple.afc", out _service), "Запуск AFC");
				Check(Native.afc_client_new(_device, _service, out _afc), "Подключение AFC");
				return;
			}
			Check(Native.house_arrest_client_start_service(_device, out _houseArrest, "Rift Manager"), "File Sharing");
			Check(Native.house_arrest_send_command(_houseArrest, "VendDocuments", appBundleId), "Документы приложения");
			Check(Native.house_arrest_get_result(_houseArrest, out var response), "Ответ приложения");
			try
			{
				if (response == IntPtr.Zero || Native.plist_dict_get_item(response, "Error") != IntPtr.Zero)
				{
					throw new IOException("Приложение не предоставляет доступ к документам через File Sharing.");
				}
			}
			finally
			{
				if (response != IntPtr.Zero)
				{
					Native.plist_free(response);
				}
			}
			Check(Native.afc_client_new_from_house_arrest_client(_houseArrest, out _afc), "Открытие Documents");
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public IReadOnlyList<AfcItem> List(string path)
	{
		Check(Native.afc_read_directory(_afc, path, out var names), "Чтение каталога");
		List<AfcItem> result = new List<AfcItem>();
		try
		{
			int offset = 0;
			while (true)
			{
				nint pointer = Marshal.ReadIntPtr(names, offset);
				if (pointer == IntPtr.Zero)
				{
					break;
				}
				string name = Marshal.PtrToStringUTF8(pointer) ?? "";
				if (!(name == ".") && !(name == "..") && 0 == 0 && name.Length != 0)
				{
					string child = ((path == ".") ? name : (path.TrimEnd('/') + "/" + name));
					Dictionary<string, string> dictionary = Info(child);
					bool dir = dictionary.GetValueOrDefault("st_ifmt") == "S_IFDIR";
					long.TryParse(dictionary.GetValueOrDefault("st_size"), out var size);
					DateTimeOffset? modified = null;
					if (long.TryParse(dictionary.GetValueOrDefault("st_mtime"), out var rawTime))
					{
						try
						{
							modified = DateTimeOffset.FromUnixTimeSeconds((rawTime > 100000000000L) ? (rawTime / 1000000000) : rawTime);
						}
						catch (ArgumentOutOfRangeException)
						{
						}
					}
					result.Add(new AfcItem(name, child, dir, size, modified));
				}
				offset += IntPtr.Size;
			}
		}
		finally
		{
			Native.afc_dictionary_free(names);
		}
		return result.OrderByDescending((AfcItem i) => i.IsDirectory).ThenBy((AfcItem i) => i.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
	}

	private Dictionary<string, string> Info(string path)
	{
		Check(Native.afc_get_file_info(_afc, path, out var raw), "Атрибуты файла");
		Dictionary<string, string> result = new Dictionary<string, string>();
		try
		{
			int offset = 0;
			while (true)
			{
				nint keyPointer = Marshal.ReadIntPtr(raw, offset);
				if (keyPointer == IntPtr.Zero)
				{
					break;
				}
				nint valuePointer = Marshal.ReadIntPtr(raw, offset + IntPtr.Size);
				if (valuePointer == IntPtr.Zero)
				{
					break;
				}
				result[Marshal.PtrToStringUTF8(keyPointer) ?? ""] = Marshal.PtrToStringUTF8(valuePointer) ?? "";
				offset += 2 * IntPtr.Size;
			}
		}
		finally
		{
			Native.afc_dictionary_free(raw);
		}
		return result;
	}

	public void Upload(string local, string remote, IProgress<long>? progress, CancellationToken ct)
	{
		using FileStream source = File.OpenRead(local);
		Check(Native.afc_file_open(_afc, remote, 3uL, out var handle), "Открытие файла на устройстве");
		try
		{
			byte[] buffer = new byte[65536];
			long done = 0L;
			int count;
			while ((count = source.Read(buffer, 0, buffer.Length)) > 0)
			{
				ct.ThrowIfCancellationRequested();
				int offset = 0;
				while (offset < count)
				{
					byte[] segment = buffer.AsSpan(offset, count - offset).ToArray();
					Check(Native.afc_file_write(_afc, handle, segment, (uint)segment.Length, out var written), "Запись на устройство");
					if (written == 0)
					{
						throw new IOException("AFC не записал данные.");
					}
					offset += checked((int)written);
					done += written;
					progress?.Report(done);
				}
			}
		}
		finally
		{
			Native.afc_file_close(_afc, handle);
		}
	}

	public void UploadStaged(string local, string remote, IProgress<long>? progress, CancellationToken ct)
	{
		if (Native.afc_get_file_info(_afc, remote, out var existing) == 0)
		{
			Native.afc_dictionary_free(existing);
			throw new IOException("Файл с таким именем уже существует на устройстве. Переименуйте локальный файл перед импортом.");
		}
		string temporary = remote + ".rift-upload-" + Guid.NewGuid().ToString("N");
		try
		{
			Upload(local, temporary, progress, ct);
			ct.ThrowIfCancellationRequested();
			Check(Native.afc_rename_path(_afc, temporary, remote), "Завершение импорта");
		}
		catch
		{
			Native.afc_remove_path(_afc, temporary);
			throw;
		}
	}

	public void UploadDirectoryStaged(string local, string remote, IProgress<long>? progress, CancellationToken ct)
	{
		EnsureAbsent(remote);
		string temporary = remote + ".rift-upload-" + Guid.NewGuid().ToString("N");
		try
		{
			long done = 0L;
			UploadDirectory(local, temporary, progress, ref done, ct);
			ct.ThrowIfCancellationRequested();
			Check(Native.afc_rename_path(_afc, temporary, remote), "Завершение импорта папки");
		}
		catch
		{
			try
			{
				RemoveTree(temporary);
			}
			catch (IOException)
			{
			}
			throw;
		}
	}

	private void UploadDirectory(string local, string remote, IProgress<long>? progress, ref long done, CancellationToken ct)
	{
		ct.ThrowIfCancellationRequested();
		Check(Native.afc_make_directory(_afc, remote), "Создание папки на устройстве");
		foreach (string entry in Directory.EnumerateFileSystemEntries(local))
		{
			ct.ThrowIfCancellationRequested();
			if ((File.GetAttributes(entry) & FileAttributes.ReparsePoint) != 0)
			{
				throw new IOException("Импорт ссылок и точек подключения не поддерживается.");
			}
			string child = remote.TrimEnd('/') + "/" + Path.GetFileName(entry);
			if (Directory.Exists(entry))
			{
				UploadDirectory(entry, child, progress, ref done, ct);
				continue;
			}
			long before = done;
			Upload(entry, child, new CallbackProgress((long bytes) =>
			{
				progress?.Report(before + bytes);
			}), ct);
			done += new FileInfo(entry).Length;
		}
	}

	public void DownloadDirectory(string remote, string local, IProgress<long>? progress, CancellationToken ct)
	{
		long done = 0L;
		DownloadDirectoryRecursive(remote, local, progress, ref done, ct);
	}

	private void DownloadDirectoryRecursive(string remote, string local, IProgress<long>? progress, ref long done, CancellationToken ct)
	{
		ct.ThrowIfCancellationRequested();
		Directory.CreateDirectory(local);
		foreach (AfcItem item in List(remote))
		{
			ct.ThrowIfCancellationRequested();
			if (item.Name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
			{
				throw new IOException("Имя «" + item.Name + "» нельзя сохранить в Windows.");
			}
			string target = Path.Combine(local, item.Name);
			if (item.IsDirectory)
			{
				DownloadDirectoryRecursive(item.Path, target, progress, ref done, ct);
				continue;
			}
			long before = done;
			Download(item.Path, target, new CallbackProgress((long bytes) =>
			{
				progress?.Report(before + bytes);
			}), ct);
			done += new FileInfo(target).Length;
		}
	}

	private void RemoveTree(string path)
	{
		foreach (AfcItem item in List(path))
		{
			if (item.IsDirectory)
			{
				RemoveTree(item.Path);
			}
			else
			{
				Check(Native.afc_remove_path(_afc, item.Path), "Удаление временного файла");
			}
		}
		Check(Native.afc_remove_path(_afc, path), "Удаление временной папки");
	}

	private void EnsureAbsent(string path)
	{
		if (Native.afc_get_file_info(_afc, path, out var existing) != 0)
		{
			return;
		}
		Native.afc_dictionary_free(existing);
		throw new IOException("Файл или папка с таким именем уже существует на устройстве.");
	}

	public void CreateFolder(string path)
	{
		EnsureAbsent(path);
		Check(Native.afc_make_directory(_afc, path), "Создание папки на устройстве");
	}

	public void Download(string remote, string local, IProgress<long>? progress, CancellationToken ct)
	{
		Check(Native.afc_file_open(_afc, remote, 1uL, out var handle), "Открытие файла на устройстве");
		try
		{
			using FileStream target = new FileStream(local, FileMode.CreateNew, FileAccess.Write);
			byte[] buffer = new byte[65536];
			long done = 0L;
			while (true)
			{
				ct.ThrowIfCancellationRequested();
				Check(Native.afc_file_read(_afc, handle, buffer, (uint)buffer.Length, out var read), "Чтение с устройства");
				if (read == 0)
				{
					break;
				}
				target.Write(buffer, 0, checked((int)read));
				done += read;
				progress?.Report(done);
			}
		}
		finally
		{
			Native.afc_file_close(_afc, handle);
		}
	}

	private static void Check(int code, string action)
	{
		if (code != 0)
		{
			throw new IOException($"{action}: код libimobiledevice {code}. Проверьте подключение и доверие к компьютеру.");
		}
	}

	public void Dispose()
	{
		if (_afc != IntPtr.Zero)
		{
			Native.afc_client_free(_afc);
			_afc = IntPtr.Zero;
		}
		if (_houseArrest != IntPtr.Zero)
		{
			Native.house_arrest_client_free(_houseArrest);
			_houseArrest = IntPtr.Zero;
		}
		if (_service != IntPtr.Zero)
		{
			Native.lockdownd_service_descriptor_free(_service);
			_service = IntPtr.Zero;
		}
		if (_lockdown != IntPtr.Zero)
		{
			Native.lockdownd_client_free(_lockdown);
			_lockdown = IntPtr.Zero;
		}
		if (_device != IntPtr.Zero)
		{
			Native.idevice_free(_device);
			_device = IntPtr.Zero;
		}
	}
}
