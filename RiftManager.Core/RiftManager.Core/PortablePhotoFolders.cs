using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace RiftManager.Core;

public static class PortablePhotoFolders
{
	public static T? FindRoot<T>(T deviceFolder, Func<T, IEnumerable<PhotoFolder<T>>> children, CancellationToken ct) where T : class
	{
		List<PhotoFolder<T>> top = Read(deviceFolder);
		foreach (PhotoFolder<T> folder in top)
		{
			if (IsDcim(folder.Name))
			{
				return folder.Value;
			}
		}
		foreach (PhotoFolder<T> storage in top)
		{
			ct.ThrowIfCancellationRequested();
			List<PhotoFolder<T>> nested = Read(storage.Value);
			PhotoFolder<T> dcim = nested.FirstOrDefault((PhotoFolder<T> f) => IsDcim(f.Name));
			if (dcim != null)
			{
				return dcim.Value;
			}
			if (IsStorage(storage.Name) || nested.Any((PhotoFolder<T> f) => IsPhotoBucket(f.Name)))
			{
				return storage.Value;
			}
			foreach (PhotoFolder<T> item in nested)
			{
				PhotoFolder<T> deepDcim = Read(item.Value).FirstOrDefault((PhotoFolder<T> f) => IsDcim(f.Name));
				if (deepDcim != null)
				{
					return deepDcim.Value;
				}
			}
		}
		if (top.Any((PhotoFolder<T> f) => IsPhotoBucket(f.Name)))
		{
			return deviceFolder;
		}
		return null;
		List<PhotoFolder<T>> Read(T value)
		{
			ct.ThrowIfCancellationRequested();
			return children(value).ToList();
		}
	}

	private static bool IsDcim(string name)
	{
		return name.Equals("DCIM", StringComparison.OrdinalIgnoreCase);
	}

	private static bool IsStorage(string name)
	{
		if (!name.Contains("storage", StringComparison.OrdinalIgnoreCase) && !name.Contains("внутрен", StringComparison.OrdinalIgnoreCase))
		{
			return name.Contains("хранилище", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	private static bool IsPhotoBucket(string name)
	{
		if (name.Length < 6 || !name.StartsWith("20", StringComparison.Ordinal) || !name.Take(6).All(char.IsDigit))
		{
			if (name.Length >= 3 && name.Take(3).All(char.IsDigit))
			{
				return name.Contains("APPLE", StringComparison.OrdinalIgnoreCase);
			}
			return false;
		}
		return true;
	}
}
