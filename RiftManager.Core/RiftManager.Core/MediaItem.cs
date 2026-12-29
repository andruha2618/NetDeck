namespace RiftManager.Core;

public sealed record MediaItem(AfcItem File, bool IsVideo, bool IsPortablePhoto = false)
{
	public string Name => File.Name;

	public string SizeText => File.SizeText;

	public string Kind
	{
		get
		{
			if (!IsVideo)
			{
				return "Фото";
			}
			return "Видео";
		}
	}
}
