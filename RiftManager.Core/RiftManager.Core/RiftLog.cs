using System;
using System.IO;
using System.Text.RegularExpressions;

namespace RiftManager.Core;

public static class RiftLog
{
	private static readonly object Gate = new object();

	private static readonly Regex Secret = new Regex("(?i)(password|passphrase|token|auth[-_ ]?code|cookie|BACKUP_PASSWORD_NEW|BACKUP_PASSWORD)\\s*[:=]\\s*\\S+", RegexOptions.Compiled);

	public static string DirectoryPath => AppContext.GetData("NetDeck.LogDirectory") as string ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Rift Manager", "Logs");

	public static string FilePath => Path.Combine(DirectoryPath, "RiftManager.log");

	public static void Info(string text)
	{
		Append("INFO", text);
	}

	public static void Error(string context, Exception error)
	{
		Append("ERROR", $"{context}: {error.GetType().Name}: {error.Message}");
	}

	private static void Append(string level, string text)
	{
		try
		{
			lock (Gate)
			{
				Directory.CreateDirectory(DirectoryPath);
				if (File.Exists(FilePath) && new FileInfo(FilePath).Length > 5242880)
				{
					File.Move(FilePath, FilePath + ".1", overwrite: true);
				}
				string safe = Secret.Replace(text.Replace('\r', ' ').Replace('\n', ' '), "$1=[скрыто]");
				File.AppendAllText(FilePath, $"{DateTimeOffset.Now:O} [{level}] {safe}{Environment.NewLine}");
			}
		}
		catch (IOException)
		{
		}
		catch (UnauthorizedAccessException)
		{
		}
	}
}
