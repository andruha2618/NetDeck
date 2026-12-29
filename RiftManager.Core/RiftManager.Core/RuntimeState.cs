using System.Collections.Generic;

namespace RiftManager.Core;

public sealed record RuntimeState(bool StoreAvailable, bool DeviceToolsAvailable, bool AppleDriverDetected, IReadOnlyList<string> MissingTools)
{
	public bool DevicesReady
	{
		get
		{
			if (DeviceToolsAvailable)
			{
				return AppleDriverDetected;
			}
			return false;
		}
	}
}
