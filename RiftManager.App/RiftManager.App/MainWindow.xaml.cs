using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using RiftManager.Core;

namespace RiftManager.App;

public partial class MainWindow : Window, IComponentConnector, IStyleConnector
{
	private enum NoticeKind
	{
		Information,
		Success,
		Warning,
		Error
	}

	private sealed record SavedPaths(string Downloads, string Backups, string? Theme = null);

	[Serializable]
	[CompilerGenerated]
	private sealed class _003C_003Ec
	{
		public static readonly _003C_003Ec _003C_003E9 = new _003C_003Ec();

		public static Action<string> _003C_003E9__75_1;

		public static Func<RiftDevice, string> _003C_003E9__86_0;

		public static Func<StoreApp, StoreAppTile> _003C_003E9__99_0;

		public static Func<InstalledAppTile, bool> _003C_003E9__99_1;

		public static Func<InstalledAppTile, string> _003C_003E9__99_2;

		public static Func<IGrouping<string, InstalledAppTile>, string> _003C_003E9__99_3;

		public static Func<IGrouping<string, InstalledAppTile>, BitmapSource> _003C_003E9__99_4;

		public static Func<InstalledApp, InstalledAppTile> _003C_003E9__105_1;

		public static Func<InstalledAppTile, InstalledApp> _003C_003E9__105_4;

		public static Func<StoreApp, bool> _003C_003E9__106_0;

		public static Func<StoreApp, string> _003C_003E9__106_1;

		public static Func<IGrouping<string, StoreApp>, string> _003C_003E9__106_2;

		public static Func<IGrouping<string, StoreApp>, long> _003C_003E9__106_3;

		public static Func<InstalledAppTile, InstalledApp> _003C_003E9__106_4;

		public static Func<InstalledAppTile, string> _003C_003E9__109_1;

		public static Func<InstalledAppTile, string> _003C_003E9__109_2;

		public static Func<InstalledAppTile, string> _003C_003E9__109_3;

		public static Action<string> _003C_003E9__114_5;

		public static Func<DownloadJob, bool> _003C_003E9__124_0;

		public static Func<DownloadJob, string> _003C_003E9__124_3;

		public static Func<DownloadJob, DateTimeOffset> _003C_003E9__124_4;

		public static Func<DownloadJob, bool> _003C_003E9__124_9;

		public static Func<DownloadJob, bool> _003C_003E9__124_10;

		public static Func<DownloadJob, bool> _003C_003E9__124_11;

		public static Func<DownloadJob, bool> _003C_003E9__124_12;

		public static Func<DownloadJob, bool> _003C_003E9__124_5;

		public static Func<DownloadJob, double> _003C_003E9__124_6;

		public static Func<DownloadJob, long> _003C_003E9__124_7;

		public static Func<DownloadJob, string> _003C_003E9__125_0;

		public static Func<DownloadJob, bool> _003C_003E9__126_0;

		public static Func<string, bool> _003C_003E9__131_0;

		public static Func<string, bool> _003C_003E9__132_0;

		public static Func<MediaItem, MediaTile> _003C_003E9__147_0;

		public static Func<MediaTile, bool> _003C_003E9__148_0;

		public static Func<MediaTile, MediaItem> _003C_003E9__155_0;

		public static Func<MediaItem, long> _003C_003E9__155_1;

		public static Func<MediaItem, int, (MediaItem item, int index)> _003C_003E9__155_2;

		public static Func<InstalledApp, FileLocation> _003C_003E9__158_0;

		public static Func<string, long> _003C_003E9__168_2;

		public static Func<string, int, (string path, int index)> _003C_003E9__168_3;

		public static Func<AfcItem, long> _003C_003E9__170_2;

		public static Func<AfcItem, int, (AfcItem value, int index)> _003C_003E9__170_3;

		public static RoutedEventHandler _003C_003E9__185_0;

		public static RoutedEventHandler _003C_003E9__185_1;

		internal void _003CInstallSelectedLocal_003Eb__75_1(string line)
		{
			RiftLog.Info(line);
		}

		internal string _003CPollDevicesAsync_003Eb__86_0(RiftDevice device)
		{
			return device.Udid;
		}

		internal StoreAppTile _003CShowStoreApps_003Eb__99_0(StoreApp app)
		{
			return new StoreAppTile(app);
		}

		internal bool _003CShowStoreApps_003Eb__99_1(InstalledAppTile tile)
		{
			return tile.Icon != null;
		}

		internal string _003CShowStoreApps_003Eb__99_2(InstalledAppTile tile)
		{
			return tile.BundleId;
		}

		internal string _003CShowStoreApps_003Eb__99_3(IGrouping<string, InstalledAppTile> group)
		{
			return group.Key;
		}

		internal BitmapSource _003CShowStoreApps_003Eb__99_4(IGrouping<string, InstalledAppTile> group)
		{
			return group.First().Icon;
		}

		internal InstalledAppTile _003CLoadInstalledApps_003Eb__105_1(InstalledApp app)
		{
			return new InstalledAppTile(app);
		}

		internal InstalledApp _003CLoadInstalledApps_003Eb__105_4(InstalledAppTile tile)
		{
			return tile.App;
		}

		internal bool _003CEnrichInstalledFromPurchases_003Eb__106_0(StoreApp app)
		{
			if (app.AdamId > 0)
			{
				return !string.IsNullOrWhiteSpace(app.BundleId);
			}
			return false;
		}

		internal string _003CEnrichInstalledFromPurchases_003Eb__106_1(StoreApp app)
		{
			return app.BundleId;
		}

		internal string _003CEnrichInstalledFromPurchases_003Eb__106_2(IGrouping<string, StoreApp> group)
		{
			return group.Key;
		}

		internal long _003CEnrichInstalledFromPurchases_003Eb__106_3(IGrouping<string, StoreApp> group)
		{
			return group.First().AdamId;
		}

		internal InstalledApp _003CEnrichInstalledFromPurchases_003Eb__106_4(InstalledAppTile tile)
		{
			return tile.App;
		}

		internal string _003CApplyInstalledFilter_003Eb__109_1(InstalledAppTile app)
		{
			return app.App.Version;
		}

		internal string _003CApplyInstalledFilter_003Eb__109_2(InstalledAppTile app)
		{
			return app.Name;
		}

		internal string _003CApplyInstalledFilter_003Eb__109_3(InstalledAppTile app)
		{
			return app.Name;
		}

		internal void _003CStartDownload_003Eb__114_5(string line)
		{
			RiftLog.Info(line);
		}

		internal bool _003CRefreshDownloads_003Eb__124_0(DownloadJob job)
		{
			switch (job.Status)
			{
			case "В очереди":
			case "Подготовка":
			case "Загрузка":
			case "Установка":
				return true;
			default:
				return false;
			}
		}

		internal string _003CRefreshDownloads_003Eb__124_3(DownloadJob job)
		{
			return job.Name;
		}

		internal DateTimeOffset _003CRefreshDownloads_003Eb__124_4(DownloadJob job)
		{
			return job.StartedAt;
		}

		internal bool _003CRefreshDownloads_003Eb__124_9(DownloadJob job)
		{
			return _003CRefreshDownloads_003Eg__Group_007C124_1(job) == "Active";
		}

		internal bool _003CRefreshDownloads_003Eb__124_10(DownloadJob job)
		{
			return _003CRefreshDownloads_003Eg__Group_007C124_1(job) == "Queued";
		}

		internal bool _003CRefreshDownloads_003Eb__124_11(DownloadJob job)
		{
			return _003CRefreshDownloads_003Eg__Group_007C124_1(job) == "Finished";
		}

		internal bool _003CRefreshDownloads_003Eb__124_12(DownloadJob job)
		{
			return _003CRefreshDownloads_003Eg__Group_007C124_1(job) == "Failed";
		}

		internal bool _003CRefreshDownloads_003Eb__124_5(DownloadJob job)
		{
			return _003CRefreshDownloads_003Eg__Group_007C124_1(job) == "Active";
		}

		internal double _003CRefreshDownloads_003Eb__124_6(DownloadJob job)
		{
			return job.SpeedBytesPerSecond;
		}

		internal long _003CRefreshDownloads_003Eb__124_7(DownloadJob job)
		{
			return job.TransferredBytes;
		}

		internal string _003CUpdateOverviewActivity_003Eb__125_0(DownloadJob job)
		{
			return $"{job.Name} · {job.Status} · {job.ProgressText}";
		}

		internal bool _003CClearCompletedDownloads_003Eb__126_0(DownloadJob job)
		{
			string status = job.Status;
			if (status == "Загружено" || status == "Установлено")
			{
				return true;
			}
			return false;
		}

		internal bool _003COpenIpaQueue_003Eb__131_0(string path)
		{
			if (File.Exists(path))
			{
				return string.Equals(System.IO.Path.GetExtension(path), ".ipa", StringComparison.OrdinalIgnoreCase);
			}
			return false;
		}

		internal bool _003CIpaDragOver_003Eb__132_0(string path)
		{
			return string.Equals(System.IO.Path.GetExtension(path), ".ipa", StringComparison.OrdinalIgnoreCase);
		}

		internal MediaTile _003CRenderMediaPage_003Eb__147_0(MediaItem item)
		{
			return new MediaTile(item);
		}

		internal bool _003CLoadThumbnailsAsync_003Eb__148_0(MediaTile tile)
		{
			if (!tile.Item.IsVideo)
			{
				long size = tile.Item.File.Size;
				if (size > 0)
				{
					return size <= 12000000;
				}
				return false;
			}
			return false;
		}

		internal MediaItem _003CExportMediaAsync_003Eb__155_0(MediaTile tile)
		{
			return tile.Item;
		}

		internal long _003CExportMediaAsync_003Eb__155_1(MediaItem item)
		{
			return Math.Max(0L, item.File.Size);
		}

		internal (MediaItem item, int index) _003CExportMediaAsync_003Eb__155_2(MediaItem item, int index)
		{
			return (item: item, index: index);
		}

		internal FileLocation _003CUpdateFileLocationsAsync_003Eb__158_0(InstalledApp app)
		{
			return new FileLocation(app.Name, app.BundleId);
		}

		internal long _003CImportFile_003Eb__168_2(string path)
		{
			return new FileInfo(path).Length;
		}

		internal (string path, int index) _003CImportFile_003Eb__168_3(string path, int index)
		{
			return (path: path, index: index);
		}

		internal long _003CExportFile_003Eb__170_2(AfcItem item)
		{
			return Math.Max(0L, item.Size);
		}

		internal (AfcItem value, int index) _003CExportFile_003Eb__170_3(AfcItem value, int index)
		{
			return (value: value, index: index);
		}

		internal void _003COpenSupport_003Eb__185_0(object sender, RoutedEventArgs args)
		{
			Process.Start(new ProcessStartInfo("mailto:f4st3d@icloud.com?subject=Rift%20Manager%20Support")
			{
				UseShellExecute = true
			});
		}

		internal void _003COpenSupport_003Eb__185_1(object sender, RoutedEventArgs args)
		{
			Process.Start(new ProcessStartInfo("https://t.me/rift_dev")
			{
				UseShellExecute = true
			});
		}
	}

	private readonly ToolRunner _runner = new ToolRunner();

	private readonly DeviceService _devices;

	private readonly SelectedDeviceState _deviceSelection = new SelectedDeviceState();

	private bool _updatingDevicePicker;

	private int _deviceRefreshGeneration;

	private int _telemetryGeneration;

	private int _heroAnimationGeneration;

	private readonly AppStoreService _store;

	private readonly BackupService _backups;

	private readonly AfcService _afc = new AfcService();

	private readonly WindowsPhotoService _windowsPhotos = new WindowsPhotoService();

	private readonly RiftMediaBridgeService _mediaBridge = new RiftMediaBridgeService();

	private readonly ObservableCollection<DownloadJob> _jobs = new ObservableCollection<DownloadJob>();

	private readonly ObservableCollection<DownloadJob> _visibleJobs = new ObservableCollection<DownloadJob>();

	private readonly ObservableCollection<DownloadJob> _operationJobs = new ObservableCollection<DownloadJob>();

