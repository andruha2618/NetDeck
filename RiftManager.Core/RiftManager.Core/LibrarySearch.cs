using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace RiftManager.Core;

public static class LibrarySearch
{
	public static IReadOnlyList<StoreApp> Filter(IReadOnlyList<StoreApp> library, string? query)
	{
		string[] words = (query ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
		if (words.Length == 0)
		{
			return library;
		}
		CompareInfo compare = CultureInfo.CurrentCulture.CompareInfo;
		return library.Where((StoreApp app) => words.All((string word) => new string[4]
		{
			app.Name,
			app.BundleId,
			app.Developer,
			app.AdamId.ToString(CultureInfo.InvariantCulture)
		}.Any((string value) => compare.IndexOf(value ?? "", word, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0))).ToArray();
	}
}
