using System;
using System.Buffers.Binary;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace RiftManager.Core;

public static class ImageQuality
{
    public const int IconPixels = 256;

    public static string? ArtworkUrl(JsonElement item)
    {
        if (item.ValueKind != JsonValueKind.Object) return null;
        foreach (string name in new[] { "artworkUrl512", "artworkUrl100", "artworkURL", "artworkUrl60" })
            if (item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String &&
                Uri.TryCreate(value.GetString(), UriKind.Absolute, out var uri) && uri.Scheme == "https" && uri.UserInfo.Length == 0)
                return uri.AbsoluteUri;
        return null;
    }

    public static string LargerArtworkUrl(string original)
    {
        if (!Uri.TryCreate(original, UriKind.Absolute, out var uri) || uri.Scheme != "https" || uri.UserInfo.Length != 0 ||
            !uri.Host.EndsWith(".mzstatic.com", StringComparison.OrdinalIgnoreCase)) return original;
        int slash = uri.AbsolutePath.LastIndexOf('/');
        var match = Regex.Match(uri.AbsolutePath[(slash + 1)..], @"^(\d+)x(\d+)([a-z0-9-]*\.(?:png|jpe?g|webp))$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!match.Success || !int.TryParse(match.Groups[1].Value, out int width) || !int.TryParse(match.Groups[2].Value, out int height) || width >= 512 || height >= 512)
            return original;
        return new UriBuilder(uri) { Path = uri.AbsolutePath[..(slash + 1)] + "512x512" + match.Groups[3].Value }.Uri.AbsoluteUri;
    }

    public static int DecodePixels(double logicalWidth, double dpiScale, int sourceWidth)
    {
        if (!double.IsFinite(logicalWidth) || logicalWidth <= 0 || !double.IsFinite(dpiScale) || dpiScale <= 0 || sourceWidth <= 0)
            throw new ArgumentOutOfRangeException(nameof(logicalWidth));
        return (int)Math.Min(sourceWidth, Math.Min(1024, Math.Ceiling(logicalWidth * dpiScale)));
    }

    public static (int X, int Y, int Width, int Height) FillCrop(int width, int height, double targetWidth, double targetHeight)
    {
        if (width <= 0 || height <= 0 || !double.IsFinite(targetWidth) || !double.IsFinite(targetHeight) || targetWidth <= 0 || targetHeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(width));
        double ratio = targetWidth / targetHeight;
        if ((double)width / height > ratio)
        {
            int croppedWidth = Math.Clamp((int)Math.Floor(height * ratio), 1, width);
            return ((width - croppedWidth) / 2, 0, croppedWidth, height);
        }
        int croppedHeight = Math.Clamp((int)Math.Floor(width / ratio), 1, height);
        return (0, (height - croppedHeight) / 2, width, croppedHeight);
    }

    // Header inspection only; the Windows decoder validates the actual pixels.
    public static (int Width, int Height) PixelSize(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length >= 24 && bytes[..8].SequenceEqual(new byte[] {137,80,78,71,13,10,26,10}) && bytes.Slice(12,4).SequenceEqual("IHDR"u8))
        {
            uint width = BinaryPrimitives.ReadUInt32BigEndian(bytes.Slice(16,4));
            uint height = BinaryPrimitives.ReadUInt32BigEndian(bytes.Slice(20,4));
            return width > 0 && height > 0 && width <= int.MaxValue && height <= int.MaxValue ? ((int)width,(int)height) : (0,0);
        }
        if (bytes.Length < 4 || bytes[0] != 0xff || bytes[1] != 0xd8) return (0,0);
        int offset = 2;
        while (offset + 4 <= bytes.Length)
        {
            if (bytes[offset++] != 0xff) continue;
            while (offset < bytes.Length && bytes[offset] == 0xff) offset++;
            if (offset >= bytes.Length) break;
            byte marker = bytes[offset++];
            if (marker is 0xda or 0xd9) break;
            if (marker is 0x01 or >= 0xd0 and <= 0xd7) continue;
            if (offset + 2 > bytes.Length) break;
            int length = BinaryPrimitives.ReadUInt16BigEndian(bytes.Slice(offset,2));
            if (length < 2 || offset + length > bytes.Length) break;
            if (marker is >= 0xc0 and <= 0xcf && marker is not (0xc4 or 0xc8 or 0xcc) && length >= 8)
                return (BinaryPrimitives.ReadUInt16BigEndian(bytes.Slice(offset+5,2)),BinaryPrimitives.ReadUInt16BigEndian(bytes.Slice(offset+3,2)));
            offset += length;
        }
        return (0,0);
    }
}
