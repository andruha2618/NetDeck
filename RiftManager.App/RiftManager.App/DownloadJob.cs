using System;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows;
using System.Windows.Media.Imaging;
using RiftManager.Core;

namespace RiftManager.App;

public sealed class DownloadJob(StoreApp app, bool installAfter, bool acquireFreeLicense) : INotifyPropertyChanged
{
	private string _status = "В очереди";
    public DownloadControl Control { get; } = new();
    public bool ControlBusy { get; set; }
    public string PauseLabel => Status == "Приостановлено" ? "Продолжить" : "Пауза";
    public Visibility PauseVisibility => Control.IsReady && Status is "Подготовка" or "Загрузка" or "Приостановлено" or "Повтор соединения" ? Visibility.Visible : Visibility.Collapsed;
    public string RemainingText => TotalBytes > TransferredBytes && SpeedBytesPerSecond > 0 ? "Осталось ≈ " + TimeSpan.FromSeconds(Math.Min(863999, (TotalBytes.Value - TransferredBytes) / SpeedBytesPerSecond)).ToString(@"hh\:mm\:ss") : "";

	private long _transferredBytes;

	private double _speedBytesPerSecond;

	private long? _totalBytes;

	private BitmapSource? _icon;

	private string? _path;

	public StoreApp App { get; } = app;

	public string Name => App.Name;

	public string BundleId => App.BundleId;

	public BitmapSource? Icon
	{
		get
		{
			return _icon;
		}
		set
		{
			_icon = value;
			Changed("Icon");
		}
	}

	public bool InstallAfter { get; } = installAfter;

	public bool AcquireFreeLicense { get; } = acquireFreeLicense;

	public DateTimeOffset StartedAt { get; } = DateTimeOffset.Now;

	public string? Error { get; set; }

	public string Status
	{
		get
		{
			return _status;
		}
		set
		{
			if (_status == value) return;
            _status = value;
            Changed("PauseLabel"); Changed("PauseVisibility");
			Changed("Status");
			Changed("IsProgressUnknown");
			Changed("ProgressVisibility");
			Changed("CancelVisibility");
			Changed("RetryVisibility");
			Changed("RevealVisibility");
			Changed("OperationDetail");
		}
	}

	public long TransferredBytes
	{
		get
		{
			return _transferredBytes;
		}
		set
		{
			if (_transferredBytes == value) return;
            _transferredBytes = value;
            Changed("RemainingText"); Changed("PauseVisibility");
			Changed("TransferredBytes");
			Changed("ProgressText");
			Changed("ProgressLine");
			Changed("Percent");
			Changed("OperationDetail");
		}
	}

	public double SpeedBytesPerSecond
	{
		get
		{
			return _speedBytesPerSecond;
		}
		set
		{
			if (_speedBytesPerSecond == value) return;
            _speedBytesPerSecond = value;
            Changed("RemainingText"); Changed("PauseVisibility");
			Changed("SpeedBytesPerSecond");
			Changed("SpeedText");
			Changed("ProgressLine");
			Changed("OperationDetail");
		}
	}

	public long? TotalBytes
	{
		get
		{
			return _totalBytes;
		}
		set
		{
			if (_totalBytes == value) return;
            _totalBytes = value;
            Changed("RemainingText"); Changed("PauseVisibility");
			Changed("TotalBytes");
			Changed("ProgressText");
			Changed("ProgressLine");
			Changed("Percent");
			Changed("IsProgressUnknown");
			Changed("OperationDetail");
		}
	}

	public double Percent
	{
		get
		{
			long? totalBytes = TotalBytes;
			if (!totalBytes.HasValue || totalBytes.GetValueOrDefault() <= 0)
			{
				return 0.0;
			}
			return Math.Clamp((double)TransferredBytes * 100.0 / (double)TotalBytes.Value, 0.0, 100.0);
		}
	}

	public bool IsProgressUnknown
	{
		get
		{
			long? totalBytes = TotalBytes;
			if (!totalBytes.HasValue || totalBytes.GetValueOrDefault() <= 0)
			{
				return Status == "Загрузка";
			}
			return false;
		}
	}

	public Visibility ProgressVisibility
	{
		get
		{
			string status = Status;
			if (status is "Подготовка" or "Загрузка" or "Приостановлено" or "Повтор соединения" or "Проверка IPA" or "Подготовка IPA")
			{
				return Visibility.Visible;
			}
			return Visibility.Collapsed;
		}
	}

	public Visibility CancelVisibility
	{
		get
		{
			bool flag;
			switch (Status)
			{
			case "В очереди":
			case "Подготовка":
			case "Загрузка":
            case "Приостановлено":
            case "Повтор соединения":
            case "Проверка IPA":
            case "Подготовка IPA":
			case "Установка":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag)
			{
				return Visibility.Visible;
			}
			return Visibility.Collapsed;
		}
	}

	public Visibility RetryVisibility
	{
		get
		{
			string status = Status;
			if (status == "Ошибка" || status == "Отменено")
			{
				return Visibility.Visible;
			}
			return Visibility.Collapsed;
		}
	}

	public Visibility RevealVisibility
	{
		get
		{
			string status = Status;
			if ((status == "Загружено" || status == "Установлено") && Path != null)
			{
				return Visibility.Visible;
			}
			return Visibility.Collapsed;
		}
	}

	public string ProgressText
	{
		get
		{
			if (TransferredBytes > 0)
			{
				long? totalBytes = TotalBytes;
				if (totalBytes.HasValue && totalBytes.GetValueOrDefault() > 0)
				{
					return $"{(double)TransferredBytes / 1048576.0:0.0} / {(double)TotalBytes.Value / 1048576.0:0.0} МБ · {Percent:0}%";
				}
				return $"{(double)TransferredBytes / 1048576.0:0.0} МБ";
			}
			return "—";
		}
	}

	public string SpeedText
	{
		get
		{
			if (!(SpeedBytesPerSecond <= 0.0))
			{
				return $"{SpeedBytesPerSecond / 1048576.0:0.0} МБ/с";
			}
			return "—";
		}
	}

	public string ProgressLine => string.Join("  ·  ", new[] { ProgressText, SpeedText, RemainingText }.Where(text => !string.IsNullOrEmpty(text)));

	public string OperationDetail
	{
		get
		{
			if (TransferredBytes > 0)
			{
				if (!(SpeedBytesPerSecond > 0.0))
				{
					return ProgressText;
				}
				return ProgressText + " · " + SpeedText;
			}
			return "";
		}
	}

	public string? Path
	{
		get
		{
			return _path;
		}
		set
		{
			_path = value;
			Changed("Path");
			Changed("RevealVisibility");
		}
	}

	public CancellationTokenSource Cancellation { get; } = new CancellationTokenSource();

	public event PropertyChangedEventHandler? PropertyChanged;

	private void Changed([CallerMemberName] string? name = null)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
	}
}
