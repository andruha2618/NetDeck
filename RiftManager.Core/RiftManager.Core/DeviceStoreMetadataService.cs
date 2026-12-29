using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;

namespace RiftManager.Core;

public static class DeviceStoreMetadataService
{
	public static async Task<IReadOnlyDictionary<string, long>> GetAdamIdsAsync(string udid, CancellationToken ct = default(CancellationToken))
	{
		try
		{
			return await Task.Run(() => Browse(udid), CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(20.0), ct);
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception ex2) when (((ex2 is TimeoutException || ex2 is DllNotFoundException || ex2 is EntryPointNotFoundException || ex2 is BadImageFormatException || ex2 is IOException || ex2 is XmlException || ex2 is FormatException) ? 1 : 0) != 0)
		{
			RiftLog.Error("Не удалось прочитать App Store ID установленных приложений", ex2);
			return new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
		}
	}

	public static async Task<long?> TryGetAdamIdAsync(string udid, string bundleId, CancellationToken ct = default(CancellationToken))
	{
		try
		{
			return await Task.Run(() => Lookup(udid, bundleId), CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(15.0), ct);
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception ex2) when (((ex2 is TimeoutException || ex2 is DllNotFoundException || ex2 is EntryPointNotFoundException || ex2 is BadImageFormatException || ex2 is IOException || ex2 is XmlException || ex2 is FormatException) ? 1 : 0) != 0)
		{
			RiftLog.Error("Не удалось прочитать App Store ID из installation_proxy", ex2);
			return null;
		}
	}

	private static long? Lookup(string udid, string bundleId)
	{
		nint device = IntPtr.Zero;
		nint client = IntPtr.Zero;
		nint options = IntPtr.Zero;
		nint result = IntPtr.Zero;
		nint appIds = IntPtr.Zero;
		nint bundle = IntPtr.Zero;
		try
		{
			if (idevice_new_with_options(out device, udid, 2) != 0 || device == IntPtr.Zero)
			{
				return null;
			}
			if (instproxy_client_start_service(device, out client, "Rift Manager") != 0 || client == IntPtr.Zero)
			{
				return null;
			}
			bundle = Marshal.StringToCoTaskMemUTF8(bundleId);
			appIds = Marshal.AllocHGlobal(IntPtr.Size * 2);
			Marshal.WriteIntPtr(appIds, bundle);
			Marshal.WriteIntPtr(appIds, IntPtr.Size, IntPtr.Zero);
			bool[] array = new bool[2] { true, false };
			for (int i = 0; i < array.Length; i++)
			{
				options = CreateOptions(array[i]);
				if (instproxy_lookup(client, appIds, options, out result) == 0 && result != IntPtr.Zero)
				{
					long? id = ParseAdamId(ToXml(result), bundleId);
					if (id.HasValue && id.GetValueOrDefault() > 0)
					{
						return id;
					}
				}
				if (result != IntPtr.Zero)
				{
					plist_free(result);
					result = IntPtr.Zero;
				}
				if (instproxy_browse(client, options, out result) == 0 && result != IntPtr.Zero)
				{
					long? id2 = ParseAdamId(ToXml(result), bundleId);
					if (id2.HasValue && id2.GetValueOrDefault() > 0)
					{
						return id2;
					}
				}
				if (result != IntPtr.Zero)
				{
					plist_free(result);
					result = IntPtr.Zero;
				}
				plist_free(options);
				options = IntPtr.Zero;
			}
			return null;
		}
		finally
		{
			if (result != IntPtr.Zero)
			{
				plist_free(result);
			}
			if (options != IntPtr.Zero)
			{
				plist_free(options);
			}
			if (appIds != IntPtr.Zero)
			{
				Marshal.FreeHGlobal(appIds);
			}
			if (bundle != IntPtr.Zero)
			{
				Marshal.FreeCoTaskMem(bundle);
			}
			if (client != IntPtr.Zero)
			{
				instproxy_client_free(client);
			}
			if (device != IntPtr.Zero)
			{
				idevice_free(device);
			}
		}
	}

