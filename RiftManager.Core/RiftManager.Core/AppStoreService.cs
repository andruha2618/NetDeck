using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace RiftManager.Core;

public sealed class AppStoreService(ToolRunner runner) : IDisposable
{
	private readonly NetDeckAccountSession _native = new(new NetDeckAuthClient());






	private const string RiftTool = "ipatool-rift.exe";

	private const string SapTool = "rift-sap.exe";

	private const string LegacyTool = "ipatool.exe";

	private string _selectedTool = PreferredTool;

	private static bool RiftAvailable
	{
		get
		{
			if (ToolPaths.Exists("ipatool-rift.exe") && ToolPaths.Exists("libunicorn-rift.dll") && File.Exists(Path.Combine(ToolPaths.DirectoryPath, "sap-cache", "CommerceKit")) && File.Exists(Path.Combine(ToolPaths.DirectoryPath, "sap-cache", "CommerceCore")) && File.Exists(Path.Combine(ToolPaths.DirectoryPath, "sap-cache", "CoreFP")))
			{
				return File.Exists(Path.Combine(ToolPaths.DirectoryPath, "sap-cache", "CoreFP.icxs"));
			}
			return false;
		}
	}

	private static bool SapAvailable
	{
		get
		{
			if (ToolPaths.Exists("rift-sap.exe") && ToolPaths.Exists("sapsigner.exe") && ToolPaths.Exists("libunicorn.dll") && ToolPaths.Exists("ucworker.dll") && File.Exists(Path.Combine(ToolPaths.DirectoryPath, "sap-cache", "CommerceKit")) && File.Exists(Path.Combine(ToolPaths.DirectoryPath, "sap-cache", "CommerceCore")) && File.Exists(Path.Combine(ToolPaths.DirectoryPath, "sap-cache", "CoreFP")) && File.Exists(Path.Combine(ToolPaths.DirectoryPath, "sap-cache", "CoreFP.icxs")))
			{
				return File.Exists(Path.Combine(ToolPaths.DirectoryPath, "sap-cache", "storeagent"));
			}
			return false;
		}
	}

	private static string PreferredTool
	{
		get
		{
			if (!RiftAvailable)
			{
				if (!SapAvailable)
				{
					return "ipatool.exe";
				}
				return "rift-sap.exe";
			}
			return "ipatool-rift.exe";
		}
	}

	private string SelectedTool
	{
		get
		{
			string text = (ToolPaths.Exists(_selectedTool) ? _selectedTool : PreferredTool);
			LogBackend(text);
			return text;
		}
	}

	private static void LogBackend(string tool)
	{
		string text;
		if (tool == "ipatool-rift.exe")
		{
			text = "App Store backend: ipatool-rift";
		}
		else
		{
			text = ((!(tool == "rift-sap.exe")) ? "App Store backend: legacy ipatool fallback" : "App Store backend: Rift SAP fallback");
		}
		RiftLog.Info(text);
	}

	public Task LoginAsync(string email, string password, Func<Task<string?>> requestCode, Action<string>? progress = null, CancellationToken ct = default)
    => _native.LoginAsync(email, password, requestCode, progress, ct);

    public Task<string?> GetAccountAsync(CancellationToken ct = default) => _native.GetAccountAsync(ct);
    public Task<string> GetCountryAsync(CancellationToken ct = default) => _native.GetCountryAsync(ct);

	public async Task LogoutAsync(CancellationToken ct = default(CancellationToken))
	{
		await ClearSavedSessionsAsync(ct);
	}

    // Old CLI credentials are never loaded as a NetDeck account session.
    public Task ClearSavedSessionsAsync(CancellationToken ct = default) => _native.LogoutAsync(ct);

