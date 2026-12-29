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
			if (OperatingSystem.IsWindows())
            {
                using var first = Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Services\\Apple Mobile Device Service");
                using var second = Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Services\\AppleMobileDeviceService");
                driver = first != null || second != null;
            }
            else driver = false;
		}
		catch
		{
			driver = false;
		}
		return new RuntimeState(ToolPaths.Exists("NetDeckAuth.exe") && ToolPaths.Exists("NativeAuthManifest.json"), missing.Length == 0, driver, missing);
	}
}
