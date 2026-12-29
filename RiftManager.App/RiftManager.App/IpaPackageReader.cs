using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Xml.Linq;

namespace RiftManager.App;

internal static class IpaPackageReader
{
	private static class Native
	{
		[DllImport("libplist-2.0.dll", CallingConvention = CallingConvention.Cdecl)]
		internal static extern int plist_from_memory(byte[] data, uint length, out nint plist, nint format);

		[DllImport("libplist-2.0.dll", CallingConvention = CallingConvention.Cdecl)]
		internal static extern int plist_to_xml(nint plist, out nint xml, out uint length);

		[DllImport("libplist-2.0.dll", CallingConvention = CallingConvention.Cdecl)]
		internal static extern void plist_mem_free(nint memory);

		[DllImport("libplist-2.0.dll", CallingConvention = CallingConvention.Cdecl)]
		internal static extern void plist_free(nint plist);
	}

	public static IpaPackageInfo Read(string path)
	{
		string fallback = Path.GetFileNameWithoutExtension(path);
		try
		{
			using ZipArchive archive = ZipFile.OpenRead(path);
			Dictionary<string, XElement> store = ReadFields(archive.GetEntry("iTunesMetadata.plist"));
			ZipArchiveEntry info = archive.Entries.FirstOrDefault((ZipArchiveEntry entry) => entry.FullName.StartsWith("Payload/", StringComparison.OrdinalIgnoreCase) && entry.FullName.EndsWith(".app/Info.plist", StringComparison.OrdinalIgnoreCase));
			if (info == null || info.Length > 4194304)
			{
				return new IpaPackageInfo(fallback, "—", "", null);
			}
			Dictionary<string, XElement> fields = ReadFields(info);
			string? name = Value(store, "itemName") ?? Value(fields, "CFBundleDisplayName") ?? Value(fields, "CFBundleName") ?? fallback;
			string version = Value(fields, "CFBundleShortVersionString") ?? Value(store, "bundleShortVersionString") ?? Value(fields, "CFBundleVersion") ?? "—";
			string bundle = Value(fields, "CFBundleIdentifier") ?? Value(store, "softwareVersionBundleId") ?? "";
			string fullName = info.FullName;
			int length = "Info.plist".Length;
			string prefix = fullName.Substring(0, fullName.Length - length);
			return new IpaPackageInfo(name, version, bundle, ReadIcon(archive, prefix, fields));
		}
		catch (Exception ex) when (((ex is IOException || ex is InvalidDataException || ex is FormatException || ex is DllNotFoundException || ex is EntryPointNotFoundException) ? 1 : 0) != 0)
		{
			return new IpaPackageInfo(fallback, "—", "", null);
		}
	}

	private static Dictionary<string, XElement> ReadFields(ZipArchiveEntry? entry)
	{
		if (entry == null || entry.Length > 4194304)
		{
			return new Dictionary<string, XElement>(StringComparer.Ordinal);
		}
		using Stream stream = entry.Open();
		using MemoryStream memory = new MemoryStream();
		stream.CopyTo(memory);
		byte[] array = memory.ToArray();
        if (array.AsSpan().StartsWith("<?xml"u8) || array.AsSpan().StartsWith("<plist"u8))
            return Dictionary(XDocument.Parse(Encoding.UTF8.GetString(array)).Root?.Element("dict"));
		if (Native.plist_from_memory(array, (uint)array.Length, out var plist, IntPtr.Zero) != 0 || plist == IntPtr.Zero)
		{
			return new Dictionary<string, XElement>(StringComparer.Ordinal);
		}
		try
		{
			if (Native.plist_to_xml(plist, out var xmlPointer, out var xmlLength) != 0 || xmlPointer == IntPtr.Zero)
			{
				return new Dictionary<string, XElement>(StringComparer.Ordinal);
			}
			try
			{
				byte[] xmlBytes = new byte[xmlLength];
				Marshal.Copy(xmlPointer, xmlBytes, 0, xmlBytes.Length);
				return Dictionary(XDocument.Parse(Encoding.UTF8.GetString(xmlBytes)).Root?.Element("dict"));
			}
			finally
			{
				Native.plist_mem_free(xmlPointer);
			}
		}
		finally
		{
			Native.plist_free(plist);
		}
	}

	private static Dictionary<string, XElement> Dictionary(XElement? dict)
	{
		Dictionary<string, XElement> values = new Dictionary<string, XElement>(StringComparer.Ordinal);
		if (dict == null)
		{
			return values;
		}
		XElement[] elements = dict.Elements().ToArray();
		for (int i = 0; i + 1 < elements.Length; i += 2)
		{
			if (elements[i].Name.LocalName == "key")
			{
				values[elements[i].Value] = elements[i + 1];
			}
		}
		return values;
	}

	private static string? Value(IReadOnlyDictionary<string, XElement> fields, string key)
	{
		if (!fields.TryGetValue(key, out var value) || !(value.Name.LocalName == "string") || string.IsNullOrWhiteSpace(value.Value))
		{
			return null;
		}
		return value.Value;
	}

    private static byte[]? ReadIcon(ZipArchive archive, string prefix, IReadOnlyDictionary<string, XElement> fields)
    {
        // Inspect bounded headers, then load only the highest-resolution candidate.
        var candidates = archive.Entries.Where(entry => entry.Length is > 0 and <= 8388608 &&
            (entry.FullName is "iTunesArtwork" or "iTunesArtwork.png" ||
             entry.FullName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
             !entry.FullName[prefix.Length..].Contains('/') &&
             entry.FullName.EndsWith(".png", StringComparison.OrdinalIgnoreCase) &&
             entry.Name.Contains("Icon", StringComparison.OrdinalIgnoreCase))).Take(128);
        ZipArchiveEntry? best = null; long bestArea = 0;
        foreach (var entry in candidates)
        {
            using var stream = entry.Open();
            byte[] header = new byte[(int)Math.Min(entry.Length, 65536)];
            int read = 0, count;
            while (read < header.Length && (count = stream.Read(header, read, header.Length - read)) > 0) read += count;
            var size = RiftManager.Core.ImageQuality.PixelSize(header.AsSpan(0, read));
            long area = (long)size.Width * size.Height;
            if (area > bestArea) { best = entry; bestArea = area; }
        }
        if (best is null) return null;
        using var content = best.Open(); using var memory = new MemoryStream(); content.CopyTo(memory); return memory.ToArray();
    }
}
