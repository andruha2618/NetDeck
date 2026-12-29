using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media.Imaging;
using RiftManager.Core;

namespace RiftManager.App;

public partial class IpaInstallWindow : Window, IComponentConnector
{
	private readonly SelectedDeviceState _deviceSelection;

	private readonly string _targetUdid;

	private readonly DeviceService _installer;

	private readonly string _library;

	private readonly ObservableCollection<IpaQueueItem> _items;

	private CancellationTokenSource? _cancellation;

	private bool _preparing = true;
    private readonly CancellationTokenSource _preparation = new();
    private bool _closeRequested;

	public IpaInstallWindow(SelectedDeviceState deviceSelection, DeviceService installer, IEnumerable<string> paths, string downloadsDirectory)
	{
		InitializeComponent();
		RiftDialog.Attach(this);
		_deviceSelection = deviceSelection;
		_targetUdid = deviceSelection.Current?.Udid ?? throw new InvalidOperationException("Устройство не выбрано.");
		_deviceSelection.Changed += DeviceSelectionChanged;
		_installer = installer;
		_library = Path.Combine(downloadsDirectory, "Local IPA");
		_items = new ObservableCollection<IpaQueueItem>(paths.Select((string path) => new IpaQueueItem(path)));
		PackageList.ItemsSource = _items;
		if (_items.Count == 1)
		{
			MinWidth = 440.0;
			Width = 480.0;
			Height = 350.0;
			MinHeight = 280.0;
		}
		Loaded += async (object _, RoutedEventArgs _) =>
		{
			await PrepareAsync();
		};
		Closed += (object? _, EventArgs _) =>
		{
            _preparation.Cancel();
			_deviceSelection.Changed -= DeviceSelectionChanged;
		};
		Closing += (object? _, CancelEventArgs args) =>
		{
            if (_preparing)
            {
                _closeRequested = true; _preparation.Cancel(); args.Cancel = true; ProgressText.Text = "Останавливаем подготовку…"; return;
            }
			if (_cancellation != null)
			{
				args.Cancel = true;
				_cancellation.Cancel();
				ProgressText.Text = "Останавливаем установку…";
			}
		};
	}

	internal bool IsBusy => _preparing || _cancellation != null;

	private async Task PrepareAsync()
	{
		int count = 0;
		foreach (IpaQueueItem item in _items)
		{
			item.Status = "Подготовка…";
			try
			{
				(string, IpaPackageInfo) prepared = await Task.Run(() => PrepareOne(item.SourcePath, _preparation.Token), _preparation.Token);
				item.PreparedPath = prepared.Item1;
				item.Name = prepared.Item2.Name;
				item.Version = prepared.Item2.Version;
				item.BundleId = prepared.Item2.BundleId;
				item.Icon = LoadIcon(prepared.Item2.Icon);
				item.Status = "В очереди";
				count++;
			}
            catch (OperationCanceledException) when (_preparation.IsCancellationRequested) { item.Status = "Отменено"; break; }
			catch (Exception ex)
			{
				item.Status = "Ошибка";
				item.Error = ex.Message;
				RiftLog.Error("Подготовка IPA", ex);
			}
			Subheading.Text = $"Подготовлено {count} из {_items.Count}";
		}
		_preparing = false;
        if (_closeRequested) { Close(); return; }
		Heading.Text = "Установить приложения";
		string target = ((_deviceSelection.Current?.Udid == _targetUdid) ? _deviceSelection.Current.Name : null);
		Subheading.Text = ((target == null) ? "Устройство отключено или выбор изменился." : $"{count} приложений готовы к установке на {target}");
		ProgressText.Text = "Установка будет последовательной, по одному приложению.";
		StartButton.Content = $"Установить {count}";
		StartButton.IsEnabled = count > 0 && target != null;
		ResultText.Text = ((count == _items.Count) ? "" : $"Ошибки подготовки: {_items.Count - count}");
	}

