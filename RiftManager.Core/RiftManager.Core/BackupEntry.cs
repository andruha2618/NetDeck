using System;

namespace RiftManager.Core;

public sealed record BackupEntry(string Path, string Name, string DeviceName, string IosVersion, DateTimeOffset Date, long Size, bool Complete, bool? IsEncrypted = null)
{
	public string DateText => Date.ToString("dd.MM.yyyy HH:mm");

	public string SizeText
	{
		get
		{
			if (Size > 0)
			{
				if (Size < 1073741824)
				{
					return $"{(double)Size / 1048576.0:0.0} МБ";
				}
				return $"{(double)Size / 1073741824.0:0.00} ГБ";
			}
			return "—";
		}
	}

	public string Status
	{
		get
		{
			if (!Complete)
			{
				return "Не завершено";
			}
			return "Готово";
		}
	}

	public string Encryption => IsEncrypted switch { true => "Зашифрована", false => "Без шифрования", _ => "Не определено" };

	public override string ToString()
	{
		return Name;
	}
}
