using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace RiftManager.Core;

public sealed class DeviceService(ToolRunner runner)
{
    private readonly SemaphoreSlim _applicationGate = new(1, 1);
	public async Task<IReadOnlyList<string>> GetConnectedIdsAsync(CancellationToken ct = default(CancellationToken))
	{
		ToolResult result = await runner.RunAsync("idevice_id.exe", new _003C_003Ez__ReadOnlySingleElementList<string>("-l"), null, ct);
		if (!result.Success)
		{
			throw new IOException("Не удалось обнаружить устройства: " + result.Output.Trim());
		}
		return (from id in result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
			where id.Length >= 8 && !id.Contains(' ')
			select id).ToArray();
	}

	public async Task<IReadOnlyList<RiftDevice>> GetDevicesAsync(CancellationToken ct = default(CancellationToken))
	{
		List<RiftDevice> devices = new List<RiftDevice>();
		foreach (string item in await GetConnectedIdsAsync(ct))
		{
			string id = item;
			List<RiftDevice> list = devices;
			string udid = id;
			List<RiftDevice> list2 = list;
			string udid2 = udid;
			list2.Add(new RiftDevice(udid2, await Value("DeviceName"), await Value("ProductType"), await Value("ProductVersion")));
			async Task<string> Value(string key)
			{
				ToolResult result = await runner.RunAsync("ideviceinfo.exe", new _003C_003Ez__ReadOnlyArray<string>(new string[4] { "-u", id, "-k", key }), null, ct);
				return result.Success ? result.Output.Trim() : "—";
			}
		}
		return devices;
	}

	public async Task InstallAsync(RiftDevice device, string ipaPath, Action<string>? progress, CancellationToken ct)
	{
		if (!File.Exists(ipaPath) || !string.Equals(Path.GetExtension(ipaPath), ".ipa", StringComparison.OrdinalIgnoreCase))
		{
			throw new FileNotFoundException("Выберите существующий IPA-файл.", ipaPath);
		}
        progress?.Invoke("Проверка целостности IPA…");
        await Task.Run(() => IpaValidator.Validate(ipaPath, device.SystemVersion, cancellationToken: ct), ct);
        await _applicationGate.WaitAsync(ct);
        try
        {
		ToolResult result = await runner.RunAsync("ideviceinstaller.exe", new _003C_003Ez__ReadOnlyArray<string>(new string[4] { "-u", device.Udid, "-i", ipaPath }), progress, ct);
		if (!result.Success)
		{
			throw new IOException("Установка не выполнена: " + result.Output.Trim());
		}
        }
        finally { _applicationGate.Release(); }
	}

