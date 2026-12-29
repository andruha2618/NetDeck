using System;
using System.Collections.Generic;
using System.Linq;

namespace RiftManager.Core;

public sealed class SelectedDeviceState
{
	private IReadOnlyList<RiftDevice> _devices = Array.Empty<RiftDevice>();

	public IReadOnlyList<RiftDevice> Devices => _devices;

	public RiftDevice? Current { get; private set; }

	public event Action<RiftDevice?>? Changed;

	public void UpdateDevices(IReadOnlyList<RiftDevice> devices)
	{
		_devices = devices;
		Select(devices.FirstOrDefault((RiftDevice device) => device.Udid == Current?.Udid) ?? devices.FirstOrDefault());
	}

	public void Select(RiftDevice? device)
	{
		RiftDevice selected = (((object)device == null) ? null : _devices.FirstOrDefault((RiftDevice item) => item.Udid == device.Udid));
		if (Current?.Udid == selected?.Udid)
		{
			Current = selected;
			return;
		}
		Current = selected;
		Changed?.Invoke(selected);
	}
}