	private static IReadOnlyDictionary<string, long> Browse(string udid)
	{
		nint device = IntPtr.Zero;
		nint client = IntPtr.Zero;
		nint options = IntPtr.Zero;
		nint result = IntPtr.Zero;
		try
		{
			if (idevice_new_with_options(out device, udid, 2) != 0 || device == IntPtr.Zero)
			{
				return new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
			}
			if (instproxy_client_start_service(device, out client, "Rift Manager") != 0 || client == IntPtr.Zero)
			{
				return new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
			}
			bool[] array = new bool[2] { true, false };
			for (int i = 0; i < array.Length; i++)
			{
				options = CreateOptions(array[i]);
				if (instproxy_browse(client, options, out result) == 0 && result != IntPtr.Zero)
				{
					IReadOnlyDictionary<string, long> ids = ParseAdamIds(ToXml(result));
					if (ids.Count > 0)
					{
						return ids;
					}
				}
				if (result != IntPtr.Zero)
				{
					plist_free(result);
					result = IntPtr.Zero;
				}
				plist_free(options);
				options = IntPtr.Zero;
			}
			return new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
		}
		finally
		{
			if (result != IntPtr.Zero)
			{
				plist_free(result);
			}
			if (options != IntPtr.Zero)
			{
				plist_free(options);
			}
			if (client != IntPtr.Zero)
			{
				instproxy_client_free(client);
			}
			if (device != IntPtr.Zero)
			{
				idevice_free(device);
			}
		}
	}

	private static nint CreateOptions(bool enhanced)
	{
		nint options = plist_new_dict();
		nint attributes = plist_new_array();
		string[] array = new string[8] { "CFBundleIdentifier", "iTunesMetadata", "ITunesMetadata", "itemId", "iTunesStoreItemIdentifier", "StoreItemIdentifier", "ApplicationStoreItemIdentifier", "ApplicationDSID" };
		foreach (string key in array)
		{
			plist_array_append_item(attributes, plist_new_string(key));
		}
		plist_dict_set_item(options, "ApplicationType", plist_new_string("User"));
		plist_dict_set_item(options, "ReturnAttributes", attributes);
		plist_dict_set_item(options, "ShowLaunchProhibitedApps", plist_new_bool(1));
		if (enhanced)
		{
			plist_dict_set_item(options, "com.apple.mobile_installation.metadata", plist_new_bool(1));
		}
		return options;
	}

	public static long? ParseAdamId(string xml, string bundleId)
	{
		if (!ParseAdamIds(xml).TryGetValue(bundleId, out var id))
		{
			return null;
		}
		return id;
	}

	public static IReadOnlyDictionary<string, long> ParseAdamIds(string xml)
	{
		XDocument root = XDocument.Parse(xml);
		Dictionary<string, long> ids = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
		foreach (XElement key in root.Descendants("key"))
		{
			XElement value = key.ElementsAfterSelf().FirstOrDefault();
			if (value?.Name.LocalName != "dict" || !key.Value.Contains('.'))
			{
				continue;
			}
			long? num = ReadMetadata(value);
			if (num.HasValue)
			{
				long id = num.GetValueOrDefault();
				if (id > 0)
				{
					ids[key.Value] = id;
				}
			}
		}
		foreach (XElement dict in root.Descendants("dict"))
		{
			string bundle = DirectValue(dict, "CFBundleIdentifier")?.Value;
			if (string.IsNullOrWhiteSpace(bundle))
			{
				continue;
			}
			long? num2 = ReadMetadata(dict);
			if (num2.HasValue)
			{
				long id2 = num2.GetValueOrDefault();
				if (id2 > 0)
				{
					ids[bundle] = id2;
				}
			}
		}
		return ids;
	}