    public async Task UninstallAsync(RiftDevice device, string bundleId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(bundleId) || bundleId.Length > 255 || bundleId.Any(char.IsWhiteSpace)) throw new ArgumentException("Некорректный Bundle ID.");
        await _applicationGate.WaitAsync(ct);
        try
        {
        var result = await runner.RunAsync("ideviceinstaller.exe", new[] { "-u", device.Udid, "-U", bundleId }, cancellationToken: ct);
        if (!result.Success) throw new IOException("Удаление не выполнено: " + result.Output.Trim());
        }
        finally { _applicationGate.Release(); }
    }

	public async Task<DeviceTelemetry> GetTelemetryAsync(RiftDevice device, CancellationToken ct = default(CancellationToken))
	{
		Task<long?> totalTask = ReadNumberAsync("com.apple.disk_usage", "TotalDiskCapacity");
		Task<long?> freeTask = ReadNumberAsync("com.apple.disk_usage", "AmountDataAvailable");
		Task<long?> batteryTask = ReadNumberAsync("com.apple.mobile.battery", "BatteryCurrentCapacity");
		await Task.WhenAll<long?>(totalTask, freeTask, batteryTask);
		long? total = await totalTask;
		long? free = await freeTask;
		long? battery = await batteryTask;
		if (!total.HasValue || total.GetValueOrDefault() <= 0 || (free.HasValue && free.GetValueOrDefault() < 0) || free > total)
		{
			total = await ReadNumberAsync("com.apple.disk_usage", "TotalDataCapacity");
			free = await ReadNumberAsync("com.apple.disk_usage", "TotalDataAvailable");
		}
		long? totalBytes = total;
		long? freeBytes = free;
		int? batteryPercent;
		if (battery.HasValue)
		{
			long valueOrDefault = battery.GetValueOrDefault();
			if (valueOrDefault >= 0 && valueOrDefault <= 100)
			{
				batteryPercent = (int?)battery;
				goto IL_0425;
			}
		}
		batteryPercent = null;
		goto IL_0425;
		IL_0425:
		return new DeviceTelemetry(totalBytes, freeBytes, batteryPercent);
		async Task<long?> ReadNumberAsync(string domain, string key)
		{
			ToolResult result = await runner.RunAsync("ideviceinfo.exe", new string[6] { "-u", device.Udid, "-q", domain, "-k", key }, null, ct);
			if (!result.Success)
			{
				return null;
			}
			long parsed;
			return long.TryParse(result.Output.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed) ? new long?(parsed) : ((long?)null);
		}
	}

	public async Task<IReadOnlyList<InstalledApp>> GetInstalledAppsAsync(RiftDevice device, CancellationToken ct = default(CancellationToken))
	{
		ToolResult result = await runner.RunAsync("ideviceinstaller.exe", new _003C_003Ez__ReadOnlyArray<string>(new string[5] { "-u", device.Udid, "-l", "-o", "xml" }), null, ct);
		if (!result.Success)
		{
			throw new IOException("Не удалось прочитать приложения устройства: " + result.Output.Trim());
		}
		return ParseInstalledApps(result.Output);
	}

	public static IReadOnlyList<InstalledApp> ParseInstalledApps(string output)
	{
		int xmlStart = output.IndexOf("<?xml", StringComparison.Ordinal);
		if (xmlStart < 0)
		{
			xmlStart = output.IndexOf("<plist", StringComparison.Ordinal);
		}
		if (xmlStart < 0)
		{
			throw new FormatException("ideviceinstaller не вернул список приложений в формате plist.");
		}
		int num = xmlStart;
		XDocument xDocument = XDocument.Parse(output.Substring(num, output.Length - num));
		List<InstalledApp> apps = new List<InstalledApp>();
		foreach (XElement item in xDocument.Descendants("dict"))
		{
			XElement[] children = item.Elements().ToArray();
			string bundle = Value("CFBundleIdentifier");
			if (string.IsNullOrWhiteSpace(bundle))
			{
				continue;
			}
			long? adamId = null;
			foreach (XElement item2 in children.Where((XElement element) => element.Name.LocalName == "key" && (element.Value == "iTunesMetadata" || element.Value == "itemId")))
			{
				XElement metadata = item2.ElementsAfterSelf().FirstOrDefault();
				if (long.TryParse((item2.Value == "itemId") ? metadata?.Value : metadata?.Descendants("key").FirstOrDefault((XElement element) => element.Value == "itemId")?.ElementsAfterSelf().FirstOrDefault()?.Value, out var parsed) && parsed > 0)
				{
					adamId = parsed;
					break;
				}
			}
			apps.Add(new InstalledApp(Value("CFBundleDisplayName") ?? Value("CFBundleName") ?? bundle, bundle, Value("CFBundleShortVersionString") ?? Value("CFBundleVersion") ?? "—", adamId));
			string? Value(string key)
			{
				for (int index = 0; index + 1 < children.Length; index++)
				{
					if (children[index].Name.LocalName == "key" && children[index].Value == key)
					{
						return children[index + 1].Value;
					}
				}
				return null;
			}
		}
		return apps.OrderBy((InstalledApp a) => a.Name).ToArray();
	}
}