	public async Task<IReadOnlyList<StoreApp>> SearchAsync(string term, CancellationToken ct = default(CancellationToken))
	{
		if (string.IsNullOrWhiteSpace(term))
		{
			return Array.Empty<StoreApp>();
		}
		ToolResult result = await runner.RunAsync(SelectedTool, new _003C_003Ez__ReadOnlyArray<string>(new string[9] { "--format", "json", "search", term, "--platform", "iphone", "--limit", "50", "--non-interactive" }), null, ct);
		if (!result.Success)
		{
			throw new IOException(result.Output.Trim());
		}
		return ParseApps(result.Output);
	}

    public Task<IReadOnlyList<StoreApp>> GetPurchasesAsync(CancellationToken ct = default, Func<IReadOnlyList<StoreApp>, int, Task>? onPage = null)
        => _native.GetPurchasesAsync(ct, onPage);

    public Task<IReadOnlyList<string>> ListVersionsAsync(long adamId, CancellationToken ct = default)
        => _native.ListVersionsAsync(adamId, ct);

    public Task<string> DownloadAsync(StoreApp app, string directory, bool acquireFreeLicense, Action<long, double, long?>? progress, CancellationToken ct, DownloadControl? control = null)
        => _native.DownloadAsync(app, directory, acquireFreeLicense, progress, ct, control);

    public void Dispose() => _native.Dispose();

	public static IReadOnlyList<StoreApp> ParseApps(string text)
	{
		using JsonDocument json = TryParse(text);
		if (json == null)
		{
			return Array.Empty<StoreApp>();
		}
		Dictionary<long, StoreApp> found = new Dictionary<long, StoreApp>();
		Visit(json.RootElement);
		return found.Values.ToArray();
		void Visit(JsonElement element)
		{
			if (element.ValueKind == JsonValueKind.Array)
			{
				foreach (JsonElement item3 in element.EnumerateArray())
				{
					Visit(item3);
				}
				return;
			}
			if (element.ValueKind == JsonValueKind.Object)
			{
				string rawId = FindString(element, "id", "adamId", "appId", "trackId");
				string name = FindString(element, "name", "trackName", "title");
				if (!long.TryParse(rawId, out var id) || id <= 0 || string.IsNullOrWhiteSpace(name))
				{
					foreach (JsonProperty item4 in element.EnumerateObject())
					{
						Visit(item4.Value);
					}
					return;
				}
				decimal? price = (decimal.TryParse(FindString(element, "price"), NumberStyles.Number, CultureInfo.InvariantCulture, out var parsedPrice) ? new decimal?(parsedPrice) : ((decimal?)null));
				found[id] = new StoreApp(id, name, FindString(element, "bundleIdentifier", "bundleId") ?? "", FindString(element, "artistName", "developer") ?? "", price, KnownOwned: false, ImageQuality.ArtworkUrl(element));
			}
		}
	}

	private static JsonDocument? TryParse(string text)
	{
		foreach (string line in Enumerable.Reverse(text.Split('\n')))
		{
			try
			{
				return JsonDocument.Parse(line);
			}
			catch (JsonException)
			{
			}
		}
		try
		{
			return JsonDocument.Parse(text);
		}
		catch (JsonException)
		{
			return null;
		}
	}

	private static string? FindString(JsonElement element, params string[] names)
	{
		if (element.ValueKind != JsonValueKind.Object)
		{
			return null;
		}
		foreach (JsonProperty property in element.EnumerateObject())
		{
			if (names.Any((string n) => string.Equals(n, property.Name, StringComparison.OrdinalIgnoreCase)))
			{
				return property.Value.ValueKind switch
				{
					JsonValueKind.String => property.Value.GetString(), 
					JsonValueKind.Number => property.Value.GetRawText(), 
					_ => null, 
				};
			}
		}
		foreach (JsonProperty property2 in element.EnumerateObject())
		{
			if (property2.Value.ValueKind == JsonValueKind.Object)
			{
				string value = FindString(property2.Value, names);
				if (value != null)
				{
					return value;
				}
			}
		}
		return null;
	}
}
