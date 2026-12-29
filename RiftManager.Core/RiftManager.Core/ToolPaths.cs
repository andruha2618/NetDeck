using System;
using System.IO;

namespace RiftManager.Core;

public static class ToolPaths
{
	public const string BackupNextExecutable = "BackupNext/idevicebackup2.exe";

	public static string DirectoryPath => AppContext.BaseDirectory;

	public static string Require(string name)
	{
		if (name == "BackupNext/idevicebackup2.exe")
		{
			string isolated = Path.Combine(DirectoryPath, "BackupNext", "idevicebackup2.exe");
			if (!File.Exists(isolated))
			{
				throw new FileNotFoundException("Не найден отдельный backend BackupNext.", isolated);
			}
			return isolated;
		}
		if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name.Contains('/') || name.Contains('\\'))
		{
			throw new ArgumentException("Invalid tool name", "name");
		}
		string path = Path.Combine(DirectoryPath, name);
		if (!File.Exists(path))
		{
			throw new FileNotFoundException("Не найден " + name + ". Установите Windows-компоненты Rift Manager (см. Настройки).", path);
		}
		if (name.StartsWith("idevice", StringComparison.OrdinalIgnoreCase) && !Exists("zlib1.dll"))
		{
			throw new FileNotFoundException("Не найдена zlib1.dll в папке Rift Manager. Распакуйте весь архив приложения заново: без этой библиотеки инструменты iPhone не запускаются.", Path.Combine(DirectoryPath, "zlib1.dll"));
		}
		return path;
	}

	public static bool Exists(string name)
	{
		if (!(name == "BackupNext/idevicebackup2.exe"))
		{
			return File.Exists(Path.Combine(DirectoryPath, name));
		}
		return File.Exists(Path.Combine(DirectoryPath, "BackupNext", "idevicebackup2.exe"));
	}
}
