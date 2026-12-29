using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using RiftManager.Core;

namespace RiftManager.App;

public partial class MainWindow
{
#if NETDECK_PUBLIC
    private static bool StoreIntegrationIncluded => false;
#else
    private static bool StoreIntegrationIncluded => true;
#endif

    private void ConfigurePublicEdition()
    {
        HeaderAccountButton.Visibility = Visibility.Collapsed;
        SettingsLoginButton.Visibility = Visibility.Collapsed;
        OverviewStoreButton.Visibility = Visibility.Collapsed;
        AppleIdModeButton.Visibility = Visibility.Collapsed;
        NewStoreDownloadButton.Visibility = Visibility.Collapsed;
        SettingsAccount.Text = "Вход и загрузки из App Store не входят в эту сборку.";
        DownloadsPageIntro.Text = "Загрузки из App Store не входят в эту сборку. Локальные IPA доступны в разделе «Приложения → Архив IPA».";
        OverviewShortcuts.Columns = 2;
    }

    private bool _archiveMode;
    private bool _downloadRefreshPending;
    private CancellationTokenSource? _archiveScan;
    private IReadOnlyList<IpaArchiveRow> _ipaArchive = Array.Empty<IpaArchiveRow>();
    private readonly Dictionary<string, IpaArchiveRow> _archiveCache = new(StringComparer.OrdinalIgnoreCase);

