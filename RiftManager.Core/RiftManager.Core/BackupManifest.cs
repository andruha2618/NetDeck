using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Xml;
using System.Xml.Linq;
namespace RiftManager.Core;
/// <summary>Reads backup metadata only. Never decrypts or modifies an iPhone backup.</summary>
public static class BackupManifest
{
    public static bool? IsEncrypted(string path) => Boolean(Read(path), "IsEncrypted");
    public static string? SnapshotState(string path) => Field(Read(path), "SnapshotState")?.Value;
    private static XElement? Field(XDocument document, string key)
    {
        var elements = document.Root?.Element("dict")?.Elements();
        if (elements is null) return null;
        using var iterator = elements.GetEnumerator();
        while (iterator.MoveNext()) { var name = iterator.Current; if (!iterator.MoveNext()) break; if (name.Name == "key" && name.Value == key) return iterator.Current; }
        return null;
    }
    private static bool? Boolean(XDocument document, string key) => Field(document, key)?.Name.LocalName switch { "true" => true, "false" => false, _ => null };
    public static XDocument Read(string path)
    {
        var info = new FileInfo(path);
        if (!info.Exists || info.Length is 0 or > 8388608) throw new InvalidDataException("Некорректный файл метаданных резервной копии.");
        byte[] bytes = File.ReadAllBytes(path);
        if (bytes.AsSpan().StartsWith("bplist"u8))
        {
            if (Native.plist_from_memory(bytes, (uint)bytes.Length, out nint plist, 0) != 0 || plist == 0) throw new InvalidDataException("Не удалось прочитать метаданные резервной копии.");
            try
            {
                if (Native.plist_to_xml(plist, out nint xml, out uint size) != 0 || xml == 0) throw new InvalidDataException("Не удалось прочитать метаданные резервной копии.");
                try { if (size > 16 * 1024 * 1024) throw new InvalidDataException("Метаданные резервной копии слишком велики."); bytes = new byte[size]; Marshal.Copy(xml, bytes, 0, bytes.Length); }
                finally { Native.plist_mem_free(xml); }
            }
            finally { Native.plist_free(plist); }
        }
        using var input = new MemoryStream(bytes);
        using var reader = XmlReader.Create(input, new XmlReaderSettings { XmlResolver = null, DtdProcessing = DtdProcessing.Ignore, MaxCharactersInDocument = 16 * 1024 * 1024 });
        return XDocument.Load(reader);
    }
    public static bool? ParseDeviceEncryptionState(string value) => value.Trim().ToLowerInvariant() switch { "true" or "1" => true, "false" or "0" => false, _ => null };
    private static class Native
    {
        [DllImport("libplist-2.0.dll", CallingConvention = CallingConvention.Cdecl)] internal static extern int plist_from_memory(byte[] data, uint length, out nint plist, nint format);
        [DllImport("libplist-2.0.dll", CallingConvention = CallingConvention.Cdecl)] internal static extern int plist_to_xml(nint plist, out nint xml, out uint length);
        [DllImport("libplist-2.0.dll", CallingConvention = CallingConvention.Cdecl)] internal static extern void plist_mem_free(nint memory);
        [DllImport("libplist-2.0.dll", CallingConvention = CallingConvention.Cdecl)] internal static extern void plist_free(nint plist);
    }
}