	private (string Path, IpaPackageInfo Info) PrepareOne(string source, CancellationToken ct)
	{
		if (!File.Exists(source) || !string.Equals(Path.GetExtension(source), ".ipa", StringComparison.OrdinalIgnoreCase))
		{
			throw new FileNotFoundException("IPA не найден.", source);
		}
		Directory.CreateDirectory(_library);
		string libraryPath = Path.GetFullPath(_library);
		string sourcePath = Path.GetFullPath(source);
		string target;
		if (string.Equals(Path.GetDirectoryName(sourcePath), libraryPath, StringComparison.OrdinalIgnoreCase))
		{
			target = sourcePath;
		}
		else
		{
			target = Path.Combine(libraryPath, Path.GetFileName(sourcePath));
			string name = Path.GetFileNameWithoutExtension(sourcePath);
			int suffix = 2;
			while (File.Exists(target))
			{
				target = Path.Combine(libraryPath, $"{name}-{suffix++}.ipa");
			}
			string partial = target + ".rift-partial-" + Guid.NewGuid().ToString("N");
			try
			{
                ct.ThrowIfCancellationRequested();
                using (var input = File.OpenRead(sourcePath))
                using (var output = new FileStream(partial, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    var buffer = new byte[128 * 1024]; int read;
                    while ((read = input.Read(buffer, 0, buffer.Length)) > 0) { ct.ThrowIfCancellationRequested(); output.Write(buffer, 0, read); }
                }
                ct.ThrowIfCancellationRequested();
				File.Move(partial, target);
			}
			finally
			{
				if (File.Exists(partial))
				{
					File.Delete(partial);
				}
			}
		}
		return (Path: target, Info: IpaPackageReader.Read(target));
	}

	private static BitmapImage? LoadIcon(byte[]? bytes)
	{
		if (bytes == null)
		{
			return null;
		}
		try
		{
			using MemoryStream stream = new MemoryStream(bytes);
			BitmapImage bitmapImage = new BitmapImage();
			bitmapImage.BeginInit();
			bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
			bitmapImage.DecodePixelWidth = 80;
			bitmapImage.StreamSource = stream;
			bitmapImage.EndInit();
			bitmapImage.Freeze();
			return bitmapImage;
		}
		catch
		{
			return null;
		}
	}

	private async void Start(object sender, RoutedEventArgs e)
	{
		if (_preparing || _cancellation != null)
		{
			return;
		}
		IpaQueueItem[] pending = _items.Where((IpaQueueItem ipaQueueItem) =>
		{
			bool flag = ipaQueueItem.PreparedPath != null;
			if (flag)
			{
				bool flag2;
				switch (ipaQueueItem.Status)
				{
				case "В очереди":
				case "Ошибка":
				case "Отменено":
					flag2 = true;
					break;
				default:
					flag2 = false;
					break;
				}
				flag = flag2;
			}
			return flag;
		}).ToArray();
		if (pending.Length == 0)
		{
			Close();
			return;
		}
		_cancellation = new CancellationTokenSource();
		StartButton.IsEnabled = false;
		CancelButton.Content = "Отменить";
		Heading.Text = "Установка приложений";
		if (_items.Count == 1)
		{
			PackageListCard.Visibility = Visibility.Collapsed;
			Height = 280.0;
		}
		for (int index = 0; index < pending.Length; index++)
		{
			IpaQueueItem item = pending[index];
			if (_cancellation.IsCancellationRequested)
			{
				break;
			}
			item.Status = "Установка…";
			item.Error = "";
			Subheading.Text = $"{index + 1} из {pending.Length} · {item.Name}";
			OverallProgress.IsIndeterminate = true;
			ProgressText.Text = "Установка " + item.Name + "…";
			try
			{
				await _installer.InstallAsync(CurrentTarget(), item.PreparedPath, (string line) =>
				{
					RiftLog.Info(line);
					double? percent = InstallProgress.ReadPercent(line);
					if (percent.HasValue)
					{
						Dispatcher.InvokeAsync(() =>
						{
							ProgressText.Text = $"Установка {item.Name} · {percent.Value:0}%";
							if (_items.Count == 1)
							{
								OverallProgress.IsIndeterminate = false;
								OverallProgress.Value = percent.Value;
							}
						});
					}
				}, _cancellation.Token);
				item.Status = "Установлено";
			}
			catch (OperationCanceledException)
			{
				item.Status = "Отменено";
				break;
			}
			catch (Exception ex2)
			{
				item.Status = "Ошибка";
				item.Error = ex2.Message;
				RiftLog.Error("Установка IPA " + item.Name, ex2);
			}
			OverallProgress.IsIndeterminate = false;
			OverallProgress.Value = 100.0 * (double)Enumerable.Count(_items, (IpaQueueItem ipaQueueItem) => ipaQueueItem.Status == "Установлено" || ipaQueueItem.Status == "Ошибка") / (double)_items.Count;
		}
		OverallProgress.IsIndeterminate = false;
		bool stopped = _cancellation.IsCancellationRequested;
		_cancellation.Dispose();
		_cancellation = null;
		int success = Enumerable.Count(_items, (IpaQueueItem ipaQueueItem) => ipaQueueItem.Status == "Установлено");
		int failed = Enumerable.Count(_items, (IpaQueueItem ipaQueueItem) => ipaQueueItem.Status == "Ошибка");
		int retryable = Enumerable.Count(_items, (IpaQueueItem ipaQueueItem) => ipaQueueItem.Status == "Ошибка" && ipaQueueItem.PreparedPath != null);
		TextBlock heading = Heading;
		string text;
		if (stopped)
		{
			text = "Установка остановлена";
		}
		else
		{
			text = ((failed > 0) ? "Установка завершена с ошибками" : "Установка завершена");
		}
		heading.Text = text;
		Subheading.Text = $"Установлено {success} из {_items.Count}";
		TextBlock progressText = ProgressText;
		string text2;
		if (failed <= 0)
		{
			text2 = (stopped ? "Очередь остановлена." : "Готово.");
		}
		else
		{
			text2 = $"Ошибок: {failed}. Повтор возможен для подготовленных IPA.";
		}
		progressText.Text = text2;
		ResultText.Text = ((failed > 0) ? $"Ошибок: {failed}" : "");
		CancelButton.Content = "Закрыть";
		CancelButton.IsEnabled = true;
		Button startButton = StartButton;
		string content;
		if (retryable <= 0)
		{
			content = (stopped ? "Продолжить" : "Готово");
		}
		else
		{
			content = "Повторить ошибки";
		}
		startButton.Content = content;
		StartButton.IsEnabled = !_items.Any((IpaQueueItem ipaQueueItem) =>
		{
			bool flag = ipaQueueItem.PreparedPath != null;
			if (flag)
			{
				bool flag2;
				switch (ipaQueueItem.Status)
				{
				case "В очереди":
				case "Ошибка":
				case "Отменено":
					flag2 = true;
					break;
				default:
					flag2 = false;
					break;
				}
				flag = flag2;
			}
			return flag;
		}) || _deviceSelection.Current?.Udid == _targetUdid;
	}

	private RiftDevice CurrentTarget()
	{
		RiftDevice device = _deviceSelection.Current;
		if ((object)device == null || !(device.Udid == _targetUdid))
		{
			throw new IOException("Выбранное устройство отключено или изменилось. Установка остановлена.");
		}
		return device;
	}

	private void DeviceSelectionChanged(RiftDevice? device)
	{
		if (_preparing || _cancellation != null)
		{
			return;
		}
		bool available = device?.Udid == _targetUdid;
		bool pending = _items.Any((IpaQueueItem item) =>
		{
			bool flag = item.PreparedPath != null;
			if (flag)
			{
				bool flag2;
				switch (item.Status)
				{
				case "В очереди":
				case "Ошибка":
				case "Отменено":
					flag2 = true;
					break;
				default:
					flag2 = false;
					break;
				}
				flag = flag2;
			}
			return flag;
		});
		StartButton.IsEnabled = !pending | available;
		if (!available)
		{
			Subheading.Text = "Выбранное устройство отключено или изменилось. Установка остановлена.";
		}
	}

	private void Cancel(object sender, RoutedEventArgs e)
	{
		if (_cancellation == null)
		{
			Close();
			return;
		}
		_cancellation.Cancel();
		CancelButton.IsEnabled = false;
		ProgressText.Text = "Останавливаем установку…";
	}
}