    private void QuickAppleLibrary(object sender, RoutedEventArgs e) { NavigateTo("Applications"); SetApplicationMode(true); }
    private void QuickIpaLibrary(object sender, RoutedEventArgs e) { NavigateTo("Applications"); ShowArchiveMode(sender, e); }
    private void ShowArchiveMode(object sender, RoutedEventArgs e)
    {
        _archiveMode = true;
        InstalledAppsPanel.Visibility = AppleIdAppsPanel.Visibility = Visibility.Collapsed;
        IpaArchivePanel.Visibility = Visibility.Visible;
        foreach (var button in new[] { InstalledModeButton, AppleIdModeButton, ArchiveModeButton })
        {
            bool selected = button == ArchiveModeButton;
            button.SetResourceReference(Control.BackgroundProperty, selected ? "RiftSelected" : "RiftSurfaceSecondary");
            button.SetResourceReference(Control.ForegroundProperty, selected ? "RiftSelectedText" : "RiftText");
        }
        UpdateSelectionActions();
        RefreshIpaArchive(sender, e);
    }
    private void FilterIpaArchive(object sender, TextChangedEventArgs e) => ApplyArchiveFilter();
    private void ApplyArchiveFilter()
    {
        if (IpaArchiveList is null || IpaArchiveSearch is null) return;
        string query = IpaArchiveSearch.Text.Trim();
        IpaArchiveList.ItemsSource = _ipaArchive.Where(row => query.Length == 0 ||
            row.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
            row.BundleId.Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
        UpdateSelectionActions();
    }
    private void RefreshIpaArchive(object? sender, RoutedEventArgs? e)
    {
        SafeAsync(async () =>
        {
            _archiveScan?.Cancel();
            var scan = new CancellationTokenSource(); _archiveScan = scan;
            string directory = _downloadsDirectory;
            IpaArchiveStatus.Text = "Чтение архива IPA…";
            var previous = new Dictionary<string, IpaArchiveRow>(_archiveCache, StringComparer.OrdinalIgnoreCase);
            try
            {
                var rows = await Task.Run(() =>
                {
                    var result = new List<IpaArchiveRow>();
                    if (!Directory.Exists(directory)) return result;
                    foreach (string file in new[] { directory, System.IO.Path.Combine(directory, "Local IPA") }.Where(Directory.Exists).SelectMany(folder => Directory.EnumerateFiles(folder, "*.ipa", SearchOption.TopDirectoryOnly)))
                    {
                        scan.Token.ThrowIfCancellationRequested();
                        var info = new FileInfo(file);
                        if (info.Name.StartsWith('.')) continue;
                        if (previous.TryGetValue(file, out var cached) && cached.Size == info.Length && cached.Modified == info.LastWriteTimeUtc)
                            result.Add(cached);
                        else
                        {
                            var metadata = IpaPackageReader.Read(file);
                            result.Add(new(file, metadata.Name, metadata.BundleId, metadata.Version, info.Length, info.LastWriteTimeUtc));
                        }
                    }
                    return result.OrderBy(row => row.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
                }, scan.Token);
                if (scan.IsCancellationRequested || directory != _downloadsDirectory) return;
                _ipaArchive = rows;
                _archiveCache.Clear(); foreach (var row in rows) _archiveCache[row.Path] = row;
                ApplyArchiveFilter();
                IpaArchiveStatus.Text = rows.Count == 0 ? "Архив пуст. Добавьте IPA или скачайте приложение из Apple ID." :
                    $"Файлов: {rows.Count} · {rows.Sum(row => row.Size) / 1073741824d:0.##} ГБ · {directory}";
            }
            catch (OperationCanceledException) when (scan.IsCancellationRequested) { }
            finally { if (_archiveScan == scan) _archiveScan = null; scan.Dispose(); }
        });
    }
    private void ImportIpaArchive(object sender, RoutedEventArgs e)
    {
        var picker = new OpenFileDialog { Filter = "IPA (*.ipa)|*.ipa", Multiselect = true, Title = "Добавить IPA в архив NetDeck" };
        if (picker.ShowDialog(this) != true) return;
        string directory = _downloadsDirectory;
        SafeAsync(async () =>
        {
            int imported = await Task.Run(() =>
            {
                Directory.CreateDirectory(directory);
                int count = 0;
                foreach (string source in picker.FileNames)
                {
                    string destination = System.IO.Path.Combine(directory, System.IO.Path.GetFileName(source));
                    if (string.Equals(System.IO.Path.GetFullPath(source), System.IO.Path.GetFullPath(destination), StringComparison.OrdinalIgnoreCase)) continue;
                    // Never overwrite a previously downloaded IPA.
                    if (File.Exists(destination)) throw new IOException("В архиве уже есть «" + System.IO.Path.GetFileName(destination) + "». Переименуйте файл перед добавлением.");
                    string partial = destination + ".import-" + Guid.NewGuid().ToString("N");
                    try { File.Copy(source, partial); File.Move(partial, destination); count++; }
                    finally { if (File.Exists(partial)) File.Delete(partial); }
                }
                return count;
            });
            SetStatus($"Добавлено IPA: {imported}", NoticeKind.Success);
            RefreshIpaArchive(null, null);
        });
    }
    private void ArchiveSelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateSelectionActions();
    private void UpdateSelectionActions()
    {
        if (SelectionSummary is null || BatchDownloadButton is null) return;
        int count = _archiveMode ? IpaArchiveList.SelectedItems.Count : _appleIdMode ? AppList.SelectedItems.Count : InstalledAppsList.SelectedItems.Count;
        SelectionSummary.Text = count == 0 ? "Выберите приложения" : $"Выбрано: {count}";
        ApplicationActionBar.Visibility = count > 0 ? Visibility.Visible : Visibility.Collapsed;
        BatchDownloadButton.Visibility = _archiveMode || !StoreIntegrationIncluded ? Visibility.Collapsed : Visibility.Visible;
        BatchDownloadButton.IsEnabled = count > 0 && _authorizedThisRun;
        BatchInstallButton.Visibility = _archiveMode || StoreIntegrationIncluded ? Visibility.Visible : Visibility.Collapsed;
        BatchInstallButton.IsEnabled = count > 0 && SelectedDevice is not null && (_archiveMode || _authorizedThisRun);
        ArchiveRevealButton.Visibility = _archiveMode ? Visibility.Visible : Visibility.Collapsed;
        ArchiveRevealButton.IsEnabled = count > 0;
        ArchiveDeleteButton.Visibility = _archiveMode ? Visibility.Visible : Visibility.Collapsed;
        ArchiveDeleteButton.IsEnabled = count > 0;
        BatchUninstallButton.Visibility = !_archiveMode && !_appleIdMode ? Visibility.Visible : Visibility.Collapsed;
        BatchUninstallButton.IsEnabled = count > 0 && SelectedDevice is not null;
        InspectorToggle.IsEnabled = !_archiveMode;
        if (_archiveMode) ApplicationInspectorCard.Visibility = Visibility.Collapsed;
    }
    private void ClearAppSelection(object sender, RoutedEventArgs e)
    {
        InstalledAppsList.SelectedItems.Clear(); AppList.SelectedItems.Clear(); IpaArchiveList.SelectedItems.Clear(); UpdateSelectionActions();
    }
    private void DownloadSelection(object sender, RoutedEventArgs e) => QueueSelection(false);
    private void InstallSelection(object sender, RoutedEventArgs e)
    {
        if (_archiveMode) OpenIpaQueue(IpaArchiveList.SelectedItems.Cast<IpaArchiveRow>().Select(row => row.Path).ToArray());
        else QueueSelection(true);
    }
    private void QueueSelection(bool install)
    {
        var storeRows = AppList.SelectedItems.Cast<StoreAppTile>().Select(row => row.App).ToArray();
        var installedRows = InstalledAppsList.SelectedItems.Cast<InstalledAppTile>().ToArray();
        bool apple = _appleIdMode;
        var device = SelectedDevice;
        SafeAsync(async () =>
        {
            RequireLogin();
            if (install && device is null) throw new IOException("Подключите iPhone для установки.");
            if (apple) foreach (var row in storeRows) StartDownload(row, install, false);
            else foreach (var row in installedRows)
            {
                var owned = _purchasedApps.FirstOrDefault(a => string.Equals(a.BundleId, row.BundleId, StringComparison.OrdinalIgnoreCase));
                long? id = owned?.AdamId ?? row.App.AdamId;
                if (id is null && device is not null) id = await DeviceStoreMetadataService.TryGetAdamIdAsync(device.Udid, row.BundleId);
                if (id is null || id <= 0) throw new IOException("Не найден Adam ID для «" + row.Name + "». Обновите список приложений или историю покупок.");
                if (device?.Udid != SelectedDevice?.Udid) throw new IOException("Выбранный iPhone изменился. Повторите действие.");
                StartDownload(owned ?? new StoreApp(id.Value, row.Name, row.BundleId, ""), install, false);
            }
        });
    }
    private void RevealArchiveSelection(object sender, RoutedEventArgs e)
    {
        foreach (var row in IpaArchiveList.SelectedItems.Cast<IpaArchiveRow>().Take(10))
            if (File.Exists(row.Path)) System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe")
                { UseShellExecute = true, ArgumentList = { "/select,", row.Path } });
    }
    private void DeleteArchiveSelection(object sender, RoutedEventArgs e)
    {
        var rows = IpaArchiveList.SelectedItems.Cast<IpaArchiveRow>().ToArray();
        if (rows.Length == 0 || !RiftAlertWindow.Confirm(this, "Удалить IPA из архива?", $"Файлов: {rows.Length}. Они будут перемещены в Корзину Windows. Приложения на iPhone не изменятся.", "Удалить IPA")) return;
        SafeAsync(async () =>
        {
            await Task.Run(() => { foreach (var row in rows) if (File.Exists(row.Path)) Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(row.Path, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin); });
            RefreshIpaArchive(null, null);
        });
    }
    private void UninstallSelection(object sender, RoutedEventArgs e)
    {
        var rows = InstalledAppsList.SelectedItems.Cast<InstalledAppTile>().ToArray(); var device = SelectedDevice;
        if (device is null || rows.Length == 0 || !RiftAlertWindow.Confirm(this, "Удалить приложения с iPhone?", $"Приложений: {rows.Length}. Их данные на выбранном iPhone тоже будут удалены. Сохранённые IPA останутся в архиве.", "Удалить с iPhone")) return;
        SafeAsync(async () =>
        {
            foreach (var row in rows)
            {
                if (SelectedDevice?.Udid != device.Udid) throw new IOException("Выбранный iPhone изменился. Удаление остановлено.");
                await _devices.UninstallAsync(device, row.BundleId);
            }
            LoadInstalledApps(this, new RoutedEventArgs()); SetStatus("Приложения удалены с iPhone.", NoticeKind.Success);
        });
    }
    private readonly System.Windows.Threading.DispatcherTimer _artworkViewportTimer = new() { Interval = TimeSpan.FromMilliseconds(180) };
    private int _artworkViewportStart;
    private CancellationTokenSource? _artworkViewportCancellation;
    private void LoadVisibleArtwork(object sender, ScrollChangedEventArgs e)
    {
        if (App.IsUiSmoke || !IsLoaded || sender is not ListView view || view.ItemsSource is not StoreAppTile[]) return;
        if (Math.Abs(e.VerticalChange) < 1 && e.ViewportHeightChange == 0) return;
        _artworkViewportStart = Math.Max(0, (int)e.VerticalOffset - 10);
        _artworkViewportTimer.Stop(); _artworkViewportTimer.Start();
    }
    private async Task LoadViewportArtworkAsync()
    {
        _artworkViewportTimer.Stop();
        if (AppList.ItemsSource is not StoreAppTile[] rows || _storeArtworkCancellation is null) return;
        var previous = _artworkViewportCancellation; previous?.Cancel();
        var request = CancellationTokenSource.CreateLinkedTokenSource(_storeArtworkCancellation.Token); _artworkViewportCancellation = request;
        int start = Math.Clamp(_artworkViewportStart, 0, Math.Max(0, rows.Length - 1));
        // Item models must release images too; evicting the bitmap cache alone is insufficient.
        for (int i = 0; i < rows.Length; i++)
            if ((i < start - 100 || i > start + 200) && rows[i].Icon != null) rows[i].Icon = null;
        try
        {
            await StoreAppArtwork.LoadAsync(rows.Skip(start).Take(100).ToArray(), (tile, icon) => Dispatcher.BeginInvoke((Action)(() =>
            {
                if (!request.IsCancellationRequested && AppList.ItemsSource == rows) tile.Icon = icon;
            })), request.Token, _artworkCountry);
        }
        finally { if (_artworkViewportCancellation == request) _artworkViewportCancellation = null; request.Dispose(); }
    }
    private void ScheduleDownloadRefresh()
    {
        if (_downloadRefreshPending || Dispatcher.HasShutdownStarted) return;
        _downloadRefreshPending = true;
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, (Action)(() =>
        { _downloadRefreshPending = false; RefreshDownloads(); }));
    }
    private void PauseResumeDownload(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: DownloadJob job } || job.ControlBusy) return;
        SafeAsync(async () =>
        {
            job.ControlBusy = true;
            try
            {
                bool pause = job.Status != "Приостановлено";
                await job.Control.SetPausedAsync(pause, job.Cancellation.Token);
                job.Status = pause ? "Приостановлено" : "Загрузка";
                job.SpeedBytesPerSecond = 0;
            }
            finally { job.ControlBusy = false; }
        });
    }
}
internal sealed record IpaArchiveRow(string Path, string Name, string BundleId, string Version, long Size, DateTime Modified)
{
    public string SizeText => Size >= 1073741824 ? $"{Size / 1073741824d:0.##} ГБ" : $"{Size / 1048576d:0.#} МБ";
}
