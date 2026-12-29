namespace RiftManager.Core;

public sealed record DeviceTelemetry(long? TotalBytes, long? FreeBytes, int? BatteryPercent)
{
	public bool HasStorage
	{
		get
		{
			long? totalBytes = TotalBytes;
			if (totalBytes.HasValue && totalBytes.GetValueOrDefault() > 0)
			{
				totalBytes = FreeBytes;
				if (totalBytes.HasValue && totalBytes.GetValueOrDefault() >= 0)
				{
					return FreeBytes <= TotalBytes;
				}
			}
			return false;
		}
	}

	public bool HasBattery
	{
		get
		{
			int? batteryPercent = BatteryPercent;
			if (batteryPercent.HasValue)
			{
				int valueOrDefault = batteryPercent.GetValueOrDefault();
				if (valueOrDefault >= 0)
				{
					return valueOrDefault <= 100;
				}
			}
			return false;
		}
	}
}