	private static long? ReadMetadata(XElement app)
	{
		string[] array = new string[4] { "itemId", "iTunesStoreItemIdentifier", "StoreItemIdentifier", "ApplicationStoreItemIdentifier" };
		long id;
		foreach (string key in array)
		{
			if (long.TryParse(DirectValue(app, key)?.Value, out id) && id > 0)
			{
				return id;
			}
		}
		XElement metadata = DirectValue(app, "iTunesMetadata") ?? DirectValue(app, "ITunesMetadata");
		if (metadata == null)
		{
			return null;
		}
		if (metadata.Name.LocalName == "dict")
		{
			array = new string[4] { "itemId", "iTunesStoreItemIdentifier", "StoreItemIdentifier", "ApplicationStoreItemIdentifier" };
			foreach (string key2 in array)
			{
				if (long.TryParse(DirectValue(metadata, key2)?.Value, out id) && id > 0)
				{
					return id;
				}
			}
			return null;
		}
		if (metadata.Name.LocalName != "data")
		{
			return null;
		}
		try
		{
			byte[] bytes = Convert.FromBase64String(metadata.Value);
			if (bytes.Length == 0)
			{
				return null;
			}
			if (bytes[0] == 60 || bytes[0] == 32 || bytes[0] == 10)
			{
				return XDocument.Parse(Encoding.UTF8.GetString(bytes)).Descendants("dict").Select(ReadDirectStoreId)
					.FirstOrDefault((long? value) => value.HasValue && value.GetValueOrDefault() > 0);
			}
			nint buffer = Marshal.AllocHGlobal(bytes.Length);
			nint plist = IntPtr.Zero;
			try
			{
				Marshal.Copy(bytes, 0, buffer, bytes.Length);
				if (plist_from_bin(buffer, (uint)bytes.Length, out plist) != 0 || plist == IntPtr.Zero)
				{
					return null;
				}
				return XDocument.Parse(ToXml(plist)).Descendants("dict").Select(ReadDirectStoreId)
					.FirstOrDefault((long? value) => value.HasValue && value.GetValueOrDefault() > 0);
			}
			finally
			{
				if (plist != IntPtr.Zero)
				{
					plist_free(plist);
				}
				Marshal.FreeHGlobal(buffer);
			}
		}
		catch (FormatException)
		{
			return null;
		}
		catch (XmlException)
		{
			return null;
		}
	}

	private static long? ReadDirectStoreId(XElement dict)
	{
		string[] array = new string[4] { "itemId", "iTunesStoreItemIdentifier", "StoreItemIdentifier", "ApplicationStoreItemIdentifier" };
		foreach (string key in array)
		{
			if (long.TryParse(DirectValue(dict, key)?.Value, out var id) && id > 0)
			{
				return id;
			}
		}
		return null;
	}

	private static XElement? DirectValue(XElement dict, string name)
	{
		XElement[] children = dict.Elements().ToArray();
		for (int i = 0; i + 1 < children.Length; i++)
		{
			if (children[i].Name.LocalName == "key" && children[i].Value == name)
			{
				return children[i + 1];
			}
		}
		return null;
	}

	private static string ToXml(nint plist)
	{
		if (plist_to_xml(plist, out var text, out var length) != 0 || text == IntPtr.Zero)
		{
			throw new IOException("libplist не вернул XML для данных приложения.");
		}
		try
		{
			byte[] bytes = new byte[checked((int)length)];
			Marshal.Copy(text, bytes, 0, bytes.Length);
			return Encoding.UTF8.GetString(bytes);
		}
		finally
		{
			plist_mem_free(text);
		}
	}

	[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern int idevice_new_with_options(out nint device, [MarshalAs(UnmanagedType.LPUTF8Str)] string udid, int options);

	[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern int idevice_free(nint device);

	[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern int instproxy_client_start_service(nint device, out nint client, [MarshalAs(UnmanagedType.LPUTF8Str)] string label);

	[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern int instproxy_client_free(nint client);

	[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern int instproxy_lookup(nint client, nint appIds, nint options, out nint result);

	[DllImport("libimobiledevice-1.0.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern int instproxy_browse(nint client, nint options, out nint result);

	[DllImport("libplist-2.0.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern nint plist_new_dict();

	[DllImport("libplist-2.0.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern nint plist_new_array();

	[DllImport("libplist-2.0.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern nint plist_new_string([MarshalAs(UnmanagedType.LPUTF8Str)] string value);

	[DllImport("libplist-2.0.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern nint plist_new_bool(byte value);

	[DllImport("libplist-2.0.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern int plist_array_append_item(nint array, nint item);

	[DllImport("libplist-2.0.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern int plist_dict_set_item(nint dict, [MarshalAs(UnmanagedType.LPUTF8Str)] string key, nint item);

	[DllImport("libplist-2.0.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern int plist_to_xml(nint plist, out nint xml, out uint length);

	[DllImport("libplist-2.0.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern int plist_from_bin(nint data, uint length, out nint plist);

	[DllImport("libplist-2.0.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern void plist_mem_free(nint memory);

	[DllImport("libplist-2.0.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern void plist_free(nint plist);
}
