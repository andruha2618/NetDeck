using System;
using System.Runtime.InteropServices;
using System.Text;

namespace RiftManager.Core;

internal static class NativeOutputDecoder
{
	private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

	public static string Decode(byte[] bytes)
	{
		try
		{
			return StrictUtf8.GetString(bytes);
		}
		catch (DecoderFallbackException)
		{
			Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
			return Encoding.GetEncoding((int)(OperatingSystem.IsWindows() ? GetACP() : 1252)).GetString(bytes);
		}
	}

	[DllImport("kernel32.dll")]
	private static extern uint GetACP();
}
