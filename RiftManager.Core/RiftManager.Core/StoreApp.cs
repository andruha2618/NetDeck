namespace RiftManager.Core;

public sealed record StoreApp(long AdamId, string Name, string BundleId, string Developer, decimal? Price = null, bool KnownOwned = false, string? ArtworkUrl = null)
{
	public string DisplayName
	{
		get
		{
			if (!string.IsNullOrWhiteSpace(Developer))
			{
				return Name + " · " + Developer;
			}
			return Name;
		}
	}
}
