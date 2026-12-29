using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Xml;
using System.Xml.Linq;
namespace RiftManager.Core;

public sealed record IpaValidation(string BundleId, string Name, string Version, string MinimumOS, long ExpandedBytes);
/// <summary>Reads the archive without extracting it. Validates all entry CRCs before handing an IPA to USB tools.</summary>
public static class IpaValidator
{
    private const long MaximumExpandedBytes = 32L * 1024 * 1024 * 1024;
    private static readonly uint[] CrcTable = BuildTable();
    public static IpaValidation Validate(string path, string? systemVersion = null, string? expectedBundleId = null, CancellationToken cancellationToken = default)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var archive = new ZipArchive(file, ZipArchiveMode.Read);
        if (archive.Entries.Count is 0 or > 200000) throw new InvalidDataException("IPA пуст или содержит слишком много файлов.");
        var names = new HashSet<string>(StringComparer.Ordinal);
        long expanded = 0;
        foreach (var entry in archive.Entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!names.Add(entry.FullName) || entry.FullName.StartsWith('/') || entry.FullName.Contains('\\') || entry.FullName.Split('/').Any(p => p is ".." or "."))
                throw new InvalidDataException("IPA содержит неоднозначные или недопустимые пути.");
            expanded = checked(expanded + entry.Length);
            if (expanded > MaximumExpandedBytes) throw new InvalidDataException("Распакованный IPA превышает безопасный предел 32 ГБ.");
        }
        var infos = archive.Entries.Where(e => e.FullName.StartsWith("Payload/", StringComparison.Ordinal) && e.FullName.EndsWith(".app/Info.plist", StringComparison.Ordinal) && e.FullName.Count(c => c == '/') == 2).ToArray();
        if (infos.Length != 1 || infos[0].Length is 0 or > 4194304) throw new InvalidDataException("Не найден единственный основной пакет приложения в Payload.");
        var fields = ReadPlist(infos[0]);
        string bundle = Value(fields, "CFBundleIdentifier"), executable = Value(fields, "CFBundleExecutable"), minOS = Value(fields, "MinimumOSVersion");
        if (string.IsNullOrWhiteSpace(bundle) || bundle.Length > 255 || bundle.Any(char.IsWhiteSpace)) throw new InvalidDataException("В IPA отсутствует корректный Bundle ID.");
        if (!string.IsNullOrEmpty(expectedBundleId) && !bundle.Equals(expectedBundleId, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Bundle ID IPA не соответствует выбранному приложению.");
        if (string.IsNullOrWhiteSpace(executable) || executable.IndexOfAny(new[] {'/', '\\'}) >= 0) throw new InvalidDataException("В IPA не указан исполняемый файл.");
        string prefix = infos[0].FullName[..^"Info.plist".Length];
        var binary = archive.GetEntry(prefix + executable);
        if (binary is null || binary.Length < 4) throw new InvalidDataException("В IPA отсутствует исполняемый файл приложения.");
        using (var stream = binary.Open())
        {
            Span<byte> header = stackalloc byte[4]; stream.ReadExactly(header);
            uint magic = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(header);
            if (magic is not (0xfeedface or 0xfeedfacf or 0xcefaedfe or 0xcffaedfe or 0xbebafeca or 0xcafebabe or 0xbfbafeca or 0xcafebabf))
                throw new InvalidDataException("Исполняемый файл IPA не является Mach-O.");
        }
        if (System.Version.TryParse(minOS, out var minimum) && System.Version.TryParse(systemVersion, out var installed) && new System.Version(minimum.Major, minimum.Minor, Math.Max(0, minimum.Build), Math.Max(0, minimum.Revision)) > new System.Version(installed.Major, installed.Minor, Math.Max(0, installed.Build), Math.Max(0, installed.Revision)))
            throw new InvalidDataException($"Для приложения нужна iOS {minOS} или новее. На iPhone установлена iOS {systemVersion}.");
        byte[] buffer = new byte[128 * 1024];
        foreach (var entry in archive.Entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (entry.FullName.EndsWith('/')) continue;
            uint crc = uint.MaxValue; long bytes = 0;
            using var stream = entry.Open();
            int read;
            while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
            {
                cancellationToken.ThrowIfCancellationRequested(); bytes += read;
                if (bytes > entry.Length) throw new InvalidDataException("Файл внутри IPA превышает заявленный размер.");
                for (int i = 0; i < read; i++) crc = CrcTable[(crc ^ buffer[i]) & 255] ^ (crc >> 8);
            }
            if (bytes != entry.Length || ~crc != entry.Crc32) throw new InvalidDataException("IPA повреждён: проверка целостности не пройдена. Скачайте файл заново.");
        }
        string name = Value(fields, "CFBundleDisplayName"); if (name.Length == 0) name = Value(fields, "CFBundleName");
        return new(bundle, name.Length == 0 ? Path.GetFileNameWithoutExtension(path) : name, Value(fields, "CFBundleShortVersionString"), minOS, expanded);
    }
    private static string Value(IReadOnlyDictionary<string,string> fields, string key) => fields.TryGetValue(key, out string? value) ? value : "";
    private static Dictionary<string,string> ReadPlist(ZipArchiveEntry entry)
    {
        using var input = entry.Open(); using var memory = new MemoryStream(); input.CopyTo(memory); byte[] data = memory.ToArray();
        if (data.AsSpan().StartsWith("bplist"u8))
        {
            try
            {
                if (Native.plist_from_memory(data, (uint)data.Length, out nint plist, 0) != 0 || plist == 0) throw new InvalidDataException("Не удалось прочитать Info.plist.");
                try
                {
                    if (Native.plist_to_xml(plist, out nint xml, out uint length) != 0 || xml == 0) throw new InvalidDataException("Не удалось прочитать Info.plist.");
                    try { if (length > 8 * 1024 * 1024) throw new InvalidDataException("Info.plist слишком велик."); data = new byte[length]; Marshal.Copy(xml, data, 0, data.Length); }
                    finally { Native.plist_mem_free(xml); }
                }
                finally { Native.plist_free(plist); }
            }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException) { throw new IOException("Компонент чтения IPA недоступен. Полностью распакуйте NetDeck перед запуском.", ex); }
        }
        using var xmlInput = new MemoryStream(data);
        using var reader = XmlReader.Create(xmlInput, new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null, MaxCharactersInDocument = 8 * 1024 * 1024 });
        var children = XDocument.Load(reader).Root?.Element("dict")?.Elements().ToArray() ?? throw new InvalidDataException("В Info.plist нет словаря приложения.");
        var fields = new Dictionary<string,string>(StringComparer.Ordinal);
        for (int i = 0; i + 1 < children.Length; i += 2)
            if (children[i].Name == "key" && children[i + 1].Name == "string" && !fields.TryAdd(children[i].Value, children[i + 1].Value)) throw new InvalidDataException("Info.plist содержит повторяющиеся поля.");
        return fields;
    }
    private static uint[] BuildTable()
    {
        var table = new uint[256];
        for (uint i = 0; i < table.Length; i++) { uint value = i; for (int bit = 0; bit < 8; bit++) value = (value & 1) != 0 ? 0xedb88320 ^ (value >> 1) : value >> 1; table[i] = value; }
        return table;
    }
    private static class Native
    {
        [DllImport("libplist-2.0.dll", CallingConvention = CallingConvention.Cdecl)] internal static extern int plist_from_memory(byte[] data, uint length, out nint plist, nint format);
        [DllImport("libplist-2.0.dll", CallingConvention = CallingConvention.Cdecl)] internal static extern int plist_to_xml(nint plist, out nint xml, out uint length);
        [DllImport("libplist-2.0.dll", CallingConvention = CallingConvention.Cdecl)] internal static extern void plist_mem_free(nint memory);
        [DllImport("libplist-2.0.dll", CallingConvention = CallingConvention.Cdecl)] internal static extern void plist_free(nint plist);
    }
}
