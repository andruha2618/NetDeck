using System;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace RiftManager.Core;

public static class InstallProgress
{
	private static readonly Regex Percent = new Regex("(?<![\\d.])([0-9]{1,3}(?:\\.[0-9]+)?)\\s*%", RegexOptions.Compiled | RegexOptions.CultureInvariant);

	public static double? ReadPercent(string line)
	{
		if (line.Length > 65536)
		{
			return null;
		}
		string text = line.Trim();
		if (text.StartsWith("{", StringComparison.Ordinal))
		{
			try
			{
				using JsonDocument json = JsonDocument.Parse(text);
				string[] array = new string[3] { "PercentComplete", "percentComplete", "percent" };
				foreach (string key in array)
				{
					if (json.RootElement.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out var number) && number >= 0.0 && number <= 100.0)
					{
						return number;
					}
				}
			}
			catch (JsonException)
			{
			}
			return null;
		}
		Match match = Percent.Match(text);
		if (!match.Success || !double.TryParse(match.Groups[1].Value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var percent) || !(percent <= 100.0))
		{
			return null;
		}
		return percent;
	}
}
