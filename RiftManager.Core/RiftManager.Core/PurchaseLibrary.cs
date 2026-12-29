using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.VisualBasic.FileIO;

namespace RiftManager.Core;

public sealed class PurchaseLibrary
{
	private readonly string _directory;

	private readonly object _gate = new object();

	public PurchaseLibrary(string directory)
	{
		_directory = directory;
	}

	private string FileFor(string account)
	{
		if (string.IsNullOrWhiteSpace(account))
		{
			throw new InvalidOperationException("Войдите в Apple ID.");
		}
		string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(account.Trim().ToLowerInvariant())));
		return Path.Combine(_directory, hash + ".json");
	}

	public IReadOnlyList<StoreApp> Merge(string account, IEnumerable<StoreApp> confirmed)
	{
		lock (_gate)
		{
			Dictionary<long, StoreApp> records = new Dictionary<long, StoreApp>();
			string file = FileFor(account);
			if (File.Exists(file))
			{
				StoreApp[] array = JsonSerializer.Deserialize<StoreApp[]>(File.ReadAllText(file)) ?? Array.Empty<StoreApp>();
				foreach (StoreApp app in array)
				{
					if (app.AdamId > 0)
					{
						records[app.AdamId] = app with
						{
							KnownOwned = false
						};
					}
				}
			}
			foreach (StoreApp app2 in confirmed)
			{
				if (app2.AdamId <= 0)
				{
					continue;
				}
				if (records.TryGetValue(app2.AdamId, out var previous))
				{
					if (!string.IsNullOrEmpty(previous.BundleId) && !string.IsNullOrEmpty(app2.BundleId) && !string.Equals(previous.BundleId, app2.BundleId, StringComparison.OrdinalIgnoreCase))
					{
						if (app2.KnownOwned)
						{
							records[app2.AdamId] = app2;
						}
					}
					else
					{
						records[app2.AdamId] = app2 with
						{
							Name = (string.IsNullOrWhiteSpace(app2.Name) ? previous.Name : app2.Name),
							BundleId = (string.IsNullOrWhiteSpace(app2.BundleId) ? previous.BundleId : app2.BundleId),
							ArtworkUrl = (app2.ArtworkUrl ?? previous.ArtworkUrl)
						};
					}
				}
				else
				{
					records.Add(app2.AdamId, app2);
				}
			}
			if (records.Count > 20000)
			{
				throw new IOException("Список превышает допустимый размер.");
			}
			Directory.CreateDirectory(_directory);
			string temporary = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
			try
			{
				File.WriteAllText(temporary, JsonSerializer.Serialize(records.Values.Select((StoreApp a) => a with
				{
					KnownOwned = false
				})));
				File.Move(temporary, file, overwrite: true);
			}
			finally
			{
				if (File.Exists(temporary))
				{
					File.Delete(temporary);
				}
			}
			return records.Values.OrderBy((StoreApp a) => a.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
		}
	}

	public static IReadOnlyList<StoreApp> ReadCsv(string filename)
	{
		if (new FileInfo(filename).Length > 16777216)
		{
			throw new IOException("CSV слишком большой.");
		}
		string sample;
		using (StreamReader reader = new StreamReader(filename, Encoding.UTF8, detectEncodingFromByteOrderMarks: true))
		{
			sample = reader.ReadLine() ?? "";
		}
		string delimiter = new string[3] { "\t", ";", "," }.OrderByDescending((string d) => sample.Count((char c) => c == d[0])).First();
		string[] header;
		using (TextFieldParser parser = new TextFieldParser(filename, Encoding.UTF8, detectEncoding: true)
		{
			HasFieldsEnclosedInQuotes = true,
			TrimWhiteSpace = true
		})
		{
			parser.SetDelimiters(delimiter);
			header = parser.ReadFields() ?? throw new IOException("CSV пуст.");
			int id = Column(new string[6] { "appid", "appleappid", "adamid", "appleid", "идентификаторприложения", "id" });
			int bundle = Column(new string[4] { "bundleid", "bundleidentifier", "идентификаторпакета", "идентификаторнабора" });
			int title = Column(new string[5] { "name", "appname", "displayname", "название", "имя" });
			Column(new string[2] { "version", "версия" });
			if (id < 0 || bundle < 0)
			{
				throw new IOException("В CSV нужны столбцы App ID и Bundle ID.");
			}
			Dictionary<long, StoreApp> apps = new Dictionary<long, StoreApp>();
			while (!parser.EndOfData)
			{
				string[] row = parser.ReadFields() ?? Array.Empty<string>();
				if (!long.TryParse(Value(id), NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number <= 0)
				{
					continue;
				}
				string identifier = Value(bundle);
				if (identifier.Length != 0 && !identifier.Any((char c) => !char.IsAsciiLetterOrDigit(c) && c != '.' && c != '-' && c != '_'))
				{
					string name = Value(title);
					StoreApp app = new StoreApp(number, string.IsNullOrWhiteSpace(name) ? identifier : name, identifier, "");
					if (apps.TryGetValue(number, out var existing) && existing.BundleId != identifier)
					{
						throw new IOException("В CSV одному App ID соответствуют разные Bundle ID.");
					}
					apps[number] = app;
					if (apps.Count > 20000)
					{
						throw new IOException("В CSV слишком много строк.");
					}
				}
				string Value(int index)
				{
					if (index < 0 || index >= row.Length)
					{
						return "";
					}
					return row[index];
				}
			}
			return apps.Values.ToArray();
		}
		int Column(params string[] names)
		{
			return Array.FindIndex(header, (string h) => names.Contains(Normalize(h)));
		}
		static string Normalize(string value)
		{
			return new string(value.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
		}
	}

	public static void ExportCsv(string filename, IEnumerable<StoreApp> apps)
	{
		using (StreamWriter writer = new StreamWriter(filename, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true)))
		{
			writer.WriteLine("App ID,Bundle ID,Name,Ownership");
			foreach (StoreApp app in apps)
			{
				writer.WriteLine(string.Join(",", app.AdamId.ToString(CultureInfo.InvariantCulture), Quote(app.BundleId), Quote(app.Name), Quote(app.KnownOwned ? "apple-history" : "local-metadata")));
			}
		}
		static string Quote(string value)
		{
			if (value.Length > 0 && "=+-@".Contains(value[0]))
			{
				value = "'" + value;
			}
			return "\"" + value.Replace(new string('"', 1), new string('"', 2)) + "\"";
		}
	}
}
