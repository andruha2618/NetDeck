namespace RiftManager.Core;

public sealed record InstalledApp(string Name, string BundleId, string Version, long? AdamId = null)
{
	public string DisplayName => $"{Name} · {Version} · {BundleId}";
}
