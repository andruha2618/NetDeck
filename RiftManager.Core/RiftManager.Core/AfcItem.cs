using System;

namespace RiftManager.Core;

public sealed record AfcItem(string Name, string Path, bool IsDirectory, long Size, DateTimeOffset? Modified = null)
{
	public string Kind
	{
		get
		{
			if (!IsDirectory)
			{
				return "Файл";
			}
			return "Папка";
		}
	}

	public string SizeText
	{
		get
		{
			if (!IsDirectory)
			{
				return $"{Size:N0} Б";
			}
			return "—";
		}
	}

	public string ModifiedText => Modified?.ToLocalTime().ToString("dd.MM.yyyy HH:mm") ?? "—";
}