	private readonly DispatcherTimer _statusTimer = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(4.0)
	};

	private readonly DispatcherTimer _deviceTimer = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(3.0)
	};

	private bool _devicePollBusy;

	private int _missingDevicePolls;

	private IReadOnlyList<BackupEntry> _backupEntries = Array.Empty<BackupEntry>();

	private IReadOnlyList<InstalledApp> _installedApps = Array.Empty<InstalledApp>();

	private IReadOnlyList<InstalledAppTile> _installedAppTiles = Array.Empty<InstalledAppTile>();

	private IReadOnlyList<StoreApp> _purchasedApps = Array.Empty<StoreApp>();

	private CancellationTokenSource? _storeBrowseCancellation;

	private CancellationTokenSource? _storeArtworkCancellation;

	private string? _fileLocationsDevice;

	private CancellationTokenSource? _iconCancellation;

	private CancellationTokenSource? _installedMetadataCancellation;

	private IReadOnlyList<MediaItem> _mediaItems = Array.Empty<MediaItem>();

	private IReadOnlyList<MediaItem> _filteredMedia = Array.Empty<MediaItem>();

	private readonly SemaphoreSlim _thumbnailSlots = new SemaphoreSlim(2);

	private CancellationTokenSource? _thumbnailCancellation;

	private CancellationTokenSource? _mediaScanCancellation;

	private int _mediaScanGeneration;

	private int _mediaPage;

	private const int MediaPageSize = 24;

	private readonly Stack<string> _fileBack = new Stack<string>();

	private readonly Stack<string> _fileForward = new Stack<string>();

	private string _currentRemotePath = "/";

	private string _downloadGroup = "Active";

	private bool _sortDownloadsByName;

	private CancellationTokenSource? _fileCancellation;

	private CancellationTokenSource? _backupCancellation;

	private bool _backupIsRestore;

	private bool _showVideos;

	private bool _appleIdMode;

	private bool _authorizedThisRun;

	private bool _sessionResetInProgress;

	private bool _closeAfterSessionCleanup;

	private string? _accountDeviceUdid;

	private bool _loginInProgress;

	private bool _logoutInProgress;

	private string _themeMode = "System";

	private string _contentTab = "Applications";

	private bool? _appliedDarkTheme;

	private int _noticeGeneration;

	private IpaInstallWindow? _ipaInstallWindow;

	private string _downloadsDirectory = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal), "Rift Manager", "Downloads");

	private string? _activeAccount;

	private readonly PurchaseLibrary _purchaseLibrary = new PurchaseLibrary(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Rift Manager", "History"));

	private bool _sidebarCollapsed;

	private bool _sidebarExpandedOnNarrow;

	private bool _inspectorOpen;

	private bool _layoutRefreshPending;

	private double _targetSidebarWidth = -1.0;

	private RiftDevice? SelectedDevice => _deviceSelection.Current;

	private FileLocation? SelectedFileLocation => FileLocationPicker.SelectedItem as FileLocation;

	private static string PathsFile => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Rift Manager", "paths.json");

	private void ImportHistoryCsv(object sender, RoutedEventArgs e)
	{
		SafeAsync(async () =>
		{
			RequireLogin();
			string account = _activeAccount ?? throw new InvalidOperationException("Войдите в Apple ID.");
			OpenFileDialog picker = new OpenFileDialog
			{
				Title = "Список приложений iMazing",
				Filter = "CSV (*.csv)|*.csv"
			};
			if (picker.ShowDialog(this) == true)
			{
				IReadOnlyList<StoreApp> imported = await Task.Run(() => PurchaseLibrary.ReadCsv(picker.FileName));
				if (_authorizedThisRun && !(_activeAccount != account))
				{
					IReadOnlyList<StoreApp> remembered = await Task.Run(() => _purchaseLibrary.Merge(account, imported));
					StoreApp[] confirmed = _purchasedApps.Where((StoreApp a) => a.KnownOwned).ToArray();
					IReadOnlyList<StoreApp> merged = await Task.Run(() => _purchaseLibrary.Merge(account, remembered.Concat(confirmed)));
					if (_authorizedThisRun && !(_activeAccount != account))
					{
						_purchasedApps = merged;
						ShowStoreApps(_purchasedApps);
						AppleAppsStatus.Text = $"Библиотека: {_purchasedApps.Count} · импортировано метаданных: {imported.Count}";
						SetStatus("Исторические метаданные добавлены. Доступность IPA проверит Apple.", NoticeKind.Success);
					}
				}
			}
		});
	}

	private void ExportHistoryCsv(object sender, RoutedEventArgs e)
	{
		SafeAsync(async () =>
		{
			RequireLogin();
			SaveFileDialog picker = new SaveFileDialog
			{
				FileName = "Rift-Apple-ID.csv",
				Filter = "CSV (*.csv)|*.csv"
			};
			if (picker.ShowDialog(this) == true)
			{
				StoreApp[] apps = _purchasedApps.ToArray();
				await Task.Run(() =>
				{
					PurchaseLibrary.ExportCsv(picker.FileName, apps);
				});
				SetStatus("Список приложений экспортирован.", NoticeKind.Success);
			}
		});
	}

	public MainWindow()
	{
		InitializeComponent();
		Rect workArea = SystemParameters.WorkArea;
		MinWidth = Math.Min(640.0, Math.Max(320.0, workArea.Width - 24.0));
		MinHeight = Math.Min(480.0, Math.Max(300.0, workArea.Height - 24.0));
		Width = Math.Max(MinWidth, Math.Min(1280.0, workArea.Width - 24.0));
		Height = Math.Max(MinHeight, Math.Min(820.0, workArea.Height - 24.0));
		SizeChanged += (object _, SizeChangedEventArgs _) =>
		{
			ScheduleLayoutRefresh();
		};
		LayoutRoot.SizeChanged += (object _, SizeChangedEventArgs _) =>
		{
			ScheduleLayoutRefresh();
		};
		PageHost.SizeChanged += (object _, SizeChangedEventArgs args) =>
		{
			if (Math.Abs(args.NewSize.Height - args.PreviousSize.Height) > 0.5)
			{
				ScheduleLayoutRefresh();
			}
		};
		BackupOperationCard.IsVisibleChanged += (object _, DependencyPropertyChangedEventArgs _) =>
		{
			ScheduleLayoutRefresh();
		};
		FileOperationPanel.IsVisibleChanged += (object _, DependencyPropertyChangedEventArgs _) =>
		{
			ScheduleLayoutRefresh();
		};
		MediaTransferPanel.IsVisibleChanged += (object _, DependencyPropertyChangedEventArgs _) =>
		{
			ScheduleLayoutRefresh();
		};
		MediaPanel.IsVisibleChanged += (object _, DependencyPropertyChangedEventArgs _) =>
		{
			ScheduleLayoutRefresh();
		};
		UpdateResponsiveLayout();
		AllowDrop = true;
		PreviewDragOver += IpaDragOver;
		PreviewDrop += IpaDrop;
		_statusTimer.Tick += (object? _, EventArgs _) =>
		{
			_statusTimer.Stop();
			HideStatusToast();
		};
		_deviceTimer.Tick += async (object? _, EventArgs _) =>
		{
			await PollDevicesAsync();
		};
		_devices = new DeviceService(_runner);
		_deviceSelection.Changed += ApplySelectedDevice;
		_store = new AppStoreService(_runner);
		_backups = new BackupService(_runner);
		BackupRoot.Text = BackupService.DefaultDirectory;
        if (App.IsUiSmoke) _downloadsDirectory = System.IO.Path.Combine(App.UiSmokeDirectory!, "IPA");
        else LoadPaths();
		ApplyTheme();
		Activated += (object? _, EventArgs _) =>
		{
			if (_themeMode == "System")
			{
				ApplyTheme();
			}
		};
		SettingsIpaPath.Text = _downloadsDirectory;
		SettingsBackupPath.Text = BackupRoot.Text;
		DownloadList.ItemsSource = _visibleJobs;
		OperationsList.ItemsSource = _operationJobs;
		RefreshDownloads();
		SetSelectedNavigation("Overview");
		CreateBackupButton.IsEnabled = false;
		SetFileTab(FileManagerTab);
		SetApplicationMode(appleId: false);
		LoginButton.IsEnabled = false;
        if (!App.IsUiSmoke) RefreshRuntime(null, null);
        if (!App.IsUiSmoke) RefreshBackups(null, null);
		Loaded += async (object _, RoutedEventArgs _) =>
		{
            if (App.IsUiSmoke) { await RunUiSmokeAsync(); return; }
			ResetSavedSessionAsync();
			await SafeAsync(UpdateDevicesAsync);
			_deviceTimer.Start();
		};
		Closed += (object? _, EventArgs _) =>
		{
			_deviceTimer.Stop();
			_archiveScan?.Cancel();
            _mediaScanCancellation?.Cancel();
			_thumbnailCancellation?.Cancel();
			_store.Dispose();
			_windowsPhotos.Dispose();
		};
		Closing += async (object? _, CancelEventArgs args) =>
		{
            if (App.IsUiSmoke) return;
			if (_closeAfterSessionCleanup)
			{
				return;
			}
			args.Cancel = true;
			ClearAccountView();
			LoginButton.IsEnabled = false;
			using CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10.0));
			try
			{
				await _store.ClearSavedSessionsAsync(timeout.Token);
			}
			catch (Exception error)
			{
				RiftLog.Error("Очистка Apple ID при закрытии", error);
			}
			_closeAfterSessionCleanup = true;
			Close();
		};
	}

	private void ScheduleLayoutRefresh()
	{
		if (!_layoutRefreshPending)
		{
			_layoutRefreshPending = true;
			Dispatcher.BeginInvoke(DispatcherPriority.Render, (Action)(() =>
			{
				_layoutRefreshPending = false;
				UpdateResponsiveLayout();
			}));
		}
	}

	private RiftLayoutMetrics CurrentLayout()
	{
		return RiftLayoutMetrics.Measure((LayoutRoot.ActualWidth > 0.0) ? LayoutRoot.ActualWidth : Width, (LayoutRoot.ActualHeight > 0.0) ? LayoutRoot.ActualHeight : Height, _sidebarCollapsed, _sidebarExpandedOnNarrow);
	}

	private void ToggleSidebar(object sender, RoutedEventArgs e)
	{
		double oldWidth = SidebarColumn.ActualWidth;
		bool collapsed = CurrentLayout().SidebarCollapsed;
		_sidebarCollapsed = !collapsed;
		_sidebarExpandedOnNarrow = collapsed;
		UpdateResponsiveLayout();
		if (SystemParameters.ClientAreaAnimation)
		{
			SidebarColumn.BeginAnimation(ColumnDefinition.WidthProperty, new RiftGridLengthAnimation(oldWidth, SidebarColumn.Width.Value));
		}
	}

	private void ToggleApplicationInspector(object sender, RoutedEventArgs e)
	{
		_inspectorOpen = !_inspectorOpen;
		UpdateResponsiveLayout();
		if (_inspectorOpen)
		{
			RiftVisuals.Reveal(ApplicationInspectorCard);
		}
	}

	private void CloseApplicationInspector(object sender, RoutedEventArgs e)
	{
		_inspectorOpen = false;
		UpdateResponsiveLayout();
	}

	private void UpdateResponsiveLayout()
	{
		RiftLayoutMetrics m = CurrentLayout();
		if (Math.Abs(_targetSidebarWidth - m.SidebarWidth) > 0.1)
		{
			SidebarColumn.BeginAnimation(ColumnDefinition.WidthProperty, null);
			SidebarColumn.Width = new GridLength(m.SidebarWidth);
			_targetSidebarWidth = m.SidebarWidth;
		}
		SidebarBrandLabels.Visibility = (m.SidebarCollapsed ? Visibility.Collapsed : Visibility.Visible);
		SidebarHeading.Visibility = (m.SidebarCollapsed ? Visibility.Collapsed : Visibility.Visible);
		SidebarCollapse.Content = m.SidebarCollapsed ? "›" : "‹";
		SidebarCollapse.ToolTip = (m.SidebarCollapsed ? "Развернуть панель" : "Свернуть панель");
		foreach (Button item in SidebarNav.Children.OfType<Button>())
		{
			item.Padding = (m.SidebarCollapsed ? new Thickness(4.0) : new Thickness(8.0, 5.0, 8.0, 5.0));
			item.HorizontalContentAlignment = HorizontalAlignment.Stretch;
			if (!(item.Content is Grid row))
			{
				continue;
			}
			row.ColumnDefinitions[0].Width = (m.SidebarCollapsed ? new GridLength(1.0, GridUnitType.Star) : new GridLength(22.0));
			row.ColumnDefinitions[1].Width = (m.SidebarCollapsed ? new GridLength(0.0) : new GridLength(1.0, GridUnitType.Star));
			foreach (TextBlock item2 in row.Children.OfType<TextBlock>())
			{
				item2.Visibility = (m.SidebarCollapsed ? Visibility.Collapsed : Visibility.Visible);
			}
			foreach (System.Windows.Shapes.Path item3 in row.Children.OfType<System.Windows.Shapes.Path>())
			{
				item3.HorizontalAlignment = (m.SidebarCollapsed ? HorizontalAlignment.Center : HorizontalAlignment.Left);
			}
		}
		MainContentGrid.Margin = new Thickness(m.Padding, 12.0, m.Padding, 12.0);
		double viewport = ((PageHost.ActualHeight > 0.0) ? PageHost.ActualHeight : Math.Max(160.0, Height - 150.0));
		ApplicationsPageLayout.Height = Math.Max(280.0, viewport);
		DownloadsPageLayout.Height = Math.Max(240.0, viewport);
		FilesPageLayout.Height = Math.Max((MediaPanel.Visibility != Visibility.Visible) ? ((FileOperationPanel.Visibility == Visibility.Visible) ? 500 : 440) : ((MediaTransferPanel.Visibility == Visibility.Visible) ? 420 : 360), viewport);
		BackupsPageLayout.Height = Math.Max((BackupOperationCard.Visibility == Visibility.Visible) ? 520 : 360, viewport);
		HeaderBar.Margin = new Thickness(0.0, 0.0, 0.0, 10.0);
		HeaderBar.Padding = new Thickness(0.0, 0.0, 0.0, 8.0);
		bool twoHeaderRows = m.HeaderTwoRows && ContentTabs.Visibility == Visibility.Visible;
		Grid.SetRow(ContentTabsShell, 0);
		Grid.SetColumnSpan(ContentTabsShell, (!twoHeaderRows) ? 1 : 3);
		ContentTabsShell.Width = m.NavigationWidth;
		ContentTabsShell.HorizontalAlignment = HorizontalAlignment.Left;
		ContentTabsShell.Margin = new Thickness(0.0, 0.0, 0.0, twoHeaderRows ? 6 : 0);
		Grid.SetRow(DevicePicker, twoHeaderRows ? 1 : 0);
		Grid.SetRow(OperationsButton, twoHeaderRows ? 1 : 0);
		DevicePicker.Width = m.DeviceWidth;
		Button[] array = new Button[4] { ContentAppsTab, ContentFilesTab, ContentPhotosTab, ContentVideosTab };
		for (int i = 0; i < array.Length; i++)
		{
			if (!(array[i].Content is Grid row2))
			{
				continue;
			}
			foreach (System.Windows.Shapes.Path item4 in row2.Children.OfType<System.Windows.Shapes.Path>())
			{
				item4.Visibility = ((!m.TabIcons) ? Visibility.Collapsed : Visibility.Visible);
			}
		}
		OperationsButton.Width = 32.0;
		StatusToast.Width = Math.Min(360.0, m.ContentWidth);
		OperationsSurface.Width = Math.Min(320.0, Math.Max(180.0, m.ContentWidth - 16.0));
		OperationsSurface.MaxHeight = Math.Max(160.0, Math.Min(420.0, LayoutRoot.ActualHeight * 0.75));
		OperationsPopup.HorizontalOffset = 0.0 - (OperationsSurface.Width + 20.0 - 32.0);
		OperationsScroller.MaxHeight = Math.Max(60.0, OperationsSurface.MaxHeight - 90.0);
		bool stackBackupToolbar = m.ContentWidth < 800.0;
		Grid.SetRow(BackupLibraryTitle, 0);
		Grid.SetColumnSpan(BackupLibraryTitle, (!stackBackupToolbar) ? 1 : 3);
		BackupLibraryTitle.Margin = new Thickness(0.0, 0.0, 0.0, stackBackupToolbar ? 8 : 0);
		Grid.SetRow(BackupSearch, stackBackupToolbar ? 1 : 0);
		Grid.SetColumn(BackupSearch, (!stackBackupToolbar) ? 1 : 0);
		Grid.SetColumnSpan(BackupSearch, (!stackBackupToolbar) ? 1 : 2);
		Grid.SetRow(BackupRefreshButton, stackBackupToolbar ? 1 : 0);
		BackupLibraryToolbar.ColumnDefinitions[1].Width = new GridLength((!stackBackupToolbar) ? 240 : 0);
		ApplicationsLayout.ColumnDefinitions[1].Width = new GridLength(0);
		Grid.SetColumn(ApplicationInspectorCard, 0);
		Grid.SetColumnSpan(ApplicationInspectorCard, 2);
		ApplicationInspectorCard.Width = m.InspectorWidth;
		ApplicationInspectorCard.HorizontalAlignment = HorizontalAlignment.Right;
		ApplicationInspectorCard.VerticalAlignment = VerticalAlignment.Stretch;
		ApplicationInspectorCard.Visibility = (_inspectorOpen && !_archiveMode) ? Visibility.Visible : Visibility.Collapsed;
		ApplicationInspectorCard.BorderThickness = new Thickness((!m.InspectorInline) ? 1 : 0);
		InspectorToggle.Visibility = Visibility.Visible;
		InspectorToggle.Content = (_inspectorOpen ? "Скрыть сведения" : "Сведения");
		InspectorClose.Visibility = Visibility.Visible;
		TextBlock[] array2 = new TextBlock[5] { ApplicationsPageIntro, DownloadsPageIntro, FilesPageIntro, BackupsPageIntro, SettingsPageIntro };
		for (int i = 0; i < array2.Length; i++)
		{
			array2[i].Visibility = (m.ShortWindow ? Visibility.Collapsed : Visibility.Visible);
		}
		Grid.SetRow(SettingsAppearanceCard, m.StackPanels ? 1 : 0);
		Grid.SetColumn(SettingsAppearanceCard, (!m.StackPanels) ? 1 : 0);
		Grid.SetColumnSpan(SettingsAppearanceCard, (!m.StackPanels) ? 1 : 2);
		SettingsTopLayout.ColumnDefinitions[1].Width = (m.StackPanels ? new GridLength(0.0) : new GridLength(1.0, GridUnitType.Star));
		SettingsAccountCard.Margin = (m.StackPanels ? new Thickness(0.0, 0.0, 0.0, 10.0) : new Thickness(0.0, 0.0, 8.0, 12.0));
		SettingsAppearanceCard.Margin = (m.StackPanels ? new Thickness(0.0, 0.0, 0.0, 10.0) : new Thickness(8.0, 0.0, 0.0, 12.0));
		Grid.SetRow(SettingsBackupStorage, m.StackPanels ? 1 : 0);
		Grid.SetColumn(SettingsBackupStorage, (!m.StackPanels) ? 1 : 0);
		Grid.SetColumnSpan(SettingsBackupStorage, (!m.StackPanels) ? 1 : 2);
		StorageLayout.ColumnDefinitions[1].Width = (m.StackPanels ? new GridLength(0.0) : new GridLength(1.0, GridUnitType.Star));
		SettingsBackupStorage.Margin = (m.StackPanels ? new Thickness(0.0, 12.0, 0.0, 0.0) : new Thickness(16.0, 0.0, 0.0, 0.0));
		OverviewPhoneHost.Visibility = (m.HidePhone ? Visibility.Collapsed : Visibility.Visible);
		OverviewHeroGrid.ColumnDefinitions[0].Width = new GridLength((!m.HidePhone) ? (m.StackPanels ? 160 : 200) : 0);
		OverviewHeroGrid.ColumnDefinitions[3].Width = new GridLength((!m.StackPanels) ? 256 : 0);
		OverviewHeroPhone.Width = (m.StackPanels ? 142 : 176);
		OverviewHeroPhone.Height = (m.StackPanels ? 282 : 350);
		OverviewHeroDisconnected.Width = OverviewHeroPhone.Width;
		OverviewHeroDisconnected.Height = OverviewHeroPhone.Height;
		OverviewInformationPanel.Margin = (m.StackPanels ? new Thickness(12.0, 8.0, 0.0, 8.0) : new Thickness(20.0, 8.0, 20.0, 8.0));
		Grid.SetRow(OverviewMetrics, m.StackPanels ? 1 : 0);
		Grid.SetColumn(OverviewMetrics, (!m.StackPanels) ? 3 : 0);
		Grid.SetColumnSpan(OverviewMetrics, (!m.StackPanels) ? 1 : 4);
		OverviewMetrics.Columns = ((!m.StackPanels) ? 1 : m.MetricColumns);
		OverviewMetrics.Margin = (m.StackPanels ? new Thickness(0.0, 10.0, 0.0, 0.0) : new Thickness(10.0, 0.0, 0.0, 0.0));
		Grid.SetRow(OverviewFilesCard, m.StackPanels ? 1 : 0);
		Grid.SetColumn(OverviewFilesCard, (!m.StackPanels) ? 1 : 0);
		Grid.SetColumnSpan(OverviewFilesCard, (!m.StackPanels) ? 1 : 2);
		OverviewLowerGrid.ColumnDefinitions[1].Width = (m.StackPanels ? new GridLength(0.0) : new GridLength(1.0, GridUnitType.Star));
		OverviewAppsCard.Margin = (m.StackPanels ? new Thickness(0.0, 0.0, 0.0, 8.0) : new Thickness(0.0, 0.0, 8.0, 0.0));
		OverviewFilesCard.Margin = (m.StackPanels ? new Thickness(0.0) : new Thickness(8.0, 0.0, 0.0, 0.0));
		OverviewShortcuts.Columns = m.ContentWidth < 560 ? 1 : 3;
	}

	private void Navigate(object sender, RoutedEventArgs e)
	{
		Stopwatch opened = Stopwatch.StartNew();
		string selected = ((Button)sender).Tag?.ToString() ?? "Overview";
		string visiblePage;
		if (selected == "Content")
		{
			visiblePage = ((_contentTab == "Applications") ? "Applications" : "Files");
		}
		else
		{
			visiblePage = selected;
		}
		Dictionary<string, (ScrollViewer, string)> pages = new Dictionary<string, (ScrollViewer, string)>
		{
			["Overview"] = (OverviewPage, "Обзор"),
			["Applications"] = (ApplicationsPage, "Приложения"),
			["Downloads"] = (DownloadsPage, "Загрузки"),
			["Files"] = (FilesPage, "Файлы"),
			["Backups"] = (BackupsPage, "Резервные копии"),
			["Settings"] = (SettingsPage, "Настройки")
		};
		bool opening = (int)pages[visiblePage].Item1.Visibility > 0;
		foreach (var value in pages.Values)
		{
			value.Item1.Visibility = Visibility.Collapsed;
		}
		pages[visiblePage].Item1.Visibility = Visibility.Visible;
		if (opening)
		{
			RiftVisuals.Reveal(pages[visiblePage].Item1);
		}
		TextBlock pageTitle = PageTitle;
		string text = ((!(selected == "Content")) ? pages[visiblePage].Item2 : (_contentTab switch
		{
			"Files" => "Файлы", 
			"Photos" => "Фото", 
			"Videos" => "Видео", 
			_ => "Приложения", 
		}));
		pageTitle.Text = text;
		ContentTabs.Visibility = ((!(selected == "Content")) ? Visibility.Collapsed : Visibility.Visible);
		HeaderBreadcrumb.Visibility = Visibility.Collapsed;
		UpdateContentTabs();
		SetSelectedNavigation(selected);
		if (selected != "Content")
		{
			_inspectorOpen = false;
		}
		UpdateResponsiveLayout();
		if (!App.IsUiSmoke && visiblePage == "Files" && FileLocationPicker.ItemsSource == null)
		{
			SafeAsync(UpdateFileLocationsAsync);
		}
		if (((visiblePage == "Files") & opening) && MediaPanel.Visibility == Visibility.Visible)
		{
			SafeAsync(LoadMediaAsync);
		}
		if (visiblePage == "Applications" && (object)SelectedDevice != null && InstalledAppsList.ItemsSource == null)
		{
			LoadInstalledApps(sender, e);
		}
		RiftLog.Info($"UI: раздел {selected} показан за {opened.ElapsedMilliseconds} мс");
	}

	private void NavigateTo(string page)
	{
		bool flag;
		switch (page)
		{
		case "Applications":
		case "Files":
		case "Photos":
		case "Videos":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			_contentTab = page;
			page = "Content";
		}
		Button button = SidebarNav.Children.OfType<Button>().First((Button item) => item.Tag?.ToString() == page);
		Navigate(button, new RoutedEventArgs());
		if (page == "Content")
		{
			if (_contentTab == "Photos")
			{
				ShowPhotos(this, new RoutedEventArgs());
			}
			else if (_contentTab == "Videos")
			{
				ShowVideos(this, new RoutedEventArgs());
			}
			else if (_contentTab == "Files")
			{
				ShowFileManager(this, new RoutedEventArgs());
			}
		}
	}

	private void ContentTabClicked(object sender, RoutedEventArgs e)
	{
		NavigateTo(((FrameworkElement)sender).Tag?.ToString() ?? "Applications");
	}

	private void UpdateContentTabs()
	{
		Button[] array = new Button[4] { ContentAppsTab, ContentFilesTab, ContentPhotosTab, ContentVideosTab };
		foreach (Button obj in array)
		{
			bool active = string.Equals(obj.Tag?.ToString(), _contentTab, StringComparison.Ordinal);
			obj.SetResourceReference(Control.BackgroundProperty, active ? "RiftSelected" : "RiftSurface");
			obj.SetResourceReference(Control.ForegroundProperty, active ? "RiftSelectedText" : "RiftText");
		}
	}

	private void OpenLibraryTools(object sender, RoutedEventArgs e)
	{
		Button button = (Button)sender;
		button.ContextMenu.PlacementTarget = button;
		button.ContextMenu.IsOpen = true;
	}

	private void QuickFiles(object sender, RoutedEventArgs e)
	{
		NavigateTo("Files");
	}

	private void QuickBackups(object sender, RoutedEventArgs e)
	{
		NavigateTo("Backups");
	}

	private void QuickDownloads(object sender, RoutedEventArgs e)
	{
		NavigateTo("Downloads");
	}

	private void QuickApplications(object sender, RoutedEventArgs e)
	{
		NavigateTo("Applications");
	}

	private void ShowInstalledMode(object sender, RoutedEventArgs e)
	{
		SetApplicationMode(appleId: false);
	}

	private void ShowAppleIdMode(object sender, RoutedEventArgs e)
	{
		SetApplicationMode(appleId: true);
	}

	private void SetApplicationMode(bool appleId)
	{
        _archiveMode = false;
        if (IpaArchivePanel != null) IpaArchivePanel.Visibility = Visibility.Collapsed;
        if (ArchiveModeButton != null) { ArchiveModeButton.SetResourceReference(Control.BackgroundProperty, "RiftSurfaceSecondary"); ArchiveModeButton.SetResourceReference(Control.ForegroundProperty, "RiftText"); }
		bool flag = _appleIdMode != appleId;
		_appleIdMode = appleId;
		InstalledAppsPanel.Visibility = (Visibility)(appleId ? 2u : 0u);
		AppleIdAppsPanel.Visibility = (Visibility)((!appleId) ? 2u : 0u);
		if (flag)
		{
			RiftVisuals.Reveal(appleId ? AppleIdAppsPanel : InstalledAppsPanel);
		}
		(Button, bool)[] array = new (Button, bool)[2]
		{
			(InstalledModeButton, !appleId),
			(AppleIdModeButton, appleId)
		};
		for (int i = 0; i < array.Length; i++)
		{
			var (button, active) = array[i];
			button.SetResourceReference(Control.BackgroundProperty, active ? "RiftSelected" : "RiftSurface");
			if (active)
			{
				button.SetResourceReference(Control.ForegroundProperty, "RiftSelectedText");
			}
			else
			{
				button.SetResourceReference(Control.ForegroundProperty, "RiftText");
			}
		}
		UpdateInspector();
        UpdateSelectionActions();
	}

	private void ApplicationSelectionChanged(object sender, SelectionChangedEventArgs e)
	{
        UpdateSelectionActions();
		UpdateInspector();
	}

	private void UpdateInspector()
	{
		InspectorStoreActions.Visibility = Visibility.Collapsed;
		InspectorDeviceActions.Visibility = Visibility.Collapsed;
		InspectorInstallLocal.Visibility = Visibility.Collapsed;
		InspectorMore.Visibility = Visibility.Visible;
		if (_appleIdMode && AppList.SelectedItem is StoreAppTile { App: var store } storeTile)
		{
			InspectorIcon.Source = storeTile.Icon;
			InspectorName.Text = store.Name;
			InspectorBundle.Text = (string.IsNullOrWhiteSpace(store.BundleId) ? $"Adam ID: {store.AdamId}" : store.BundleId);
			string saved = FindSavedIpa(store);
			InspectorVersion.Text = "—";
			InspectorDeveloper.Text = (string.IsNullOrEmpty(store.Developer) ? "—" : store.Developer);
			InspectorAdam.Text = store.AdamId.ToString();
			InspectorLibrary.Text = ((saved == null) ? "Нет IPA" : System.IO.Path.GetFileName(saved));
			TextBlock inspectorDetail = InspectorDetail;
			decimal? price = store.Price;
			string text;
			if (price.HasValue)
			{
				decimal price2 = price.GetValueOrDefault();
				text = $"Цена в каталоге: {price2:0.##}";
			}
			else
			{
				text = "";
			}
			inspectorDetail.Text = text;
			InspectorStoreActions.Visibility = Visibility.Visible;
			InspectorAcquireFree.Visibility = (Visibility)((!(store.Price == (decimal?)0m)) ? 2u : 0u);
			InspectorInstallLocal.Visibility = (Visibility)((saved == null) ? 2u : 0u);
			SetInspectorMore(store.AdamId, saved);
		}
		else if (!_appleIdMode && InstalledAppsList.SelectedItem is InstalledAppTile { App: var installed } tile)
		{
			InspectorIcon.Source = tile.Icon;
			InspectorName.Text = installed.Name;
			InspectorBundle.Text = installed.BundleId;
			InspectorVersion.Text = installed.Version;
			InspectorDeveloper.Text = "—";
			InspectorAdam.Text = installed.AdamId?.ToString() ?? "—";
			StoreApp app = SelectedInspectorApp();
			string saved2 = (((object)app == null) ? null : FindSavedIpa(app));
			InspectorLibrary.Text = ((saved2 == null) ? "На устройстве" : ("На устройстве · " + System.IO.Path.GetFileName(saved2)));
			InspectorDetail.Text = "";
			InspectorDeviceActions.Visibility = Visibility.Visible;
			SetInspectorMore(app?.AdamId, saved2);
		}
		else
		{
			InspectorIcon.Source = null;
			InspectorName.Text = "Выберите приложение";
			InspectorBundle.Text = "Сведения и доступные действия появятся здесь.";
			InspectorVersion.Text = "—";
			InspectorDeveloper.Text = "—";
			InspectorAdam.Text = "—";
			InspectorLibrary.Text = "—";
			InspectorDetail.Text = "";
			InspectorVersions.IsEnabled = false;
			InspectorRevealLocal.IsEnabled = false;
			InspectorExportLocal.IsEnabled = false;
			InspectorDeleteLocal.IsEnabled = false;
		}
	}

	private StoreApp? SelectedInspectorApp()
	{
		if (_appleIdMode)
		{
			return (AppList.SelectedItem as StoreAppTile)?.App;
		}
		object selectedItem = InstalledAppsList.SelectedItem;
		InstalledAppTile tile = selectedItem as InstalledAppTile;
		if (tile == null)
		{
			return null;
		}
		StoreApp storeApp = _purchasedApps.FirstOrDefault((StoreApp app) => string.Equals(app.BundleId, tile.BundleId, StringComparison.OrdinalIgnoreCase));
		if ((object)storeApp == null)
		{
			long? adamId = tile.App.AdamId;
			if (adamId.HasValue)
			{
				long id = adamId.GetValueOrDefault();
				if (id > 0)
				{
					storeApp = new StoreApp(id, tile.App.Name, tile.BundleId, "");
					goto IL_00c8;
				}
			}
			return null;
		}
		goto IL_00c8;
		IL_00c8:
		return storeApp;
	}

	private void SetInspectorMore(long? adamId, string? saved)
	{
		InspectorMore.Visibility = Visibility.Visible;
		InspectorVersions.IsEnabled = _authorizedThisRun && adamId.HasValue && adamId.GetValueOrDefault() > 0;
		InspectorRevealLocal.IsEnabled = saved != null;
		InspectorExportLocal.IsEnabled = saved != null;
		InspectorDeleteLocal.IsEnabled = saved != null;
	}

	private string? FindSavedIpa(StoreApp store)
	{
		if (!Directory.Exists(_downloadsDirectory))
		{
			return null;
		}
		try
		{
			return Directory.EnumerateFiles(_downloadsDirectory, $"*-{store.AdamId}.ipa").FirstOrDefault();
		}
		catch (IOException)
		{
			return null;
		}
	}

	private void InstallSelectedLocal(object sender, RoutedEventArgs e)
	{
		SafeAsync(async () =>
		{
			RiftDevice device = SelectedDevice;
			if ((object)device == null || !(AppList.SelectedItem is StoreAppTile { App: var app }))
			{
				throw new IOException("Выберите приложение и подключите iPhone.");
			}
			string path = FindSavedIpa(app) ?? throw new FileNotFoundException("IPA не найден в библиотеке.");
			SetStatus("Установка " + app.Name + "…");
			await _devices.InstallAsync(device, path, (string line) =>
			{
				RiftLog.Info(line);
			}, CancellationToken.None);
			SetStatus("Установлено: " + app.Name, NoticeKind.Success);
		});
	}

	private void RevealSelectedLocal(object sender, RoutedEventArgs e)
	{
		StoreApp app = SelectedInspectorApp();
		if ((object)app != null)
		{
			string path = FindSavedIpa(app);
			if (path != null)
			{
				Process.Start(new ProcessStartInfo("explorer.exe")
				{
					UseShellExecute = true,
					ArgumentList = { "/select,", path }
				});
			}
		}
	}

	private void ShowSelectedVersions(object sender, RoutedEventArgs e)
	{
		SafeAsync(async () =>
		{
			RequireLogin();
			StoreApp app = SelectedInspectorApp();
			if ((object)app == null || app.AdamId <= 0)
			{
				return;
			}
			InspectorVersions.IsEnabled = false;
			try
			{
				IReadOnlyList<string> ids = await _store.ListVersionsAsync(app.AdamId);
				RiftAlertWindow.ShowInfo(this, "Версии — " + app.Name, (ids.Count == 0) ? "Доступных сборок не найдено." : "Идентификаторы сборок App Store (не номера версий приложения):", (ids.Count == 0) ? null : string.Join(Environment.NewLine, ids));
			}
			finally
			{
				UpdateInspector();
			}
		});
	}

	private void ExportSelectedLocal(object sender, RoutedEventArgs e)
	{
		SafeAsync(() =>
		{
			StoreApp storeApp = SelectedInspectorApp();
			if ((object)storeApp != null)
			{
				string text = FindSavedIpa(storeApp);
				if (text != null)
				{
					SaveFileDialog saveFileDialog = new SaveFileDialog
					{
						Title = "Экспортировать IPA",
						FileName = System.IO.Path.GetFileName(text),
						DefaultExt = ".ipa",
						Filter = "IPA (*.ipa)|*.ipa"
					};
					if (saveFileDialog.ShowDialog(this) == true && !System.IO.Path.GetFullPath(saveFileDialog.FileName).Equals(System.IO.Path.GetFullPath(text), StringComparison.OrdinalIgnoreCase))
					{
						File.Copy(text, saveFileDialog.FileName, overwrite: true);
						SetStatus("IPA экспортирован: " + storeApp.Name, NoticeKind.Success);
					}
					return Task.CompletedTask;
				}
			}
			throw new FileNotFoundException("IPA не найден в библиотеке.");
		});
	}

	private void DeleteSelectedLocal(object sender, RoutedEventArgs e)
	{
		SafeAsync(() =>
		{
			StoreApp storeApp = SelectedInspectorApp();
			if ((object)storeApp != null)
			{
				string text = FindSavedIpa(storeApp);
				if (text != null)
				{
					if (!RiftAlertWindow.Confirm(this, "Удалить IPA из библиотеки?", "Файл «" + System.IO.Path.GetFileName(text) + "» будет удалён с этого компьютера. Приложение на iPhone не изменится.", "Удалить"))
					{
						return Task.CompletedTask;
					}
					File.Delete(text);
					UpdateInspector();
					SetStatus("IPA удалён из библиотеки: " + storeApp.Name, NoticeKind.Success);
					return Task.CompletedTask;
				}
			}
			return Task.CompletedTask;
		});
	}

	private void SetSelectedNavigation(string selected)
	{
		foreach (Button button in SidebarNav.Children.OfType<Button>())
		{
			bool flag = string.Equals(button.Tag?.ToString(), selected, StringComparison.Ordinal);
			if (flag)
			{
				button.SetResourceReference(Control.BackgroundProperty, "NetDeckSidebarSelected");
			}
			else
			{
				button.Background = Brushes.Transparent;
			}
			if (flag)
			{
				button.SetResourceReference(Control.ForegroundProperty, "NetDeckSidebarText");
			}
			else
			{
				button.SetResourceReference(Control.ForegroundProperty, "NetDeckSidebarMuted");
			}
		}
	}

	private async Task SafeAsync(Func<Task> operation)
	{
		try
		{
			await operation();
		}
		catch (OperationCanceledException)
		{
			SetStatus("Операция отменена.", NoticeKind.Warning);
		}
		catch (Exception error)
		{
			RiftLog.Error("Операция", error);
			if (RiftAlertWindow.ShowError(this, error, canRetry: true))
			{
				SafeAsync(operation);
			}
			else
			{
				SetStatus(RiftAlertWindow.Describe(error).Title, NoticeKind.Error);
			}
		}
	}

	private void SetStatus(string text, NoticeKind kind = NoticeKind.Information)
	{
		Dispatcher.Invoke(() =>
		{
			_noticeGeneration++;
			ScaleTransform scaleTransform = (ScaleTransform)StatusLifetime.RenderTransform;
			scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, null);
			scaleTransform.ScaleX = 1.0;
			scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.0, 0.0, TimeSpan.FromSeconds((kind == NoticeKind.Error) ? 8 : ((kind == NoticeKind.Warning) ? 6 : 4)))
			{
				FillBehavior = FillBehavior.HoldEnd
			});
			StatusText.Text = text;
			TextBlock statusTitle = StatusTitle;
			statusTitle.Text = kind switch
			{
				NoticeKind.Success => "Готово", 
				NoticeKind.Warning => "Внимание", 
				NoticeKind.Error => "Ошибка", 
				_ => "Rift Manager", 
			};
			System.Windows.Shapes.Path statusIcon = StatusIcon;
			NoticeKind noticeKind = kind;
			System.Windows.Shapes.Path path = statusIcon;
			FrameworkElement frameworkElement = this;
			path.Data = (Geometry)frameworkElement.FindResource(noticeKind switch
			{
				NoticeKind.Success => (object)"IconCheck", 
				NoticeKind.Error => "IconCloseCircle", 
				_ => "IconInfo", 
			});
			statusIcon = StatusIcon;
			string name = kind switch
			{
				NoticeKind.Success => "RiftSuccess", 
				NoticeKind.Warning => "RiftWarning", 
				NoticeKind.Error => "RiftError", 
				_ => "RiftAccentText", 
			};
			statusIcon.SetResourceReference(Shape.StrokeProperty, name);
			StatusToast.Visibility = Visibility.Visible;
			RiftVisuals.Reveal(StatusToast);
			_statusTimer.Stop();
			DispatcherTimer statusTimer = _statusTimer;
			statusTimer.Interval = kind switch
			{
				NoticeKind.Error => TimeSpan.FromSeconds(8.0), 
				NoticeKind.Warning => TimeSpan.FromSeconds(6.0), 
				_ => TimeSpan.FromSeconds(4.0), 
			};
			_statusTimer.Start();
		});
	}

	private void HideStatusToast()
	{
		if (StatusToast.Visibility != Visibility.Visible)
		{
			return;
		}
		int generation = ++_noticeGeneration;
		RiftVisuals.Hide(StatusToast, () =>
		{
			if (_noticeGeneration == generation)
			{
				StatusToast.Visibility = Visibility.Collapsed;
			}
		});
	}

	private void DismissStatus(object sender, RoutedEventArgs e)
	{
		_statusTimer.Stop();
		HideStatusToast();
	}

	private async Task PollDevicesAsync()
	{
		if (_devicePollBusy)
		{
			return;
		}
		_devicePollBusy = true;
		try
		{
			IReadOnlyList<string> ids = await _devices.GetConnectedIdsAsync();
			string[] known = _deviceSelection.Devices.Select((RiftDevice device) => device.Udid).ToArray();
			if (ids.SequenceEqual(known))
			{
				_missingDevicePolls = 0;
			}
			else if (ids.Count != 0 || known.Length == 0 || ++_missingDevicePolls >= 2)
			{
				_missingDevicePolls = 0;
				await UpdateDevicesAsync(showStatus: false);
			}
		}
		catch (Exception error)
		{
			RiftLog.Error("Автоматическое обнаружение iPhone", error);
		}
		finally
		{
			_devicePollBusy = false;
		}
	}

	private Task UpdateDevicesAsync()
	{
		return UpdateDevicesAsync(showStatus: true);
	}

	private async Task UpdateDevicesAsync(bool showStatus)
	{
		int generation = ++_deviceRefreshGeneration;
		if (!RuntimeCheck.Inspect().DeviceToolsAvailable)
		{
			DeviceSummary.Text = "Компоненты работы с iPhone отсутствуют. Откройте Настройки.";
			return;
		}
		if (showStatus)
		{
			SetStatus("Поиск устройств…");
		}
		IReadOnlyList<RiftDevice> list = await _devices.GetDevicesAsync();
		if (generation != _deviceRefreshGeneration)
		{
			return;
		}
		_deviceSelection.UpdateDevices(list);
		IReadOnlyList<RiftDevice> displayed = DevicePicker.ItemsSource as IReadOnlyList<RiftDevice>;
		_updatingDevicePicker = true;
		try
		{
			if (displayed == null || !displayed.SequenceEqual(list))
			{
				DevicePicker.ItemsSource = list;
			}
			DevicePicker.SelectedItem = SelectedDevice;
		}
		finally
		{
			_updatingDevicePicker = false;
		}
		DeviceSummary.Text = ((list.Count == 0) ? "iPhone не подключён. Разблокируйте его и подтвердите доверие к компьютеру." : $"Подключено устройств: {list.Count}");
		if (showStatus)
		{
			SetStatus((list.Count == 0) ? "Устройства не найдены" : "Устройство подключено", (list.Count != 0) ? NoticeKind.Success : NoticeKind.Warning);
		}
		SafeAsync(RefreshOverviewTelemetryAsync);
	}

	private async Task RefreshOverviewTelemetryAsync()
	{
		int generation = ++_telemetryGeneration;
		RiftDevice device = SelectedDevice;
		if (device == null)
		{
			ClearOverviewTelemetry();
			return;
		}
		try
		{
			using CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15.0));
			DeviceTelemetry telemetry = await _devices.GetTelemetryAsync(device, timeout.Token);
			if (generation != _telemetryGeneration || !string.Equals(device.Udid, SelectedDevice?.Udid, StringComparison.OrdinalIgnoreCase))
			{
				return;
			}
			if (telemetry.HasStorage)
			{
				long total = telemetry.TotalBytes.Value;
				long free = telemetry.FreeBytes.Value;
				OverviewStorageUsed.Text = FormatGigabytes(total - free);
				OverviewStorageTotal.Text = "из " + FormatGigabytes(total);
				OverviewStorageFree.Text = "Свободно " + FormatGigabytes(free);
				OverviewStorageProgress.Value = 100.0 * (double)(total - free) / (double)total;
			}
			else
			{
				OverviewStorageUsed.Text = "—";
				OverviewStorageTotal.Text = "Данные недоступны";
				OverviewStorageFree.Text = "Свободное место: —";
				OverviewStorageProgress.Value = 0.0;
			}
			OverviewBatteryPercent.Text = (telemetry.HasBattery ? $"{telemetry.BatteryPercent}%" : "—");
			OverviewBatteryProgress.Value = (telemetry.HasBattery ? telemetry.BatteryPercent.Value : 0);
			if (!telemetry.HasStorage || !telemetry.HasBattery)
			{
				RiftLog.Info("Не все показатели устройства доступны через ideviceinfo; не показываем неподтверждённые значения.");
			}
		}
		catch (Exception error)
		{
			if (generation == _telemetryGeneration)
			{
				ClearOverviewTelemetry();
			}
			RiftLog.Error("Чтение памяти и аккумулятора", error);
		}
	}

	private void ClearOverviewTelemetry()
	{
		OverviewStorageUsed.Text = "—";
		OverviewStorageTotal.Text = "Данные недоступны";
		OverviewStorageFree.Text = "Свободное место: —";
		OverviewStorageProgress.Value = 0.0;
		OverviewBatteryPercent.Text = "—";
		OverviewBatteryProgress.Value = 0.0;
	}

	private static string FormatGigabytes(long bytes)
	{
		return ((double)bytes / 1000000000.0).ToString("0.#", CultureInfo.GetCultureInfo("ru-RU")) + " ГБ";
	}

	private void ClearAccountView(string status = "Не выполнен вход в Apple ID")
	{
		_authorizedThisRun = false;
		_activeAccount = null;
		HeaderAccountButton.Content = "Войти в Apple ID";
		SettingsLoginButton.Content = "Войти в Apple ID";
		_accountDeviceUdid = null;
		foreach (DownloadJob job in _jobs)
		{
			job.Cancellation.Cancel();
		}
		_storeBrowseCancellation?.Cancel();
		_storeArtworkCancellation?.Cancel();
		_purchasedApps = Array.Empty<StoreApp>();
		AppList.ItemsSource = null;
		TextBlock accountStatus = AccountStatus;
		TextBlock overviewAccount = OverviewAccount;
		string text = (SettingsAccount.Text = status);
		string text3 = text;
		text = (overviewAccount.Text = text3);
		string text5 = text;
		accountStatus.Text = text5;
		AppleAppsStatus.Text = "Войдите в Apple ID для просмотра библиотеки и поиска.";
		UpdateInspector();
        UpdateSelectionActions();
	}

	private async Task ResetSavedSessionAsync()
	{
		if (_sessionResetInProgress)
		{
			return;
		}
		_sessionResetInProgress = true;
		LoginButton.IsEnabled = false;
		ClearAccountView("Для Apple ID требуется вход");
		try
		{
			await _store.ClearSavedSessionsAsync();
			RiftLog.Info("Apple ID: сохранённые сессии удалены; требуется явный вход.");
		}
		catch (Exception error)
		{
			RiftLog.Error("Очистка сохранённой сессии Apple ID", error);
			AppleAppsStatus.Text = "Не удалось очистить прошлую сессию. Повторите вход; старая учётная запись не используется.";
		}
		finally
		{
			_sessionResetInProgress = false;
			LoginButton.IsEnabled = !_loginInProgress && !_logoutInProgress;
		}
	}

	private void RefreshDevices(object sender, RoutedEventArgs e)
	{
		SafeAsync(UpdateDevicesAsync);
	}

	private void DeviceChanged(object sender, SelectionChangedEventArgs e)
	{
		if (!_updatingDevicePicker)
		{
			_deviceSelection.Select(DevicePicker.SelectedItem as RiftDevice);
			SafeAsync(RefreshOverviewTelemetryAsync);
		}
	}

	private void ApplySelectedDevice(RiftDevice? selected)
	{
		_telemetryGeneration++;
		ClearOverviewTelemetry();
		if (_authorizedThisRun && (object)selected != null)
		{
			if (_accountDeviceUdid == null)
			{
				_accountDeviceUdid = selected.Udid;
			}
			else if (!string.Equals(_accountDeviceUdid, selected.Udid, StringComparison.OrdinalIgnoreCase))
			{
				RiftLog.Info("Apple ID: выбран другой iPhone; старая сессия сбрасывается.");
				ResetSavedSessionAsync();
			}
		}
		if ((object)selected != null)
		{
			SidebarDeviceName.Text = selected.ModelName;
			SidebarDeviceStatus.Text = "Подключено";
			SidebarPhoneImage.Visibility = Visibility.Collapsed;
			DeviceSummary.Text = "Устройство подключено";
			OverviewUserName.Text = selected.Name;
			OverviewModel.Text = selected.ModelName;
			OverviewIOS.Text = selected.SystemVersion;
			OverviewProductType.Text = selected.ProductType;
			OverviewDeviceName.Text = selected.ModelName;
			OverviewDeviceMeta.Text = selected.Name + " · iOS " + selected.SystemVersion;
			OverviewDeviceMeta.ToolTip = $"{selected.Name}\n{selected.ModelName} · iOS {selected.SystemVersion}\nUDID: {selected.Udid}";
			OverviewDeviceId.Text = "UDID: " + selected.Udid;
			OverviewDeviceId.ToolTip = selected.Udid;
			BackupDeviceName.Text = selected.ModelName;
			BackupDeviceInfo.Text = selected.Name + " · iOS " + selected.SystemVersion;
			BackupDeviceStatus.Text = "●  Подключено";
			CreateBackupButton.IsEnabled = _backupCancellation == null;
		}
		else
		{
			SidebarDeviceName.Text = "Нет устройства";
			SidebarDeviceStatus.Text = "Подключите iPhone";
			SidebarPhoneImage.Visibility = Visibility.Collapsed;
			TextBlock overviewUserName = OverviewUserName;
			TextBlock overviewModel = OverviewModel;
			TextBlock overviewIOS = OverviewIOS;
			string text = (OverviewProductType.Text = "—");
			string text3 = (overviewIOS.Text = text);
			string text5 = (overviewModel.Text = text3);
			overviewUserName.Text = text5;
			OverviewDeviceName.Text = "NetDeck";
			OverviewDeviceMeta.Text = "Подключите iPhone или iPad, чтобы начать работу.";
			OverviewDeviceMeta.ToolTip = null;
			OverviewDeviceId.Text = "UDID: —";
			OverviewDeviceId.ToolTip = null;
			BackupDeviceName.Text = "Устройство не подключено";
			BackupDeviceInfo.Text = "Подключите iPhone или iPad";
			BackupDeviceStatus.Text = "●  Нет подключения";
			CreateBackupButton.IsEnabled = false;
		}
		UpdateOverviewHero(selected != null);
		if (FileLocationPicker != null)
		{
			_fileLocationsDevice = null;
			FileLocationPicker.ItemsSource = null;
			FileList.ItemsSource = null;
			MediaList.ItemsSource = null;
			_mediaItems = Array.Empty<MediaItem>();
			_filteredMedia = Array.Empty<MediaItem>();
			_thumbnailCancellation?.Cancel();
			_mediaScanCancellation?.Cancel();
			_mediaScanGeneration++;
		}
		_installedApps = Array.Empty<InstalledApp>();
		_installedAppTiles = Array.Empty<InstalledAppTile>();
		OverviewInstalledPreview.ItemsSource = null;
		OverviewAppsEmpty.Visibility = Visibility.Visible;
		OverviewAppsEmpty.Text = ((selected == null) ? "Подключите iPhone, чтобы увидеть приложения." : "Чтение приложений устройства…");
		_iconCancellation?.Cancel();
		_installedMetadataCancellation?.Cancel();
		if (InstalledAppsList != null)
		{
			InstalledAppsList.ItemsSource = null;
		}
		if (InstalledAppsStatus != null)
		{
			InstalledAppsStatus.Text = (((object)selected == null) ? "Подключите iPhone, чтобы увидеть приложения." : "Чтение приложений устройства…");
		}
		if ((object)selected != null && ApplicationsPage.Visibility == Visibility.Visible)
		{
			LoadInstalledApps(this, new RoutedEventArgs());
		}
	}

	private void UpdateOverviewHero(bool connected)
	{
		int generation = ++_heroAnimationGeneration;
		FrameworkElement[] panels = new FrameworkElement[4] { OverviewHeroPanelApplications, OverviewHeroPanelFiles, OverviewHeroPanelBackups, OverviewHeroPanelDownloads };
		if (!SystemParameters.ClientAreaAnimation)
		{
			OverviewHeroPhone.BeginAnimation(UIElement.OpacityProperty, null);
			OverviewHeroPhone.Opacity = (connected ? 1 : 0);
			OverviewHeroPhone.Visibility = ((!connected) ? Visibility.Collapsed : Visibility.Visible);
			OverviewHeroPanels.Visibility = ((!connected) ? Visibility.Collapsed : Visibility.Visible);
			OverviewHeroPanels.Opacity = (connected ? 1 : 0);
			OverviewHeroDisconnected.Visibility = (connected ? Visibility.Collapsed : Visibility.Visible);
			FrameworkElement[] array = panels;
			foreach (FrameworkElement obj in array)
			{
				obj.BeginAnimation(UIElement.OpacityProperty, null);
				obj.Opacity = (connected ? 1 : 0);
				obj.RenderTransform = new TranslateTransform();
			}
			return;
		}
		if (connected)
		{
			OverviewHeroDisconnected.Visibility = Visibility.Collapsed;
			OverviewHeroPhone.Visibility = Visibility.Visible;
			OverviewHeroPanels.Visibility = Visibility.Visible;
			OverviewHeroPanels.Opacity = 1.0;
			OverviewHeroPhone.BeginAnimation(UIElement.OpacityProperty, HeroFade(0.0, 1.0, 260, 0));
			for (int j = 0; j < panels.Length; j++)
			{
				TranslateTransform slide = new TranslateTransform();
				panels[j].RenderTransform = slide;
				slide.BeginAnimation(TranslateTransform.XProperty, HeroFade(-35.0, 0.0, 260, 90 + j * 85));
				panels[j].BeginAnimation(UIElement.OpacityProperty, HeroFade(0.0, 1.0, 220, 90 + j * 85));
			}
			return;
		}
		for (int k = 0; k < panels.Length; k++)
		{
			TranslateTransform slide2 = new TranslateTransform();
			panels[k].RenderTransform = slide2;
			slide2.BeginAnimation(TranslateTransform.XProperty, HeroFade(0.0, -35.0, 190, (panels.Length - 1 - k) * 45));
			panels[k].BeginAnimation(UIElement.OpacityProperty, HeroFade(1.0, 0.0, 170, (panels.Length - 1 - k) * 45));
		}
		DoubleAnimation phoneFade = HeroFade(1.0, 0.0, 190, 170);
		phoneFade.Completed += (object? _, EventArgs _) =>
		{
			if (generation == _heroAnimationGeneration)
			{
				OverviewHeroPhone.Visibility = Visibility.Collapsed;
				OverviewHeroPanels.Visibility = Visibility.Collapsed;
				OverviewHeroDisconnected.Visibility = Visibility.Visible;
			}
		};
		OverviewHeroPhone.BeginAnimation(UIElement.OpacityProperty, phoneFade);
	}

	private static DoubleAnimation HeroFade(double from, double to, int durationMs, int delayMs)
	{
		return new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(durationMs))
		{
			BeginTime = TimeSpan.FromMilliseconds(delayMs),
			FillBehavior = FillBehavior.HoldEnd,
			EasingFunction = new QuadraticEase
			{
				EasingMode = EasingMode.EaseInOut
			}
		};
	}

	private void HeaderAccountClicked(object sender, RoutedEventArgs e)
	{
		if (_authorizedThisRun)
		{
			Logout(sender, e);
		}
		else
		{
			Login(sender, e);
		}
	}

	private void Login(object sender, RoutedEventArgs e)
	{
		SafeAsync(() =>
		{
			if (_loginInProgress)
			{
				return Task.CompletedTask;
			}
			if (_sessionResetInProgress)
			{
				SetStatus("Дождитесь очистки прошлой сессии Apple ID.");
				return Task.CompletedTask;
			}
			if (_logoutInProgress)
			{
				SetStatus("Дождитесь завершения выхода из Apple ID.");
				return Task.CompletedTask;
			}
			AppleSignInDialog dialog = new AppleSignInDialog
			{
				Owner = this
			};
			_loginInProgress = true;
			LoginButton.IsEnabled = false;
			try
			{
				dialog.AuthenticateAsync = async (string email, string password, Action<string> progress, CancellationToken token) =>
				{
					ClearAccountView();
					await _store.ClearSavedSessionsAsync(token);
					await _store.LoginAsync(email, password, dialog.RequestCodeAsync, progress, token);
					string account = await _store.GetAccountAsync(token);
					if (account == null)
					{
						throw new IOException("Ядро Apple ID не подтвердило вход.");
					}
					_authorizedThisRun = true;
                    UpdateSelectionActions();
					_activeAccount = account;
					HeaderAccountButton.Content = "Выйти";
					SettingsLoginButton.Content = "Выйти";
					_accountDeviceUdid = SelectedDevice?.Udid;
					TextBlock accountStatus = AccountStatus;
					TextBlock overviewAccount = OverviewAccount;
					string text = (SettingsAccount.Text = account);
					string text3 = text;
					text = (overviewAccount.Text = text3);
					string text5 = text;
					accountStatus.Text = text5;
					AppleAppsStatus.Text = "Apple ID подключён. Загружаем покупки…";
					UpdateInspector();
				};
				if (dialog.ShowDialog() == true)
				{
					SetStatus("Вход в Apple ID завершён", NoticeKind.Success);
					LoadPurchases(sender, e);
				}
			}
			finally
			{
				_loginInProgress = false;
				LoginButton.IsEnabled = !_sessionResetInProgress && !_logoutInProgress;
			}
			return Task.CompletedTask;
		});
	}

	private void Logout(object sender, RoutedEventArgs e)
	{
		SafeAsync(async () =>
		{
			if (_logoutInProgress || _loginInProgress)
			{
				return;
			}
			_logoutInProgress = true;
			LoginButton.IsEnabled = false;
			ClearAccountView();
			try
			{
				await _store.LogoutAsync();
				SetStatus("Вы вышли из Apple ID", NoticeKind.Success);
			}
			finally
			{
				_logoutInProgress = false;
				LoginButton.IsEnabled = !_sessionResetInProgress;
			}
		});
	}

	private void LoadPurchases(object sender, RoutedEventArgs e)
	{
		SafeAsync(async () =>
		{
			RequireLogin();
			SetStatus("Получение списка приложений…");
			AppleAppsStatus.Text = "Загрузка библиотеки покупок…";
			try
			{
				_storeBrowseCancellation?.Cancel();
				_storeBrowseCancellation = new CancellationTokenSource();
				CancellationToken token = _storeBrowseCancellation.Token;
				IReadOnlyList<StoreApp> apps = await _store.GetPurchasesAsync(token, async (IReadOnlyList<StoreApp> loaded, int page) =>
				{
					await Dispatcher.InvokeAsync(() =>
					{
						if (!token.IsCancellationRequested)
						{
							_purchasedApps = loaded;
							EnrichInstalledFromPurchases();
							AppleAppsStatus.Text = $"Загружено из покупок: {loaded.Count} · страница {page}…";
							if (page == 1 || page % 5 == 0)
							{
								ShowStoreApps(loaded);
							}
						}
					});
				});
				token.ThrowIfCancellationRequested();
				string account = _activeAccount ?? throw new InvalidOperationException("Войдите в Apple ID.");
				IReadOnlyList<StoreApp> library = await Task.Run(() => _purchaseLibrary.Merge(account, apps), token);
				if (_authorizedThisRun && !(_activeAccount != account))
				{
					_purchasedApps = library;
					EnrichInstalledFromPurchases();
					ShowStoreApps(library);
					AppleAppsStatus.Text = ((apps.Count == 0) ? "Вход выполнен. История покупок пуста." : $"Apple ID подключён · В библиотеке: {apps.Count}");
					SetStatus($"Найдено приложений: {apps.Count}");
				}
			}
			catch (OperationCanceledException)
			{
			}
			catch (Exception error)
			{
				if (_purchasedApps.Count == 0)
				{
					AppleAppsStatus.Text = "Не удалось получить покупки. Повторите «Мои приложения».";
					throw;
				}
				ShowStoreApps(_purchasedApps);
				AppleAppsStatus.Text = $"Показано {_purchasedApps.Count} покупок. Загрузка прервалась; «Мои приложения» продолжит с этой страницы.";
				RiftLog.Error("История покупок загружена частично", error);
				SetStatus($"Доступно {_purchasedApps.Count} покупок; остальные можно догрузить повторно.", NoticeKind.Warning);
			}
		});
	}

	private void SearchKeyDown(object sender, KeyEventArgs e)
	{
		if (e.Key == Key.Return)
		{
			SearchApps(sender, new RoutedEventArgs());
		}
	}

	private void SearchApps(object sender, RoutedEventArgs e)
	{
		if (_authorizedThisRun)
		{
			ShowStoreApps(_purchasedApps);
			int count = LibrarySearch.Filter(_purchasedApps, SearchInput.Text).Count;
			AppleAppsStatus.Text = (string.IsNullOrWhiteSpace(SearchInput.Text) ? $"В библиотеке: {_purchasedApps.Count}" : $"Найдено в библиотеке: {count} из {_purchasedApps.Count}");
		}
	}

	private void FilterOwnedApps(object sender, TextChangedEventArgs e)
	{
		if (AppList != null && _authorizedThisRun)
		{
			SearchApps(sender, new RoutedEventArgs());
		}
	}

	private void ShowStoreApps(IReadOnlyList<StoreApp> apps)
	{
		_storeArtworkCancellation?.Cancel();
		_storeArtworkCancellation = new CancellationTokenSource();
		CancellationToken token = _storeArtworkCancellation.Token;
		StoreAppTile[] tiles = (from app in LibrarySearch.Filter(apps, SearchInput.Text)
			select new StoreAppTile(app)
			{
				InstalledText = (_installedApps.Any((InstalledApp installed) => string.Equals(installed.BundleId, app.BundleId, StringComparison.OrdinalIgnoreCase)) ? "Да" : "—")
			}).ToArray();
		Dictionary<string, BitmapSource> deviceIcons = _installedAppTiles.Where((InstalledAppTile installedAppTile) => installedAppTile.Icon != null).GroupBy((InstalledAppTile installedAppTile) => installedAppTile.BundleId, StringComparer.OrdinalIgnoreCase).ToDictionary((IGrouping<string, InstalledAppTile> group) => group.Key, (IGrouping<string, InstalledAppTile> group) => group.First().Icon, StringComparer.OrdinalIgnoreCase);
		StoreAppTile[] array = tiles;
		foreach (StoreAppTile tile in array)
		{
			if (tile.App.BundleId.Length > 0 && deviceIcons.TryGetValue(tile.App.BundleId, out var icon))
			{
				tile.Icon = icon;
			}
		}
		AppList.ItemsSource = tiles;
		StoreAppArtwork.LoadAsync(tiles, (StoreAppTile storeAppTile, BitmapSource val) =>
		{
			Dispatcher.InvokeAsync(() =>
			{
				if (!token.IsCancellationRequested && AppList.ItemsSource == tiles)
				{
					storeAppTile.Icon = val;
					foreach (DownloadJob item in _jobs.Where((DownloadJob job) => job.App.AdamId == storeAppTile.App.AdamId))
					{
						item.Icon = val;
					}
					if (AppList.SelectedItem == storeAppTile)
					{
						InspectorIcon.Source = val;
					}
				}
			});
		}, token);
	}

	private void DownloadInstalledApp(object sender, RoutedEventArgs e)
	{
		QueueInstalledDownload(installAfter: false);
	}

	private void DownloadInstallInstalledApp(object sender, RoutedEventArgs e)
	{
		QueueInstalledDownload(installAfter: true);
	}

	private void DownloadInstalledRow(object sender, RoutedEventArgs e)
	{
		object obj = ((sender is Button) ? sender : null);
		if (((obj != null) ? ((FrameworkElement)obj).Tag : null) is InstalledAppTile tile)
		{
			InstalledAppsList.SelectedItem = tile;
			QueueInstalledDownload(installAfter: false);
		}
	}

	private void DownloadStoreRow(object sender, RoutedEventArgs e)
	{
		object obj = ((sender is Button) ? sender : null);
		if (((obj != null) ? ((FrameworkElement)obj).Tag : null) is StoreAppTile tile)
		{
			AppList.SelectedItem = tile;
			QueueDownload(installAfter: false, acquireFreeLicense: false);
		}
	}

	private void QueueInstalledDownload(bool installAfter)
	{
		SafeAsync(async () =>
		{
			if (!_authorizedThisRun)
			{
				throw new IOException("Войдите в Apple ID, чтобы скачать IPA приложения.");
			}
			RiftDevice device = SelectedDevice;
			if ((object)device == null || !(InstalledAppsList.SelectedItem is InstalledAppTile tile))
			{
				throw new IOException("Выберите приложение на подключённом iPhone.");
			}
			InstalledApp installed = tile.App;
			StoreApp owned = _purchasedApps.FirstOrDefault((StoreApp storeApp) => string.Equals(storeApp.BundleId, installed.BundleId, StringComparison.OrdinalIgnoreCase));
			StoreApp app = owned;
			if ((object)app == null)
			{
				long? adamId = installed.AdamId;
				if (adamId.HasValue && adamId.GetValueOrDefault() > 0)
				{
					app = new StoreApp(installed.AdamId.Value, installed.Name, installed.BundleId, "");
				}
			}
			if ((object)app == null)
			{
				SetStatus("Проверяем данные " + installed.Name + " на iPhone…");
				long? deviceAdamId = await DeviceStoreMetadataService.TryGetAdamIdAsync(device.Udid, installed.BundleId);
				if (deviceAdamId.HasValue && deviceAdamId.GetValueOrDefault() > 0)
				{
					app = new StoreApp(deviceAdamId.Value, installed.Name, installed.BundleId, "");
				}
			}
			if ((object)app == null)
			{
				SetStatus("Ищем " + installed.Name + " в App Store…");
				app = (await _store.SearchAsync(installed.BundleId)).FirstOrDefault((StoreApp result) => string.Equals(result.BundleId, installed.BundleId, StringComparison.OrdinalIgnoreCase));
			}
			if ((object)app == null)
			{
				throw new IOException("Adam ID приложения не найден в данных устройства, покупках или каталоге. Для удалённого из App Store приложения нужен его сохранённый Adam ID.");
			}
			if (SelectedDevice?.Udid != device.Udid)
			{
				throw new IOException("Выбранный iPhone изменился. Повторите действие для текущего устройства.");
			}
			StartDownload(app, installAfter, acquireFreeLicense: false);
		});
	}

	private void LoadInstalledApps(object sender, RoutedEventArgs e)
	{
		SafeAsync(async () =>
		{
			RiftDevice device = SelectedDevice;
			if ((object)device == null)
			{
				throw new IOException("Подключите iPhone.");
			}
			SetStatus("Чтение приложений устройства…");
			InstalledAppsStatus.Text = "Чтение приложений устройства…";
			IReadOnlyList<InstalledApp> apps = await _devices.GetInstalledAppsAsync(device);
			if (!(SelectedDevice?.Udid != device.Udid))
			{
				_installedApps = apps;
				_installedAppTiles = apps.Select((InstalledApp app) => new InstalledAppTile(app)).ToArray();
				OverviewInstalledPreview.ItemsSource = _installedAppTiles.Take(8).ToArray();
				OverviewAppsEmpty.Visibility = ((apps.Count != 0) ? Visibility.Collapsed : Visibility.Visible);
				OverviewAppsEmpty.Text = "Установленные приложения не найдены.";
				EnrichInstalledFromPurchases();
				ApplyInstalledFilter();
				_installedMetadataCancellation?.Cancel();
				_installedMetadataCancellation = new CancellationTokenSource();
				CancellationToken metadataToken = _installedMetadataCancellation.Token;
				IReadOnlyList<InstalledAppTile> currentTiles = _installedAppTiles;
				SafeAsync(async () =>
				{
					IReadOnlyDictionary<string, long> ids = await DeviceStoreMetadataService.GetAdamIdsAsync(device.Udid, metadataToken);
					if (!metadataToken.IsCancellationRequested && !(SelectedDevice?.Udid != device.Udid) && _installedAppTiles == currentTiles)
					{
						foreach (InstalledAppTile tile in currentTiles)
						{
							long? adamId = tile.App.AdamId;
							if ((!adamId.HasValue || adamId.GetValueOrDefault() <= 0) && ids.TryGetValue(tile.BundleId, out var id))
							{
								tile.App = tile.App with
								{
									AdamId = id
								};
							}
						}
						_installedApps = currentTiles.Select((InstalledAppTile installedAppTile) => installedAppTile.App).ToArray();
						UpdateInspector();
					}
				});
				InstalledAppsStatus.Text = ((apps.Count == 0) ? ("На " + device.Name + " установленные приложения не найдены.") : $"{device.Name} · установлено приложений: {apps.Count}");
				_iconCancellation?.Cancel();
				_iconCancellation = new CancellationTokenSource();
				CancellationToken iconToken = _iconCancellation.Token;
				InstalledAppIcons.LoadAsync(device.Udid, _installedAppTiles, (InstalledAppTile tile, BitmapSource icon) =>
				{
					Dispatcher.InvokeAsync(() =>
					{
						if (!iconToken.IsCancellationRequested && !(SelectedDevice?.Udid != device.Udid) && _installedAppTiles.Contains(tile))
						{
							tile.Icon = icon;
							foreach (DownloadJob item in _jobs.Where((DownloadJob job) => string.Equals(job.BundleId, tile.BundleId, StringComparison.OrdinalIgnoreCase)))
							{
								item.Icon = icon;
							}
							if (InstalledAppsList.SelectedItem == tile)
							{
								InspectorIcon.Source = icon;
							}
							if (AppList.ItemsSource is StoreAppTile[] source)
							{
								foreach (StoreAppTile item2 in source.Where((StoreAppTile app) => string.Equals(app.App.BundleId, tile.BundleId, StringComparison.OrdinalIgnoreCase)))
								{
									item2.Icon = icon;
								}
							}
						}
					});
				}, iconToken);
				SetStatus($"На устройстве найдено приложений: {apps.Count}");
			}
		});
	}

	private void EnrichInstalledFromPurchases()
	{
		if (_installedAppTiles.Count == 0 || _purchasedApps.Count == 0)
		{
			return;
		}
		Dictionary<string, long> ids = _purchasedApps.Where((StoreApp app) => app.AdamId > 0 && !string.IsNullOrWhiteSpace(app.BundleId)).GroupBy((StoreApp app) => app.BundleId, StringComparer.OrdinalIgnoreCase).ToDictionary((IGrouping<string, StoreApp> group) => group.Key, (IGrouping<string, StoreApp> group) => group.First().AdamId, StringComparer.OrdinalIgnoreCase);
		foreach (InstalledAppTile tile in _installedAppTiles)
		{
			long? adamId = tile.App.AdamId;
			if ((!adamId.HasValue || adamId.GetValueOrDefault() <= 0) && ids.TryGetValue(tile.BundleId, out var id))
			{
				tile.App = tile.App with
				{
					AdamId = id
				};
			}
		}
		_installedApps = _installedAppTiles.Select((InstalledAppTile installedAppTile) => installedAppTile.App).ToArray();
		UpdateInspector();
	}

	private void FilterInstalledApps(object sender, TextChangedEventArgs e)
	{
		ApplyInstalledFilter();
	}

	private void SortInstalledApps(object sender, SelectionChangedEventArgs e)
	{
		ApplyInstalledFilter();
	}

	private void ApplyInstalledFilter()
	{
		if (InstalledAppsList != null && InstalledAppsSearch != null)
		{
			string query = InstalledAppsSearch.Text.Trim();
			IEnumerable<InstalledAppTile> visible = _installedAppTiles.Where((InstalledAppTile app) => query.Length == 0 || app.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase) || app.BundleId.Contains(query, StringComparison.OrdinalIgnoreCase));
			ComboBox installedSort = InstalledSort;
			visible = ((installedSort != null && installedSort.SelectedIndex == 1) ? visible.OrderBy((InstalledAppTile app) => app.App.Version, StringComparer.CurrentCultureIgnoreCase).ThenBy((InstalledAppTile app) => app.Name) : visible.OrderBy((InstalledAppTile app) => app.Name, StringComparer.CurrentCultureIgnoreCase));
			InstalledAppTile[] rows = visible.ToArray();
			InstalledAppsList.ItemsSource = rows;
			TextBlock installedAppsStatus = InstalledAppsStatus;
			string text;
			if (_installedApps.Count != 0)
			{
				text = ((rows.Length == 0) ? "Ничего не найдено." : $"Приложений: {rows.Length}");
			}
			else
			{
				text = "Установленные приложения не найдены.";
			}
			installedAppsStatus.Text = text;
		}
	}

	private void DownloadSelected(object sender, RoutedEventArgs e)
	{
		QueueDownload(installAfter: false, acquireFreeLicense: false);
	}

	private void AcquireFreeApp(object sender, RoutedEventArgs e)
	{
		QueueDownload(installAfter: false, acquireFreeLicense: true);
	}

	private void DownloadAndInstall(object sender, RoutedEventArgs e)
	{
		QueueDownload(installAfter: true, acquireFreeLicense: false);
	}

	private void QueueDownload(bool installAfter, bool acquireFreeLicense)
	{
		if (!_authorizedThisRun)
		{
			SetStatus("Сначала войдите в Apple ID.", NoticeKind.Warning);
		}
		else if (!(AppList.SelectedItem is StoreAppTile { App: var app }))
		{
			SetStatus("Выберите приложение.", NoticeKind.Warning);
		}
		else if (installAfter && (object)SelectedDevice == null)
		{
			SetStatus("Подключите iPhone для установки.", NoticeKind.Warning);
		}
		else if (acquireFreeLicense && !(app.Price == (decimal?)0m))
		{
			SetStatus("Это действие доступно только для приложения с подтверждённой нулевой ценой.", NoticeKind.Warning);
		}
		else
		{
			StartDownload(app, installAfter, acquireFreeLicense);
		}
	}

	private void StartDownload(StoreApp app, bool installAfter, bool acquireFreeLicense)
	{
		DownloadJob existing = _jobs.FirstOrDefault((DownloadJob item) =>
		{
			bool flag = item.App.AdamId == app.AdamId;
			if (flag)
			{
				bool flag2;
				switch (item.Status)
				{
				case "В очереди":
				case "Подготовка":
				case "Загрузка":
                case "Приостановлено":
				case "Установка":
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
		if (existing != null)
		{
			OperationsPopup.IsOpen = true;
			SetStatus("«" + existing.Name + "» уже находится в загрузках.", NoticeKind.Warning);
			return;
		}
		RiftDevice device = SelectedDevice;
		DownloadJob job = new DownloadJob(app, installAfter, acquireFreeLicense);
		DownloadJob downloadJob = job;
		IEnumerable<StoreAppTile> obj = AppList.ItemsSource as IEnumerable<StoreAppTile>;
		downloadJob.Icon = ((obj == null) ? null : obj.FirstOrDefault((StoreAppTile tile) => tile.App.AdamId == app.AdamId)?.Icon) ?? _installedAppTiles.FirstOrDefault((InstalledAppTile tile) => string.Equals(tile.BundleId, app.BundleId, StringComparison.OrdinalIgnoreCase))?.Icon;
		job.PropertyChanged += (object? _, PropertyChangedEventArgs _) =>
		{
			ScheduleDownloadRefresh();
		};
		_jobs.Add(job);
		RefreshDownloads();
		SetStatus("Загрузка «" + app.Name + "» добавлена.", NoticeKind.Success);
		OperationsPopup.IsOpen = true;
		SafeAsync(async () =>
		{
			job.Status = "В очереди";
			try
			{
				string path = await _store.DownloadAsync(app, _downloadsDirectory, acquireFreeLicense, (long bytes, double speed, long? total) =>
				{
					Dispatcher.Invoke(() =>
					{
						job.TransferredBytes = bytes;
						job.SpeedBytesPerSecond = speed;
						job.TotalBytes = total;
						job.Status = job.Control.IsPaused ? "Приостановлено" : ((bytes > 0) ? "Загрузка" : "Подготовка");
					});
				}, job.Cancellation.Token, job.Control);
				job.SpeedBytesPerSecond = 0.0;
				job.Status = "Загружено";
				job.Path = path;
				if (job.Icon == null)
				{
					LoadDownloadedIconAsync(job, path);
				}
				if (installAfter && (object)device != null)
				{
					if (SelectedDevice?.Udid != device.Udid)
					{
						throw new IOException("Выбранное устройство изменилось во время загрузки. IPA сохранён, установка не начата.");
					}
					job.Status = "Установка";
					await _devices.InstallAsync(device, path, (string line) =>
					{
						RiftLog.Info(line);
					}, job.Cancellation.Token);
					job.Status = "Установлено";
				}
				SetStatus("Готово: " + app.Name, NoticeKind.Success);
			}
			catch (OperationCanceledException)
			{
				job.Status = "Отменено";
			}
			catch (Exception ex2)
			{
				job.Error = ex2.Message;
				job.Status = "Ошибка";
				throw new IOException(app.Name + ": " + ex2.Message, ex2);
			}
		});
	}

	private async Task LoadDownloadedIconAsync(DownloadJob job, string path)
	{
		try
		{
			byte[] bytes = await Task.Run(() => IpaPackageReader.Read(path).Icon);
			if (bytes == null || job.Icon != null)
			{
				return;
			}
			using MemoryStream stream = new MemoryStream(bytes);
			BitmapImage image = new BitmapImage();
			image.BeginInit();
			image.CacheOption = BitmapCacheOption.OnLoad;
			image.StreamSource = stream;
			image.EndInit();
			image.Freeze();
			job.Icon = image;
		}
		catch (Exception ex) when (((ex is IOException || ex is FileFormatException || ex is NotSupportedException) ? 1 : 0) != 0)
		{
			RiftLog.Info("Иконка IPA " + job.Name + ": " + ex.GetType().Name);
		}
	}

	private void RequireLogin()
	{
		if (!_authorizedThisRun)
		{
			throw new IOException("Сначала войдите в Apple ID.");
		}
	}

	private void CancelDownload(object sender, RoutedEventArgs e)
	{
		object obj = ((sender is Button) ? sender : null);
		if (((obj != null) ? ((FrameworkElement)obj).Tag : null) is DownloadJob job)
		{
			job.Cancellation.Cancel();
		}
	}

	private void ToggleOperations(object sender, RoutedEventArgs e)
	{
		OperationsPopup.IsOpen = !OperationsPopup.IsOpen;
	}

	private void ShowAllOperations(object sender, RoutedEventArgs e)
	{
		OperationsPopup.IsOpen = false;
		NavigateTo("Downloads");
	}

	private void NewDownload(object sender, RoutedEventArgs e)
	{
		NavigateTo("Applications");
		SetApplicationMode(appleId: true);
		SearchInput.Focus();
	}

	private void SelectDownloadGroup(object sender, RoutedEventArgs e)
	{
		string next = ((Button)sender).Tag?.ToString() ?? "Active";
		bool flag = _downloadGroup != next;
		_downloadGroup = next;
		RefreshDownloads();
		if (flag)
		{
			RiftVisuals.Reveal(DownloadList);
		}
	}

	private void ToggleDownloadSort(object sender, RoutedEventArgs e)
	{
		_sortDownloadsByName = !_sortDownloadsByName;
		DownloadSortButton.Content = (_sortDownloadsByName ? "По имени" : "По дате");
		RefreshDownloads();
	}

	private void FilterDownloads(object sender, TextChangedEventArgs e)
	{
		RefreshDownloads();
	}

	private void RefreshDownloads()
	{
		if (DownloadList == null || DownloadSearch == null)
		{
			return;
		}
		DownloadJob[] recentOperations = _jobs.Reverse().Take(3).ToArray();
		if (!_operationJobs.SequenceEqual(recentOperations))
		{
			_operationJobs.Clear();
			DownloadJob[] array = recentOperations;
			foreach (DownloadJob job in array)
			{
				_operationJobs.Add(job);
			}
		}
		OperationsEmpty.Visibility = (Visibility)((_operationJobs.Count != 0) ? 2u : 0u);
		int running = Enumerable.Count(_jobs, (DownloadJob downloadJob) =>
		{
			switch (downloadJob.Status)
			{
			case "В очереди":
			case "Подготовка":
			case "Загрузка":
			case "Установка":
				return true;
			default:
				return false;
			}
		});
		OperationsButton.Content = ((running > 0) ? $"•••  Операции ({running})" : "•••  Операции");
		Dictionary<string, string> names = new Dictionary<string, string>
		{
			["Active"] = "Активные загрузки",
			["Queued"] = "В очереди",
			["Finished"] = "Завершённые",
			["Failed"] = "Ошибки"
		};
		string query = DownloadSearch.Text.Trim();
		IEnumerable<DownloadJob> items = _jobs.Where((DownloadJob downloadJob) => Group(downloadJob) == _downloadGroup && (query.Length == 0 || downloadJob.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase) || downloadJob.BundleId.Contains(query, StringComparison.OrdinalIgnoreCase)));
		items = (_sortDownloadsByName ? items.OrderBy((DownloadJob downloadJob) => downloadJob.Name) : items.OrderByDescending((DownloadJob downloadJob) => downloadJob.StartedAt));
        var visible = items.ToArray();
        if (!_visibleJobs.SequenceEqual(visible))
        {
            _visibleJobs.Clear(); foreach (var item in visible) _visibleJobs.Add(item);
        }
		DownloadGroupTitle.Text = names[_downloadGroup];
		TextBlock downloadEmpty = DownloadEmpty;
		downloadEmpty.Text = _downloadGroup switch
		{
			"Queued" => "Операций в очереди нет", 
			"Finished" => "Завершённых загрузок нет", 
			"Failed" => "Ошибок нет", 
			_ => "Активных загрузок нет", 
		};
		DownloadEmpty.Visibility = (Visibility)((_visibleJobs.Count != 0) ? 2u : 0u);
		if (ActiveDownloadsTab == null)
		{
			return;
		}
		(Button, string, string)[] array2 = new (Button, string, string)[4]
		{
			(ActiveDownloadsTab, "Active", "Активные"),
			(QueuedDownloadsTab, "Queued", "В очереди"),
			(FinishedDownloadsTab, "Finished", "Завершённые"),
			(FailedDownloadsTab, "Failed", "Ошибки")
		};
		for (int i2 = 0; i2 < array2.Length; i2++)
		{
			(Button, string, string) tuple = array2[i2];
			Button button = tuple.Item1;
			string group = tuple.Item2;
			string label = tuple.Item3;
			button.Content = $"{label} ({Enumerable.Count(_jobs, (DownloadJob downloadJob) => Group(downloadJob) == group)})";
			button.SetResourceReference(Control.BackgroundProperty, (_downloadGroup == group) ? "RiftSelected" : "RiftSurface");
			if (_downloadGroup == group)
			{
				button.SetResourceReference(Control.ForegroundProperty, "RiftSelectedText");
			}
			else
			{
				button.SetResourceReference(Control.ForegroundProperty, "RiftText");
			}
		}
		DownloadCounts.Text = $"{Enumerable.Count(_jobs, (DownloadJob downloadJob) => Group(downloadJob) == "Active")} активных · {Enumerable.Count(_jobs, (DownloadJob downloadJob) => Group(downloadJob) == "Queued")} в очереди · {Enumerable.Count(_jobs, (DownloadJob downloadJob) => Group(downloadJob) == "Finished")} завершены · {Enumerable.Count(_jobs, (DownloadJob downloadJob) => Group(downloadJob) == "Failed")} ошибок";
		double speed = _jobs.Where((DownloadJob downloadJob) => Group(downloadJob) == "Active").Sum((DownloadJob downloadJob) => downloadJob.SpeedBytesPerSecond);
		long bytes = _jobs.Sum((DownloadJob downloadJob) => downloadJob.TransferredBytes);
		DownloadStats.Text = "Скорость: " + ((speed > 0.0) ? $"{speed / 1048576.0:0.0} МБ/с" : "—") + " · Получено: " + ((bytes > 0) ? $"{(double)bytes / 1048576.0:0.0} МБ" : "—");
		UpdateOverviewActivity();
		static string Group(DownloadJob downloadJob)
		{
			switch (downloadJob.Status)
			{
			case "В очереди":
				return "Queued";
			case "Загружено":
			case "Установлено":
				return "Finished";
			case "Ошибка":
			case "Отменено":
				return "Failed";
			default:
				return "Active";
			}
		}
	}

	private void UpdateOverviewActivity()
	{
		if (OverviewActivity != null && BackupOperationCard != null)
		{
			List<string> recent = (from job in _jobs.Reverse().Take(3)
				select $"{job.Name} · {job.Status} · {job.ProgressText}").ToList();
			if (BackupOperationCard.Visibility == Visibility.Visible)
			{
				recent.Insert(0, (_backupIsRestore ? "Восстановление" : "Резервная копия") + " · " + BackupProgress.Text);
			}
			OverviewActivity.Text = ((recent.Count == 0) ? "Операций пока нет" : string.Join("\n", recent));
		}
	}

	private void ClearCompletedDownloads(object sender, RoutedEventArgs e)
	{
		DownloadJob[] array = _jobs.Where((DownloadJob downloadJob) =>
		{
			string status = downloadJob.Status;
			return (status == "Загружено" || status == "Установлено") ? true : false;
		}).ToArray();
		foreach (DownloadJob job in array)
		{
			_jobs.Remove(job);
		}
		RefreshDownloads();
	}

	private void DownloadDetails(object sender, RoutedEventArgs e)
	{
		object obj = ((sender is Button) ? sender : null);
		if (((obj != null) ? ((FrameworkElement)obj).Tag : null) is DownloadJob job)
		{
			RiftAlertWindow.ShowInfo(this, job.Name, $"{job.Status} · {job.ProgressText} · {job.SpeedText}", $"{job.BundleId}\n{job.Error}\n{job.Path}");
		}
	}

	private void RetryDownload(object sender, RoutedEventArgs e)
	{
		object obj = ((sender is Button) ? sender : null);
		if (((obj != null) ? ((FrameworkElement)obj).Tag : null) is DownloadJob job)
		{
			StartDownload(job.App, job.InstallAfter, job.AcquireFreeLicense);
		}
	}

	private void RevealDownload(object sender, RoutedEventArgs e)
	{
		object obj = ((sender is Button) ? sender : null);
		if (((obj != null) ? ((FrameworkElement)obj).Tag : null) is DownloadJob downloadJob)
		{
			string path = downloadJob.Path;
			if (path != null && File.Exists(path))
			{
				Process.Start(new ProcessStartInfo("explorer.exe")
				{
					UseShellExecute = true,
					ArgumentList = { "/select,", path }
				});
			}
		}
	}

	private void InstallLocal(object sender, RoutedEventArgs e)
	{
		if ((object)SelectedDevice == null)
		{
			RiftAlertWindow.ShowError(this, new IOException("Подключите iPhone для установки."), canRetry: false);
			return;
		}
		OpenFileDialog dialog = new OpenFileDialog
		{
			Filter = "IPA (*.ipa)|*.ipa",
			Multiselect = true,
			Title = "Выберите IPA для установки"
		};
		if (dialog.ShowDialog(this) == true)
		{
			OpenIpaQueue(dialog.FileNames);
		}
	}

	private void OpenIpaQueue(IEnumerable<string> paths)
	{
		if ((object)SelectedDevice == null)
		{
			RiftAlertWindow.ShowError(this, new IOException("Подключите iPhone для установки."), canRetry: false);
			return;
		}
		string[] files = paths.Where((string path) => File.Exists(path) && string.Equals(System.IO.Path.GetExtension(path), ".ipa", StringComparison.OrdinalIgnoreCase)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
		if (files.Length == 0)
		{
			return;
		}
		IpaInstallWindow ipaInstallWindow = _ipaInstallWindow;
		if (ipaInstallWindow != null && ipaInstallWindow.IsVisible)
		{
			_ipaInstallWindow.Activate();
			return;
		}
		Stopwatch opened = Stopwatch.StartNew();
		IpaInstallWindow ipaInstallWindow2 = new IpaInstallWindow(_deviceSelection, _devices, files, _downloadsDirectory);
		ipaInstallWindow2.Owner = this;
		IpaInstallWindow? ipaInstallWindow3 = (_ipaInstallWindow = ipaInstallWindow2);
		ipaInstallWindow3.Closed += (object? _, EventArgs _) =>
		{
			_ipaInstallWindow = null;
		};
		ipaInstallWindow3.ContentRendered += (object? _, EventArgs _) =>
		{
			RiftLog.Info($"UI: очередь IPA показана за {opened.ElapsedMilliseconds} мс");
		};
		ipaInstallWindow3.Show();
	}

	private void IpaDragOver(object sender, DragEventArgs e)
	{
		string[] paths = e.Data.GetData(DataFormats.FileDrop) as string[];
		e.Effects = ((paths != null && paths.Length != 0 && paths.All((string path) => string.Equals(System.IO.Path.GetExtension(path), ".ipa", StringComparison.OrdinalIgnoreCase))) ? DragDropEffects.Copy : DragDropEffects.None);
		e.Handled = true;
	}

	private void IpaDrop(object sender, DragEventArgs e)
	{
		if (e.Data.GetData(DataFormats.FileDrop) is string[] paths)
		{
			OpenIpaQueue(paths);
		}
		e.Handled = true;
	}

	private void OpenRemotePath(object sender, RoutedEventArgs e)
	{
		SafeAsync(() =>
		{
			NavigateRemote(RemotePath.Text);
			return Task.CompletedTask;
		});
	}

	private void ShowFileManager(object sender, RoutedEventArgs e)
	{
		bool flag = (int)FileManagerPanel.Visibility > 0;
		FileManagerPanel.Visibility = Visibility.Visible;
		MediaPanel.Visibility = Visibility.Collapsed;
		SetFileTab(FileManagerTab);
		if (flag)
		{
			RiftVisuals.Reveal(FileManagerPanel);
		}
		if ((object)SelectedDevice != null && FileLocationPicker.ItemsSource == null)
		{
			SafeAsync(UpdateFileLocationsAsync);
		}
	}

	private void ShowPhotos(object sender, RoutedEventArgs e)
	{
		ShowMedia(videos: false);
	}

	private void ShowVideos(object sender, RoutedEventArgs e)
	{
		ShowMedia(videos: true);
	}

	private void ShowMedia(bool videos)
	{
		bool num = MediaPanel.Visibility != Visibility.Visible || _showVideos != videos;
		_showVideos = videos;
		FileManagerPanel.Visibility = Visibility.Collapsed;
		MediaPanel.Visibility = Visibility.Visible;
		MediaHeading.Text = (videos ? "Видео" : "Фото");
		SetFileTab(videos ? VideosTab : PhotosTab);
		if (num)
		{
			RiftVisuals.Reveal(MediaPanel);
		}
		SafeAsync(LoadMediaAsync);
	}

	private void SetFileTab(Button selected)
	{
		Button[] array = new Button[3] { FileManagerTab, PhotosTab, VideosTab };
		foreach (Button button in array)
		{
			button.SetResourceReference(Control.BackgroundProperty, (button == selected) ? "RiftAccentSoft" : "RiftSurface");
			button.SetResourceReference(Control.BorderBrushProperty, (button == selected) ? "RiftBlue" : "RiftBorder");
		}
	}

	private void RefreshMedia(object sender, RoutedEventArgs e)
	{
		SafeAsync(LoadMediaAsync);
	}

	private async Task LoadMediaAsync()
	{
		_mediaScanCancellation?.Cancel();
		_mediaScanCancellation?.Dispose();
		_mediaScanCancellation = new CancellationTokenSource();
		CancellationToken token = _mediaScanCancellation.Token;
		int generation = ++_mediaScanGeneration;
		_thumbnailCancellation?.Cancel();
		_mediaItems = Array.Empty<MediaItem>();
		_filteredMedia = Array.Empty<MediaItem>();
		MediaList.ItemsSource = null;
		RiftDevice device = SelectedDevice;
		if ((object)device == null)
		{
			MediaStatus.Text = "Подключите и разблокируйте iPhone.";
			return;
		}
		bool videos = _showVideos;
		MediaStatus.Text = (videos ? "Чтение видео…" : "Чтение фотографий…");
		IReadOnlyList<MediaItem> media;
		try
		{
			media = await _windowsPhotos.ListAsync(device.Udid, videos, token);
		}
		catch (OperationCanceledException) when (token.IsCancellationRequested)
		{
			return;
		}
		if (!token.IsCancellationRequested && generation == _mediaScanGeneration && videos == _showVideos && !(device.Udid != SelectedDevice?.Udid))
		{
			_mediaItems = media;
			ApplyMediaFilter();
		}
	}

	private void FilterMedia(object sender, TextChangedEventArgs e)
	{
		ApplyMediaFilter();
	}

	private void MediaSelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		UpdateMediaStatus();
	}

	private void ApplyMediaFilter()
	{
		if (MediaList != null && MediaSearch != null)
		{
			string query = MediaSearch.Text.Trim();
			_filteredMedia = _mediaItems.Where((MediaItem item) => query.Length == 0 || item.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase)).ToArray();
			_mediaPage = 0;
			RenderMediaPage();
		}
	}

	private void PreviousMediaPage(object sender, RoutedEventArgs e)
	{
		if (_mediaPage != 0)
		{
			_mediaPage--;
			RenderMediaPage();
		}
	}

	private void NextMediaPage(object sender, RoutedEventArgs e)
	{
		if ((_mediaPage + 1) * 24 < _filteredMedia.Count)
		{
			_mediaPage++;
			RenderMediaPage();
		}
	}

	private void RenderMediaPage()
	{
		_thumbnailCancellation?.Cancel();
		_thumbnailCancellation?.Dispose();
		_thumbnailCancellation = new CancellationTokenSource();
		MediaTile[] tiles = (from item in _filteredMedia.Skip(_mediaPage * 24).Take(24)
			select new MediaTile(item)).ToArray();
		MediaList.ItemsSource = tiles;
		MediaPrevious.IsEnabled = _mediaPage > 0;
		MediaNext.IsEnabled = (_mediaPage + 1) * 24 < _filteredMedia.Count;
		MediaPageText.Text = ((_filteredMedia.Count == 0) ? "Нет файлов" : $"Страница {_mediaPage + 1} из {(_filteredMedia.Count + 24 - 1) / 24}");
		RiftDevice device = SelectedDevice;
		if ((object)device != null)
		{
			LoadThumbnailsAsync(device.Udid, tiles, _thumbnailCancellation.Token);
		}
		UpdateMediaStatus();
	}

	private async Task LoadThumbnailsAsync(string udid, IEnumerable<MediaTile> tiles, CancellationToken ct)
	{
		await Task.WhenAll(from tile in tiles.Where((MediaTile tile) =>
			{
				if (!tile.Item.IsVideo)
				{
					long size = tile.Item.File.Size;
					if (size > 0)
					{
						return size <= 12000000;
					}
					return false;
				}
				return false;
			})
			select LoadThumbnailAsync(udid, tile, ct));
	}

	private async Task LoadThumbnailAsync(string udid, MediaTile tile, CancellationToken ct)
	{
		bool entered = false;
		string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "rift-thumb-" + Guid.NewGuid().ToString("N") + System.IO.Path.GetExtension(tile.Name));
		try
		{
			await _thumbnailSlots.WaitAsync(ct);
			entered = true;
			if (!tile.Item.IsPortablePhoto)
			{
				await _afc.ExportAsync(udid, tile.Item.File, path, null, ct);
			}
			else
			{
				await _windowsPhotos.ExportAsync(udid, tile.Item, path, null, ct);
			}
			BitmapImage bitmap = await Task.Run(() =>
			{
				using FileStream streamSource = File.OpenRead(path);
				BitmapImage bitmapImage = new BitmapImage();
				bitmapImage.BeginInit();
				bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
				bitmapImage.DecodePixelWidth = 280;
				bitmapImage.StreamSource = streamSource;
				bitmapImage.EndInit();
				bitmapImage.Freeze();
				return bitmapImage;
			}, ct);
			if (!ct.IsCancellationRequested)
			{
				await Dispatcher.InvokeAsync(() => tile.Thumbnail = bitmap);
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex2)
		{
			RiftLog.Info("Миниатюра " + tile.Name + ": " + ex2.GetType().Name);
		}
		finally
		{
			try
			{
				if (File.Exists(path))
				{
					File.Delete(path);
				}
			}
			catch (IOException)
			{
			}
			if (entered)
			{
				_thumbnailSlots.Release();
			}
		}
	}

	private void UpdateMediaStatus()
	{
		if (MediaList != null && MediaStatus != null)
		{
			int count = _filteredMedia.Count;
			MediaStatus.Text = ((count == 0) ? "В медиатеке Windows нет доступных файлов этого типа или по этому запросу." : $"iPhone · найдено: {count} · выбрано: {MediaList.SelectedItems.Count}");
		}
	}

	private void ExportMedia(object sender, RoutedEventArgs e)
	{
		SafeAsync(() => ExportMediaAsync(all: false));
	}

	private void ImportMedia(object sender, RoutedEventArgs e)
	{
		SafeAsync(ImportMediaAsync);
	}

	private async Task ImportMediaAsync()
	{
		RiftDevice device = SelectedDevice;
		if ((object)device == null)
		{
			throw new IOException("Подключите iPhone.");
		}
		if (_fileCancellation != null)
		{
			throw new IOException("Дождитесь завершения текущей операции с файлами.");
		}
		OpenFileDialog picker = new OpenFileDialog
		{
			Title = "Добавить фото и видео через Rift Media",
			Filter = "Фото и видео|*.jpg;*.jpeg;*.heic;*.heif;*.png;*.gif;*.tif;*.tiff;*.dng;*.mov;*.mp4;*.m4v;*.3gp",
			Multiselect = true
		};
		if (picker.ShowDialog(this) != true)
		{
			return;
		}
		_fileCancellation = new CancellationTokenSource();
		MediaTransferPanel.Visibility = Visibility.Visible;
		MediaTransferProgress.Value = 0.0;
		try
		{
			Progress<MediaImportProgress> report = new Progress<MediaImportProgress>((MediaImportProgress state) =>
			{
				MediaTransferText.Text = state.Stage;
				ProgressBar mediaTransferProgress = MediaTransferProgress;
				double value = ((state.Total > 0) ? Math.Clamp((double)state.Completed * 100.0 / (double)state.Total, 0.0, 100.0) : ((state.ItemsTotal > 0) ? ((double)state.ItemsCompleted * 100.0 / (double)state.ItemsTotal) : 0.0));
				mediaTransferProgress.Value = value;
			});
			await _mediaBridge.ImportAsync(device.Udid, picker.FileNames, report, _fileCancellation.Token);
			MediaTransferProgress.Value = 100.0;
			MediaTransferText.Text = $"Rift Media добавил файлов: {picker.FileNames.Length}";
			SetStatus(MediaTransferText.Text);
		}
		catch (OperationCanceledException)
		{
			MediaTransferText.Text = "Ожидание отменено. Если передача уже закончилась, Rift Media может продолжить добавление на iPhone.";
			throw;
		}
		finally
		{
			_fileCancellation.Dispose();
			_fileCancellation = null;
		}
	}

	private void ExportAllMedia(object sender, RoutedEventArgs e)
	{
		SafeAsync(() => ExportMediaAsync(all: true));
	}

	private async Task ExportMediaAsync(bool all)
	{
		RiftDevice device = SelectedDevice;
		if ((object)device == null)
		{
			throw new IOException("Подключите iPhone.");
		}
		MediaItem[] selected = (all ? _filteredMedia.ToArray() : (from MediaTile tile in MediaList.SelectedItems
			select tile.Item).ToArray());
		if (selected.Length == 0)
		{
			throw new IOException("Выберите фото или видео для экспорта.");
		}
		OpenFolderDialog folder = new OpenFolderDialog
		{
			Title = "Папка для экспорта"
		};
		if (folder.ShowDialog(this) != true)
		{
			return;
		}
		if (_fileCancellation != null)
		{
			throw new IOException("Дождитесь завершения текущей операции с файлами.");
		}
		_fileCancellation = new CancellationTokenSource();
		MediaTransferPanel.Visibility = Visibility.Visible;
		MediaTransferProgress.Value = 0.0;
		long totalBytes = selected.Sum((MediaItem mediaItem) => Math.Max(0L, mediaItem.File.Size));
		long completedBytes = 0L;
		try
		{
			foreach (var item2 in selected.Select((MediaItem item4, int item5) => (item: item4, index: item5)))
			{
				MediaItem item3 = item2.item;
				int index = item2.index;
				string destination = System.IO.Path.Combine(folder.FolderName, item3.Name);
				if (File.Exists(destination))
				{
					throw new IOException("Файл «" + item3.Name + "» уже существует в папке назначения.");
				}
				MediaTransferText.Text = $"Экспорт {index + 1} из {selected.Length}: {item3.Name}";
				long before = completedBytes;
				Progress<long> progress = new Progress<long>((long count) =>
				{
					if (totalBytes > 0)
					{
						MediaTransferProgress.Value = Math.Clamp((double)(before + count) * 100.0 / (double)totalBytes, 0.0, 100.0);
					}
				});
				if (item3.IsPortablePhoto)
				{
					await _windowsPhotos.ExportAsync(device.Udid, item3, destination, progress, _fileCancellation.Token);
				}
				else
				{
					await _afc.ExportAsync(device.Udid, item3.File, destination, progress, _fileCancellation.Token);
				}
				completedBytes += Math.Max(0L, item3.File.Size);
			}
			MediaTransferProgress.Value = 100.0;
			MediaTransferText.Text = $"Экспортировано файлов: {selected.Length}";
			SetStatus($"Экспортировано файлов: {selected.Length}", NoticeKind.Success);
		}
		catch (OperationCanceledException)
		{
			MediaTransferText.Text = "Экспорт отменён. Уже сохранённые файлы остались в папке.";
			throw;
		}
		catch (Exception)
		{
			MediaTransferText.Text = "Экспорт не завершён. Подробности ошибки доступны в окне сообщения.";
			throw;
		}
		finally
		{
			_fileCancellation.Dispose();
			_fileCancellation = null;
		}
	}

	private void RefreshFileLocations(object sender, RoutedEventArgs e)
	{
		SafeAsync(() => UpdateFileLocationsAsync(force: true));
	}

	private Task UpdateFileLocationsAsync()
	{
		return UpdateFileLocationsAsync(force: false);
	}

	private async Task UpdateFileLocationsAsync(bool force)
	{
		RiftDevice device = SelectedDevice;
		if ((object)device == null)
		{
			FileLocationPicker.ItemsSource = null;
			FileLocationStatus.Text = "Подключите iPhone и подтвердите доверие к компьютеру.";
		}
		else
		{
			if (!force && _fileLocationsDevice == device.Udid && FileLocationPicker.ItemsSource != null)
			{
				return;
			}
			string selectedBundle = SelectedFileLocation?.BundleId;
			FileLocationStatus.Text = "Открываем файлы устройства…";
			if (FileLocationPicker.ItemsSource == null)
			{
				FileLocation[] root = new FileLocation[1]
				{
					new FileLocation("Устройство · AFC", null)
				};
				FileLocationPicker.ItemsSource = root;
				FileLocationPicker.SelectedItem = root[0];
			}
			IReadOnlyList<InstalledApp> apps = _installedApps;
			string appWarning = null;
			if ((apps.Count == 0) | force)
			{
				try
				{
					apps = await _devices.GetInstalledAppsAsync(device);
				}
				catch (Exception ex) when ((ex is IOException || ex is FormatException) ? true : false)
				{
					RiftLog.Error("Список приложений для File Sharing", ex);
					appWarning = "Список приложений пока недоступен. Файлы устройства через AFC можно открыть.";
				}
			}
			if (!(SelectedDevice?.Udid != device.Udid))
			{
				FileLocation[] locations = new FileLocation[1]
				{
					new FileLocation("Устройство · AFC", null)
				}.Concat(apps.Select((InstalledApp app) => new FileLocation(app.Name, app.BundleId))).ToArray();
				FileLocationPicker.ItemsSource = locations;
				_fileLocationsDevice = device.Udid;
				FileLocationPicker.SelectedItem = locations.FirstOrDefault((FileLocation item) => item.BundleId == selectedBundle) ?? locations[0];
				FileLocationStatus.Text = appWarning ?? ((selectedBundle == null) ? "AFC: доступная файловая область устройства. Для записи выберите приложение с File Sharing." : "Documents выбранного приложения. Доступ зависит от File Sharing.");
			}
		}
	}

	private void FileLocationChanged(object sender, SelectionChangedEventArgs e)
	{
		RemotePath.Text = "/";
		_currentRemotePath = "/";
		_fileBack.Clear();
		_fileForward.Clear();
		UpdateFileHistoryButtons();
		FileList.ItemsSource = null;
		bool writable = SelectedFileLocation?.BundleId != null;
		ImportFileButton.IsEnabled = writable;
		ImportFolderButton.IsEnabled = writable;
		CreateRemoteFolderButton.IsEnabled = writable;
		if ((object)SelectedFileLocation != null)
		{
			SafeAsync(LoadRemoteAsync);
		}
	}

	private async Task LoadRemoteAsync()
	{
		RiftDevice device = SelectedDevice;
		if ((object)device == null)
		{
			throw new IOException("Подключите iPhone.");
		}
		SetStatus("Чтение файлов устройства…");
		string path = AfcService.Clean(RemotePath.Text);
		ListView fileList = FileList;
		ItemsControl itemsControl = fileList;
		itemsControl.ItemsSource = await _afc.ListAsync(device.Udid, path, CancellationToken.None, SelectedFileLocation?.BundleId);
		RemotePath.Text = path;
		_currentRemotePath = path;
		SetStatus("Каталог открыт");
	}

	private void OpenFileItem(object sender, MouseButtonEventArgs e)
	{
		if (FileList.SelectedItem is AfcItem { IsDirectory: not false } item)
		{
			NavigateRemote("/" + item.Path.TrimStart('/'));
		}
	}

	private void RemoteUp(object sender, RoutedEventArgs e)
	{
		string path = AfcService.Clean(RemotePath.Text);
		int slash = path.LastIndexOf('/');
		NavigateRemote((slash <= 0) ? "/" : path.Substring(0, slash));
	}

	private void NavigateRemote(string path)
	{
		string next = AfcService.Clean(path);
		if (next != _currentRemotePath)
		{
			_fileBack.Push(_currentRemotePath);
			_fileForward.Clear();
		}
		RemotePath.Text = next;
		UpdateFileHistoryButtons();
		SafeAsync(LoadRemoteAsync);
	}

	private void FileBack(object sender, RoutedEventArgs e)
	{
		if (_fileBack.Count != 0)
		{
			_fileForward.Push(_currentRemotePath);
			RemotePath.Text = _fileBack.Pop();
			UpdateFileHistoryButtons();
			SafeAsync(LoadRemoteAsync);
		}
	}

	private void FileForward(object sender, RoutedEventArgs e)
	{
		if (_fileForward.Count != 0)
		{
			_fileBack.Push(_currentRemotePath);
			RemotePath.Text = _fileForward.Pop();
			UpdateFileHistoryButtons();
			SafeAsync(LoadRemoteAsync);
		}
	}

	private void UpdateFileHistoryButtons()
	{
		FileBackButton.IsEnabled = _fileBack.Count > 0;
		FileForwardButton.IsEnabled = _fileForward.Count > 0;
	}

	private void CreateRemoteFolder(object sender, RoutedEventArgs e)
	{
		SafeAsync(async () =>
		{
			RiftDevice device = SelectedDevice;
			if ((object)device != null)
			{
				string bundle = SelectedFileLocation?.BundleId;
				if (bundle != null)
				{
					Window window = new RiftDialogWindow
					{
						Title = "Новая папка",
						Owner = this,
						Width = 390.0,
						Height = 240.0,
						ResizeMode = ResizeMode.NoResize,
						WindowStartupLocation = WindowStartupLocation.CenterOwner,
						Background = (Brush)FindResource("RiftBackground"),
						Foreground = (Brush)FindResource("RiftText")
					};
					StackPanel content = new StackPanel
					{
						Margin = new Thickness(20.0)
					};
					content.Children.Add(new TextBlock
					{
						Text = "Имя папки",
						Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
					});
					TextBox input = new TextBox
					{
						Margin = new Thickness(0.0, 0.0, 0.0, 16.0)
					};
					content.Children.Add(input);
					Button create = new Button
					{
						Content = "Создать",
						HorizontalAlignment = HorizontalAlignment.Right
					};
					create.Click += (object _, RoutedEventArgs _) =>
					{
						if (!string.IsNullOrWhiteSpace(input.Text))
						{
							window.DialogResult = true;
						}
					};
					content.Children.Add(create);
					window.Content = content;
					if (window.ShowDialog() == true)
					{
						await _afc.CreateDirectoryAsync(device.Udid, RemotePath.Text, input.Text.Trim(), bundle, CancellationToken.None);
						await LoadRemoteAsync();
					}
					return;
				}
			}
			throw new IOException("Выберите приложение с File Sharing.");
		});
	}

	private void ImportFile(object sender, RoutedEventArgs e)
	{
		SafeAsync(async () =>
		{
			RiftDevice device = SelectedDevice;
			if ((object)device == null)
			{
				throw new IOException("Подключите iPhone.");
			}
			OpenFileDialog dialog = new OpenFileDialog
			{
				Multiselect = true,
				Title = "Выберите файлы для импорта"
			};
			if (dialog.ShowDialog(this) == true)
			{
				string[] files = dialog.FileNames;
				await WithFileCancellationAsync(async (CancellationToken token) =>
				{
					long total = files.Sum((string path) => new FileInfo(path).Length);
					long completed = 0L;
					FileOperationProgress.IsIndeterminate = total <= 0;
					foreach (var item in files.Select((string path, int item2) => (path: path, index: item2)))
					{
						var (file, index) = item;
						FileOperationText.Text = $"Импорт {index + 1} из {files.Length}: {System.IO.Path.GetFileName(file)}";
						long before = completed;
						await _afc.ImportAsync(device.Udid, file, RemotePath.Text, new Progress<long>((long count) =>
						{
							if (total > 0)
							{
								FileOperationProgress.Value = Math.Clamp((double)(before + count) * 100.0 / (double)total, 0.0, 100.0);
							}
						}), token, SelectedFileLocation?.BundleId);
						completed += new FileInfo(file).Length;
					}
					await LoadRemoteAsync();
					SetStatus($"Импортировано файлов: {files.Length}", NoticeKind.Success);
				});
			}
		});
	}

	private void ImportFolder(object sender, RoutedEventArgs e)
	{
		SafeAsync(async () =>
		{
			RiftDevice device = SelectedDevice;
			if ((object)device == null)
			{
				throw new IOException("Подключите iPhone.");
			}
			OpenFolderDialog dialog = new OpenFolderDialog
			{
				Title = "Выберите папку для импорта"
			};
			if (dialog.ShowDialog(this) == true)
			{
				await WithFileCancellationAsync(async (CancellationToken token) =>
				{
					SetStatus("Импорт папки…");
					FileOperationText.Text = "Импорт папки " + System.IO.Path.GetFileName(dialog.FolderName) + "…";
					await _afc.ImportAsync(device.Udid, dialog.FolderName, RemotePath.Text, new Progress<long>((long count) =>
					{
						FileOperationText.Text = $"Импортировано {count:N0} байт";
					}), token, SelectedFileLocation?.BundleId);
					await LoadRemoteAsync();
					SetStatus("Импорт папки завершён", NoticeKind.Success);
				});
			}
		});
	}

	private void ExportFile(object sender, RoutedEventArgs e)
	{
		SafeAsync(async () =>
		{
			RiftDevice device = SelectedDevice;
			if ((object)device == null)
			{
				throw new IOException("Подключите iPhone.");
			}
			AfcItem[] selected = FileList.SelectedItems.Cast<AfcItem>().ToArray();
			if (selected.Length == 0)
			{
				throw new IOException("Выберите файлы или папки.");
			}
			string root;
			if (selected.Length > 1 || selected[0].IsDirectory)
			{
				OpenFolderDialog folder = new OpenFolderDialog
				{
					Title = "Выберите папку назначения"
				};
				if (folder.ShowDialog(this) != true)
				{
					return;
				}
				root = folder.FolderName;
			}
			else
			{
				SaveFileDialog file = new SaveFileDialog
				{
					FileName = selected[0].Name
				};
				if (file.ShowDialog(this) != true)
				{
					return;
				}
				root = file.FileName;
			}
			await WithFileCancellationAsync(async (CancellationToken token) =>
			{
				long total = selected.Sum((AfcItem afcItem) => Math.Max(0L, afcItem.Size));
				long completed = 0L;
				FileOperationProgress.IsIndeterminate = total <= 0;
				foreach (var item2 in selected.Select((AfcItem value, int item4) => (value: value, index: item4)))
				{
					AfcItem item3 = item2.value;
					int index = item2.index;
					string destination = ((selected.Length == 1 && !item3.IsDirectory) ? root : System.IO.Path.Combine(root, item3.Name));
					if (File.Exists(destination) || Directory.Exists(destination))
					{
						throw new IOException("«" + item3.Name + "» уже есть в папке назначения.");
					}
					FileOperationText.Text = $"Экспорт {index + 1} из {selected.Length}: {item3.Name}";
					long before = completed;
					await _afc.ExportAsync(device.Udid, item3, destination, new Progress<long>((long count) =>
					{
						if (total > 0)
						{
							FileOperationProgress.Value = Math.Clamp((double)(before + count) * 100.0 / (double)total, 0.0, 100.0);
						}
					}), token, SelectedFileLocation?.BundleId);
					completed += Math.Max(0L, item3.Size);
				}
				SetStatus($"Экспортировано: {selected.Length}", NoticeKind.Success);
			});
		});
	}

	private async Task WithFileCancellationAsync(Func<CancellationToken, Task> operation)
	{
		if (_fileCancellation != null)
		{
			throw new IOException("Дождитесь завершения текущей операции с файлами.");
		}
		using CancellationTokenSource cancellation = new CancellationTokenSource();
		_fileCancellation = cancellation;
		FileOperationPanel.Visibility = Visibility.Visible;
		FileOperationProgress.Value = 0.0;
		FileOperationProgress.IsIndeterminate = true;
		try
		{
			await operation(cancellation.Token);
		}
		finally
		{
			_fileCancellation = null;
			FileOperationPanel.Visibility = Visibility.Collapsed;
		}
	}

	private void CancelFileOperation(object sender, RoutedEventArgs e)
	{
		_fileCancellation?.Cancel();
	}

	private void StartBackup(object sender, RoutedEventArgs e)
	{
		SafeAsync(async () =>
		{
			RiftDevice device = SelectedDevice;
			if ((object)device == null)
			{
				throw new IOException("Подключите iPhone.");
			}
			if (_backupCancellation != null)
			{
				throw new IOException("Копирование уже выполняется.");
			}
			(string, string)? creation = AskBackupDetails(device);
			if (!creation.HasValue)
			{
				return;
			}
			BackupRoot.Text = creation.Value.Item2;
			SavePaths();
			_backupCancellation = new CancellationTokenSource();
			_backupIsRestore = false;
			CreateBackupButton.IsEnabled = false;
			BackupOperationCard.Visibility = Visibility.Visible;
			BackupCancelButton.IsEnabled = true;
			BackupProgressBar.IsIndeterminate = true;
			BackupProgressBar.Value = 0.0;
			BackupProgress.Text = "Запуск резервного копирования…";
			UpdateOverviewActivity();
			try
			{
				string directory = await _backups.CreateAsync(device, BackupRoot.Text, creation.Value.Item1, (string _, double? percent) =>
				{
					Dispatcher.Invoke(() =>
					{
						if (percent.HasValue)
						{
							double valueOrDefault = percent.GetValueOrDefault();
							BackupProgress.Text = ((valueOrDefault >= 100.0) ? "Копирование завершено, проверяем резервную копию…" : $"Выполнено {valueOrDefault:0}% резервной копии");
							BackupProgressBar.IsIndeterminate = false;
							BackupProgressBar.Value = valueOrDefault;
							UpdateOverviewActivity();
						}
					});
				}, _backupCancellation.Token);
				BackupProgressBar.Value = 100.0;
				BackupProgress.Text = "Готово: " + directory;
				SetStatus("Резервная копия создана", NoticeKind.Success);
				UpdateOverviewActivity();
				RefreshBackups(null, null);
			}
			catch (OperationCanceledException)
			{
				BackupProgress.Text = "Копирование отменено. Неполная папка сохранена.";
				UpdateOverviewActivity();
			}
			catch (Exception)
			{
				BackupProgress.Text = "Копирование не удалось. Откройте подробности ошибки.";
				UpdateOverviewActivity();
				throw;
			}
			finally
			{
				_backupCancellation.Dispose();
				_backupCancellation = null;
				BackupProgressBar.IsIndeterminate = false;
				BackupCancelButton.IsEnabled = false;
				CreateBackupButton.IsEnabled = (object)SelectedDevice != null;
			}
		});
	}

	private void CancelBackup(object sender, RoutedEventArgs e)
	{
		_backupCancellation?.Cancel();
	}

	private void RestoreSelectedBackup(object sender, RoutedEventArgs e)
	{
		SafeAsync(async () =>
		{
			object obj = sender;
			object obj2 = ((obj is Button) ? obj : null);
			if (((obj2 != null) ? ((FrameworkElement)obj2).Tag : null) is BackupEntry backup)
			{
				RiftDevice device = SelectedDevice;
				if ((object)device == null)
				{
					throw new IOException("Подключите и разблокируйте iPhone для восстановления.");
				}
				if (_backupCancellation != null)
				{
					throw new IOException("Дождитесь завершения текущей операции.");
				}
				string source = BackupService.ValidateRestoreSource(backup);
				string password = AskRestorePassword(backup, device, source);
				if (password != null)
				{
					_backupCancellation = new CancellationTokenSource();
					_backupIsRestore = true;
					CreateBackupButton.IsEnabled = false;
					BackupOperationCard.Visibility = Visibility.Visible;
					BackupCancelButton.IsEnabled = true;
					BackupProgressBar.IsIndeterminate = true;
					BackupProgressBar.Value = 0.0;
					BackupProgress.Text = "Подготовка к восстановлению… Не отключайте iPhone.";
					UpdateOverviewActivity();
					try
					{
						await _backups.RestoreAsync(device, backup, password, (string _, double? percent) =>
						{
							Dispatcher.Invoke(() =>
							{
								if (percent.HasValue)
								{
									double valueOrDefault = percent.GetValueOrDefault();
									BackupProgressBar.IsIndeterminate = false;
									BackupProgressBar.Value = valueOrDefault;
									BackupProgress.Text = ((valueOrDefault >= 100.0) ? "Восстановление данных завершено, ожидаем подтверждения устройства…" : $"Восстановлено {valueOrDefault:0}%");
									UpdateOverviewActivity();
								}
							});
						}, _backupCancellation.Token);
						BackupProgressBar.IsIndeterminate = false;
						BackupProgressBar.Value = 100.0;
						BackupProgress.Text = "Восстановление завершено. iPhone может перезагрузиться.";
						SetStatus("Восстановление завершено", NoticeKind.Success);
						UpdateOverviewActivity();
					}
					catch (OperationCanceledException)
					{
						BackupProgress.Text = "Восстановление отменено. Проверьте состояние iPhone.";
						UpdateOverviewActivity();
					}
					catch
					{
						BackupProgress.Text = "Восстановление не удалось. Откройте подробности ошибки.";
						UpdateOverviewActivity();
						throw;
					}
					finally
					{
						_backupCancellation.Dispose();
						_backupCancellation = null;
						BackupProgressBar.IsIndeterminate = false;
						BackupCancelButton.IsEnabled = false;
						CreateBackupButton.IsEnabled = (object)SelectedDevice != null;
					}
				}
			}
		});
	}

	private string? AskRestorePassword(BackupEntry backup, RiftDevice device, string source)
	{
		Window window = new RiftDialogWindow
		{
			Title = "Восстановление iPhone",
			Owner = this,
			Width = 610.0,
			Height = 380.0,
			ResizeMode = ResizeMode.NoResize,
			WindowStartupLocation = WindowStartupLocation.CenterOwner,
			Background = (Brush)FindResource("RiftBackground"),
			Foreground = (Brush)FindResource("RiftText")
		};
		StackPanel content = new StackPanel
		{
			Margin = new Thickness(26.0)
		};
		content.Children.Add(new TextBlock
		{
			Text = "Восстановить из резервной копии",
			FontSize = 21.0,
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(0.0, 0.0, 0.0, 13.0)
		});
		content.Children.Add(new TextBlock
		{
			Text = $"{backup.Name}\n{backup.DeviceName} · iOS {backup.IosVersion} · {backup.DateText} · {backup.SizeText}",
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(0.0, 0.0, 0.0, 15.0)
		});
		content.Children.Add(new TextBlock
		{
			Text = ((source == device.Udid) ? "Текущие данные подключённого iPhone будут заменены данными копии. Действие нельзя отменить." : "Копия создана с другого устройства. Текущие данные подключённого iPhone будут заменены. Проверьте, что выбран правильный iPhone."),
			TextWrapping = TextWrapping.Wrap,
			Foreground = (Brush)FindResource("RiftError"),
			Margin = new Thickness(0.0, 0.0, 0.0, 16.0)
		});
		content.Children.Add(new TextBlock
		{
			Text = "Пароль копии, если она зашифрована",
			Margin = new Thickness(0.0, 0.0, 0.0, 5.0)
		});
		PasswordBox password = new PasswordBox
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 20.0)
		};
		content.Children.Add(password);
		StackPanel actions = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right
		};
		Button cancel = new Button
		{
			Content = "Отменить"
		};
		Button restore = new Button
		{
			Content = "Восстановить",
			Style = (Style)FindResource("PrimaryButton")
		};
		cancel.Click += (object _, RoutedEventArgs _) =>
		{
			window.DialogResult = false;
		};
		restore.Click += (object _, RoutedEventArgs _) =>
		{
			window.DialogResult = true;
		};
		actions.Children.Add(cancel);
		actions.Children.Add(restore);
		content.Children.Add(actions);
		window.Content = content;
		if (window.ShowDialog() != true)
		{
			return null;
		}
		return password.Password;
	}

	private (string Name, string Directory)? AskBackupDetails(RiftDevice device)
	{
		Window window = new RiftDialogWindow
		{
			Title = "Создание резервной копии",
			Owner = this,
			Width = 575.0,
			Height = 370.0,
			ResizeMode = ResizeMode.NoResize,
			WindowStartupLocation = WindowStartupLocation.CenterOwner,
			Background = (Brush)FindResource("RiftBackground"),
			Foreground = (Brush)FindResource("RiftText")
		};
		StackPanel content = new StackPanel
		{
			Margin = new Thickness(24.0)
		};
		content.Children.Add(new TextBlock
		{
			Text = "Создание резервной копии",
			FontSize = 21.0,
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
		});
		content.Children.Add(new TextBlock
		{
			Text = "Полная локальная копия данных и настроек iPhone.",
			Margin = new Thickness(0.0, 0.0, 0.0, 16.0)
		});
		content.Children.Add(new TextBlock
		{
			Text = "Имя копии",
			Margin = new Thickness(0.0, 0.0, 0.0, 5.0)
		});
		TextBox name = new TextBox
		{
			Text = $"{device.Name} — {DateTime.Now:dd.MM.yyyy}",
			Margin = new Thickness(0.0, 0.0, 0.0, 13.0)
		};
		content.Children.Add(name);
		content.Children.Add(new TextBlock
		{
			Text = "Сохранить в",
			Margin = new Thickness(0.0, 0.0, 0.0, 5.0)
		});
		DockPanel pathRow = new DockPanel
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 16.0)
		};
		Button choose = new Button
		{
			Content = "Изменить…"
		};
		TextBox path = new TextBox
		{
			Text = BackupRoot.Text,
			IsReadOnly = true
		};
		DockPanel.SetDock(choose, Dock.Right);
		pathRow.Children.Add(choose);
		pathRow.Children.Add(path);
		choose.Click += (object _, RoutedEventArgs _) =>
		{
			OpenFolderDialog openFolderDialog = new OpenFolderDialog
			{
				Title = "Папка резервных копий"
			};
			if (openFolderDialog.ShowDialog(window) == true)
			{
				path.Text = openFolderDialog.FolderName;
			}
		};
		content.Children.Add(pathRow);
		StackPanel buttons = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right
		};
		Button cancel = new Button
		{
			Content = "Отменить"
		};
		Button create = new Button
		{
			Content = "Создать копию"
		};
		cancel.Click += (object _, RoutedEventArgs _) =>
		{
			window.DialogResult = false;
		};
		create.Click += (object _, RoutedEventArgs _) =>
		{
			if (!string.IsNullOrWhiteSpace(name.Text) && System.IO.Path.IsPathFullyQualified(path.Text))
			{
				window.DialogResult = true;
			}
		};
		buttons.Children.Add(cancel);
		buttons.Children.Add(create);
		content.Children.Add(buttons);
		window.Content = content;
		if (window.ShowDialog() != true)
		{
			return null;
		}
		return (name.Text.Trim(), path.Text);
	}

	private void RefreshBackups(object sender, RoutedEventArgs e)
	{
		SafeAsync(async () =>
		{
			string root = BackupRoot.Text;
			IReadOnlyList<BackupEntry> entries = await BackupService.ListAsync(root);
			int incomplete = await BackupService.CountIncompleteAsync(root);
			if (!(root != BackupRoot.Text))
			{
				_backupEntries = entries;
				IncompleteBackupNotice.Visibility = (Visibility)((incomplete <= 0) ? 2u : 0u);
				IncompleteBackupText.Text = ((incomplete == 1) ? "Найдена 1 незавершённая папка. Она сохранена для диагностики и не считается резервной копией." : $"Найдено незавершённых папок: {incomplete}. Они сохранены для диагностики и не считаются резервными копиями.");
				ApplyBackupFilter();
			}
		});
	}

	private void FilterBackups(object sender, TextChangedEventArgs e)
	{
		ApplyBackupFilter();
	}

	private void ApplyBackupFilter()
	{
		if (BackupList != null && BackupSearch != null)
		{
			string query = BackupSearch.Text.Trim();
			BackupEntry[] visible = _backupEntries.Where((BackupEntry entry) => query.Length == 0 || entry.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase) || entry.DeviceName.Contains(query, StringComparison.CurrentCultureIgnoreCase) || entry.IosVersion.Contains(query, StringComparison.CurrentCultureIgnoreCase)).ToArray();
			BackupList.ItemsSource = visible;
			BackupEmpty.Visibility = (Visibility)((visible.Length != 0) ? 2u : 0u);
			BackupTableHeader.Visibility = (Visibility)((visible.Length == 0) ? 2u : 0u);
			BackupList.Visibility = (Visibility)((visible.Length == 0) ? 2u : 0u);
		}
	}

	private void RevealSelectedBackup(object sender, RoutedEventArgs e)
	{
		object obj = ((sender is Button) ? sender : null);
		if (((obj != null) ? ((FrameworkElement)obj).Tag : null) is BackupEntry item)
		{
			RevealDirectory(item.Path);
		}
	}

	private void DeleteSelectedBackup(object sender, RoutedEventArgs e)
	{
		object obj = ((sender is Button) ? sender : null);
		if (((obj != null) ? ((FrameworkElement)obj).Tag : null) is BackupEntry item && System.IO.Path.GetFullPath(item.Path).StartsWith(System.IO.Path.GetFullPath(BackupRoot.Text) + System.IO.Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && RiftAlertWindow.Confirm(this, "Удалить резервную копию?", "Копия «" + item.Name + "» будет удалена без возможности восстановления.", "Удалить"))
		{
			Directory.Delete(item.Path, recursive: true);
			RefreshBackups(sender, e);
		}
	}

	private void RefreshRuntime(object sender, RoutedEventArgs e)
	{
		RuntimeState state = RuntimeCheck.Inspect();
		RuntimeStatus.Text = $"Apple ID / загрузки: {(state.StoreAvailable ? "ядро NetDeck найдено" : "ядро NetDeck отсутствует")}\nИнструменты устройства: {(state.DeviceToolsAvailable ? "найдены" : ("отсутствуют: " + string.Join(", ", state.MissingTools)))}\nApple Mobile Device Service: {(state.AppleDriverDetected ? "обнаружена" : "не обнаружена; установите Apple Devices или Apple Mobile Device Support")}\nПапка инструментов: {ToolPaths.DirectoryPath}";
	}

	private void OpenDocumentation(object sender, RoutedEventArgs e)
	{
		RiftDialogWindow riftDialogWindow = new RiftDialogWindow();
		riftDialogWindow.Title = "Документация NetDeck";
		riftDialogWindow.Owner = this;
		riftDialogWindow.Width = 660.0;
		riftDialogWindow.Height = 590.0;
		riftDialogWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
		riftDialogWindow.Background = (Brush)FindResource("RiftBackground");
		riftDialogWindow.Foreground = (Brush)FindResource("RiftText");
		riftDialogWindow.Content = new ScrollViewer
		{
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			Content = new TextBlock
			{
				Text = "NetDeck — краткое руководство\n\nОбзор\nПодключите и разблокируйте iPhone. Здесь отображаются сведения об устройстве и быстрые действия.\n\nПриложения\nРежим «На устройстве» показывает установленные приложения. Выберите приложение и нажмите «Скачать IPA» в панели сведений. Для поиска и загрузок из App Store войдите в Apple ID в окне Rift; код 2FA вводится там же.\n\nЗагрузки\nЗдесь видны операции текущего запуска, переданный объём, скорость, известный общий размер и отмена. Не отключайте устройство во время установки.\n\nФайлы\nФайловый менеджер открывает доступную область устройства и Documents приложений с File Sharing. Фото и видео из DCIM можно экспортировать.\n\nРезервные копии\nСоздайте локальную копию подключённого устройства. Не отключайте iPhone во время операции.\n\nЕсли что-то пошло не так\nПереподключите iPhone, разблокируйте его и подтвердите доверие. Проверьте компоненты и логи в Настройках; для помощи откройте Поддержку.",
				FontSize = 14.0,
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(28.0),
				LineHeight = 23.0
			}
		};
		riftDialogWindow.ShowDialog();
	}

	private void OpenSupport(object sender, RoutedEventArgs e)
	{
		RiftDialogWindow riftDialogWindow = new RiftDialogWindow
		{
			Title = "Поддержка NetDeck",
			Owner = this,
			Width = 470.0,
			Height = 240.0,
			ResizeMode = ResizeMode.NoResize,
			WindowStartupLocation = WindowStartupLocation.CenterOwner,
			Background = (Brush)FindResource("RiftBackground"),
			Foreground = (Brush)FindResource("RiftText")
		};
		StackPanel content = new StackPanel
		{
			Margin = new Thickness(26.0)
		};
		content.Children.Add(new TextBlock
		{
			Text = "Связаться с поддержкой",
			FontSize = 21.0,
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
		});
		content.Children.Add(new TextBlock
		{
			Text = "Опишите проблему и при необходимости приложите сохранённый лог.",
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(0.0, 0.0, 0.0, 18.0)
		});
		WrapPanel actions = new WrapPanel();
		Button email = new Button
		{
			Content = "Написать по почте"
		};
		RoutedEventHandler val2 = (object _, RoutedEventArgs _) =>
		{
			Process.Start(new ProcessStartInfo("mailto:f4st3d@icloud.com?subject=Rift%20Manager%20Support")
			{
				UseShellExecute = true
			});
		};
		email.Click += val2;
		Button telegram = new Button
		{
			Content = "Telegram"
		};
		RoutedEventHandler val4 = (object _, RoutedEventArgs _) =>
		{
			Process.Start(new ProcessStartInfo("https://t.me/rift_dev")
			{
				UseShellExecute = true
			});
		};
		telegram.Click += val4;
		actions.Children.Add(email);
		actions.Children.Add(telegram);
		content.Children.Add(actions);
		riftDialogWindow.Content = content;
		riftDialogWindow.ShowDialog();
	}

	private static bool WindowsUsesDarkTheme()
	{
		try
		{
			return Registry.GetValue("HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", "AppsUseLightTheme", 1) is int value && value == 0;
		}
		catch
		{
			return false;
		}
	}

	private void ApplyTheme()
	{
		bool dark = _themeMode == "Dark" || (_themeMode == "System" && WindowsUsesDarkTheme());
		if (_appliedDarkTheme != dark)
		{
			RiftVisuals.ApplyTheme(dark);
			_appliedDarkTheme = dark;
		}
		Button[] array = new Button[3] { SystemThemeButton, LightThemeButton, DarkThemeButton };
		foreach (Button button in array)
		{
			bool selected = string.Equals(button.Tag?.ToString(), _themeMode, StringComparison.Ordinal);
			button.SetResourceReference(Control.BackgroundProperty, selected ? "RiftSelected" : "RiftSurface");
			if (selected)
			{
				button.SetResourceReference(Control.ForegroundProperty, "RiftSelectedText");
			}
			else
			{
				button.SetResourceReference(Control.ForegroundProperty, "RiftText");
			}
		}
	}

	private void ChooseTheme(object sender, RoutedEventArgs e)
	{
		object obj = ((sender is Button) ? sender : null);
		string mode = ((obj == null) ? null : ((FrameworkElement)obj).Tag?.ToString());
		bool flag;
		switch (mode)
		{
		case "System":
		case "Light":
		case "Dark":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			_themeMode = mode;
			ApplyTheme();
			SavePaths();
		}
	}

	private void LoadPaths()
	{
		try
		{
			if (!File.Exists(PathsFile))
			{
				return;
			}
			SavedPaths paths = JsonSerializer.Deserialize<SavedPaths>(File.ReadAllText(PathsFile));
			if ((object)paths != null)
			{
				if (System.IO.Path.IsPathFullyQualified(paths.Downloads))
				{
					_downloadsDirectory = paths.Downloads;
				}
				if (System.IO.Path.IsPathFullyQualified(paths.Backups))
				{
					BackupRoot.Text = paths.Backups;
				}
				bool flag;
				switch (paths.Theme)
				{
				case "System":
				case "Light":
				case "Dark":
					flag = true;
					break;
				default:
					flag = false;
					break;
				}
				if (flag)
				{
					_themeMode = paths.Theme;
				}
			}
		}
		catch (Exception error)
		{
			RiftLog.Error("Чтение путей", error);
		}
	}

	private void SavePaths()
	{
		Directory.CreateDirectory(System.IO.Path.GetDirectoryName(PathsFile));
		File.WriteAllText(PathsFile, JsonSerializer.Serialize(new SavedPaths(_downloadsDirectory, BackupRoot.Text, _themeMode)));
		SettingsIpaPath.Text = _downloadsDirectory;
		SettingsBackupPath.Text = BackupRoot.Text;
	}

	private void ChooseIpaDirectory(object sender, RoutedEventArgs e)
	{
		OpenFolderDialog dialog = new OpenFolderDialog
		{
			Title = "Библиотека IPA"
		};
		if (dialog.ShowDialog(this) == true)
		{
			_downloadsDirectory = dialog.FolderName;
			SavePaths();
		}
	}

	private void ChooseBackupDirectory(object sender, RoutedEventArgs e)
	{
		OpenFolderDialog dialog = new OpenFolderDialog
		{
			Title = "Папка резервных копий"
		};
		if (dialog.ShowDialog(this) == true)
		{
			BackupRoot.Text = dialog.FolderName;
			SavePaths();
			RefreshBackups(sender, e);
		}
	}

	private void RevealIpaDirectory(object sender, RoutedEventArgs e)
	{
		RevealDirectory(_downloadsDirectory);
	}

	private void RevealBackupDirectory(object sender, RoutedEventArgs e)
	{
		RevealDirectory(BackupRoot.Text);
	}

	private static void RevealDirectory(string path)
	{
		Directory.CreateDirectory(path);
		Process.Start(new ProcessStartInfo(path)
		{
			UseShellExecute = true
		});
	}

	private void SaveLog(object sender, RoutedEventArgs e)
	{
		if (!File.Exists(RiftLog.FilePath))
		{
			SetStatus("Журнал пока пуст.");
			return;
		}
		SaveFileDialog dialog = new SaveFileDialog
		{
			Filter = "Текстовый журнал (*.log)|*.log",
			FileName = "RiftManager.log"
		};
		if (dialog.ShowDialog(this) == true)
		{
			File.Copy(RiftLog.FilePath, dialog.FileName, overwrite: true);
			SetStatus("Журнал сохранён.", NoticeKind.Success);
		}
	}

	private void SendLog(object sender, RoutedEventArgs e)
	{
		SaveLog(sender, e);
		Process.Start(new ProcessStartInfo("mailto:f4st3d@icloud.com?subject=Rift%20Manager%20Log")
		{
			UseShellExecute = true
		});
		SetStatus("Письмо открыто. Приложите сохранённый файл журнала вручную.");
	}

	private void ClearLog(object sender, RoutedEventArgs e)
	{
		if (File.Exists(RiftLog.FilePath) && RiftAlertWindow.Confirm(this, "Очистить журнал?", "Записи диагностики будут удалены.", "Очистить"))
		{
			File.WriteAllText(RiftLog.FilePath, "");
			SetStatus("Журнал очищен.", NoticeKind.Success);
		}
	}

	private void OpenLogFolder(object sender, RoutedEventArgs e)
	{
		Directory.CreateDirectory(RiftLog.DirectoryPath);
		Process.Start(new ProcessStartInfo(RiftLog.DirectoryPath)
		{
			UseShellExecute = true
		});
	}

	[CompilerGenerated]
	internal static string _003CRefreshDownloads_003Eg__Group_007C124_1(DownloadJob job)
	{
		switch (job.Status)
		{
		case "В очереди":
			return "Queued";
		case "Загружено":
		case "Установлено":
			return "Finished";
		case "Ошибка":
		case "Отменено":
			return "Failed";
		default:
			return "Active";
		}
	}
}
