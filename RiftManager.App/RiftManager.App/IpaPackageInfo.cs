namespace RiftManager.App;

internal sealed record IpaPackageInfo(string Name, string Version, string BundleId, byte[]? Icon);
