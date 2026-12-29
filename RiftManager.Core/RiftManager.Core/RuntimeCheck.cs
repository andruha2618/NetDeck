using System;
using System.Linq;
using Microsoft.Win32;

namespace RiftManager.Core;

public static class RuntimeCheck
{
	private static readonly string[] DeviceTools = new string[7] { "idevice_id.exe", "ideviceinfo.exe", "ideviceinstaller.exe", "idevicebackup2.exe", "libimobiledevice-1.0.dll", "libplist-2.0.dll", "zlib1.dll" };

	public static RuntimeState Inspect()
	{
		string[] missing = DeviceTools.Where((string name) => !ToolPaths.Exists(name)).ToArray();
		bool driver;
		try
		{
			driver = OperatingSystem.IsWindows() && (Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Services\\Apple Mobile Device Service") != null || Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Services\\AppleMobileDeviceService") != null);
		}
		catch
		{
			driver = false;
		}
		return new RuntimeState(ToolPaths.Exists("NetDeckAuth.exe") && ToolPaths.Exists("NativeAuthManifest.json"), missing.Length == 0, driver, missing);
	}
}
