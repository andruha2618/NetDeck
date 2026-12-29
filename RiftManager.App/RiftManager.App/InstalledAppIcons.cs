using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using RiftManager.Core;

namespace RiftManager.App;

internal static class InstalledAppIcons
{
	private const string NativeLibraryName = "libimobiledevice-1.0.dll";

	private static readonly byte[] PngSignature = new byte[8] { 137, 80, 78, 71, 13, 10, 26, 10 };

	private static string CacheDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Rift Manager", "AppIcons");

	public static Task LoadAsync(string udid, IReadOnlyList<InstalledAppTile> apps, Action<InstalledAppTile, BitmapSource> publish, CancellationToken ct)
	{
		return Task.Run(() =>
		{
			List<InstalledAppTile> list = new List<InstalledAppTile>();
			foreach (InstalledAppTile current in apps)
			{
				if (ct.IsCancellationRequested)
				{
					return;
				}
				try
				{
					string path = CachePath(udid, current);
					if (!File.Exists(path))
					{
						goto IL_006f;
					}
					BitmapSource bitmapSource = Decode(File.ReadAllBytes(path));
					if (bitmapSource == null)
					{
						goto IL_006f;
					}
					publish(current, bitmapSource);
					continue;
					IL_006f:
					list.Add(current);
				}
				catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException || ex is InvalidOperationException || ex is FormatException) ? 1 : 0) != 0)
				{
					list.Add(current);
				}
			}
			if (list.Count == 0 || ct.IsCancellationRequested || !OperatingSystem.IsWindows())
			{
				return;
			}
			nint device = IntPtr.Zero;
			nint client = IntPtr.Zero;
			int num = 0;
			try
			{
				if (DeviceNew(out device, udid) == 0 && device != IntPtr.Zero && StartService(device, out client, "Rift Manager") == 0 && client != IntPtr.Zero)
				{
					Directory.CreateDirectory(CacheDirectory);
					foreach (InstalledAppTile current2 in list)
					{
						if (ct.IsCancellationRequested)
						{
							break;
						}
						nint png = IntPtr.Zero;
						try
						{
							if (GetIcon(client, current2.BundleId, out png, out var length) == 0 && png != IntPtr.Zero && length >= 8 && length <= 8000000)
							{
								byte[] array = new byte[(uint)length];
								Marshal.Copy(png, array, 0, array.Length);
								if (array.AsSpan(0, 8).SequenceEqual(PngSignature))
								{
									BitmapSource bitmapSource2 = Decode(array);
									if (bitmapSource2 != null)
									{
										try
										{
											string text = CachePath(udid, current2);
											string text2 = text + "." + Guid.NewGuid().ToString("N") + ".partial";
											File.WriteAllBytes(text2, array);
											File.Move(text2, text, overwrite: true);
										}
										catch (IOException)
										{
										}
										publish(current2, bitmapSource2);
										num++;
									}
								}
							}
						}
						finally
						{
							if (png != IntPtr.Zero)
							{
								UcrtFree(png);
							}
						}
					}
					RiftLog.Info($"Иконки приложений: получено {num} из {list.Count} через SpringBoardServices.");
				}
			}
			catch (Exception ex3) when (((ex3 is DllNotFoundException || ex3 is EntryPointNotFoundException || ex3 is BadImageFormatException || ex3 is IOException) ? 1 : 0) != 0)
			{
				RiftLog.Info("Иконки приложений недоступны: " + ex3.GetType().Name + ".");
			}
			finally
			{
				if (client != IntPtr.Zero)
				{
					FreeService(client);
				}
				if (device != IntPtr.Zero)
				{
					DeviceFree(device);
				}
			}
		}, ct);
	}

	private static string CachePath(string udid, InstalledAppTile app)
	{
		string key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(udid + "\0" + app.BundleId.ToLowerInvariant() + "\0" + app.Version)));
		return Path.Combine(CacheDirectory, key + ".png");
	}

	private static BitmapSource? Decode(byte[] data)
	{
		if (data.Length < 8 || !data.AsSpan(0, 8).SequenceEqual(PngSignature))
		{
			return null;
		}
		try
		{
			using MemoryStream stream = new MemoryStream(data, writable: false);
			BitmapImage bitmapImage = new BitmapImage();
			bitmapImage.BeginInit();
			bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
            var size = RiftManager.Core.ImageQuality.PixelSize(data);
            if (size.Width is <= 0 or > 4096 || size.Height is <= 0 or > 4096) return null;
            bitmapImage.DecodePixelWidth = Math.Min(RiftManager.Core.ImageQuality.IconPixels, size.Width);
			bitmapImage.StreamSource = stream;
			bitmapImage.EndInit();
			bitmapImage.Freeze();
			return bitmapImage;
		}
		catch (Exception ex) when (((ex is NotSupportedException || ex is IOException || ex is InvalidOperationException || ex is FormatException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "idevice_new")]
	private static extern int DeviceNew(out nint device, [MarshalAs(UnmanagedType.LPUTF8Str)] string udid);

	[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "idevice_free")]
	private static extern int DeviceFree(nint device);

	[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "sbservices_client_start_service")]
	private static extern int StartService(nint device, out nint client, [MarshalAs(UnmanagedType.LPUTF8Str)] string label);

	[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "sbservices_client_free")]
	private static extern int FreeService(nint client);

	[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "sbservices_get_icon_pngdata")]
	private static extern int GetIcon(nint client, [MarshalAs(UnmanagedType.LPUTF8Str)] string bundleId, out nint png, out ulong length);

	[DllImport("ucrtbase.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "free")]
	private static extern void UcrtFree(nint buffer);
}
