using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using RiftManager.Core;
namespace RiftManager.App;
public partial class MainWindow
{
    private async Task RunUiSmokeAsync()
    {
        string directory = App.UiSmokeDirectory!;
        try
        {
            var results = new List<object>();
            if (!StoreIntegrationIncluded && (HeaderAccountButton.Visibility != Visibility.Collapsed ||
                AppleIdModeButton.Visibility != Visibility.Collapsed || OverviewStoreButton.Visibility != Visibility.Collapsed ||
                NewStoreDownloadButton.Visibility != Visibility.Collapsed))
                throw new InvalidOperationException("Недоступные функции Apple ID видны в публичной сборке.");
            foreach (bool dark in new[] { false, true })
            {
                _themeMode = dark ? "Dark" : "Light"; ApplyTheme();
                SetSelectedNavigation("Overview");
                foreach (var size in new[] { (1280d, 900d), (960d, 720d), (640d, 520d) })
                {
                    Width = size.Item1; Height = size.Item2; UpdateResponsiveLayout();
                    NavigateTo("Overview");
                    OverviewDeviceName.Text = "NetDeck";
                    OverviewDeviceMeta.Text = "QA · без подключённого iPhone";
                    await CaptureUiAsync($"overview-disconnected-{(dark ? "dark" : "light")}-{size.Item1}");
                    results.Add(new { page = "Overview", dark, width = size.Item1, height = size.Item2, handle = new System.Windows.Interop.WindowInteropHelper(this).Handle != 0, workspace = WorkspaceTablet.ActualWidth, content = PageHost.ActualWidth });
                }
                Width = 1400; Height = 940; UpdateResponsiveLayout(); NavigateTo("Overview");
                OverviewDeviceName.Text = "iPhone 17 Pro"; OverviewDeviceMeta.Text = "QA · демонстрационные данные";
                OverviewHeroDisconnected.Visibility = Visibility.Collapsed; OverviewHeroPhone.Visibility = Visibility.Visible; OverviewHeroPhone.Opacity = 1;
                OverviewModel.Text = "iPhone 17 Pro"; OverviewIOS.Text = "27.2"; OverviewProductType.Text = "iPhone18,1";
                OverviewDeviceId.Text = "UDID: QA-FIXTURE"; DeviceSummary.Text = "Тест интерфейса · без USB-операций";
                OverviewStorageUsed.Text = "97,5 ГБ"; OverviewStorageTotal.Text = "из 255 ГБ"; OverviewStorageFree.Text = "Свободно 157,5 ГБ"; OverviewStorageProgress.Value = 38;
                OverviewBatteryPercent.Text = "67%"; OverviewBatteryProgress.Value = 67;
                await CaptureUiAsync($"overview-fixture-{(dark ? "dark" : "light")}");
                // Populate actual list controls to exercise bindings, selection and virtualized rows.
                _installedAppTiles = Enumerable.Range(1, 1500).Select(i => new InstalledAppTile(new InstalledApp($"Приложение {i:0000}", $"com.example.application{i}", "2.5", i))).ToArray();
                _installedApps = _installedAppTiles.Select(row => row.App).ToArray();
                InstalledAppsList.ItemsSource = _installedAppTiles;
                InstalledAppsStatus.Text = "QA · 1500 демонстрационных строк";
                NavigateTo("Applications"); SetApplicationMode(false);
                InstalledAppsList.SelectedItems.Add(_installedAppTiles[0]); InstalledAppsList.SelectedItems.Add(_installedAppTiles[1]);
                await CaptureUiAsync($"applications-{(dark ? "dark" : "light")}");
                int realized = Enumerable.Range(0, InstalledAppsList.Items.Count).Count(i => InstalledAppsList.ItemContainerGenerator.ContainerFromIndex(i) != null);
                if (realized > 200) throw new InvalidOperationException("Список приложений не виртуализирован.");
                results.Add(new { page = "Applications", dark, rows = InstalledAppsList.Items.Count, selected = InstalledAppsList.SelectedItems.Count, status = SelectionSummary.Text, realized });
                ToggleApplicationInspector(this, new RoutedEventArgs()); await CaptureUiAsync($"application-details-{(dark ? "dark" : "light")}"); CloseApplicationInspector(this, new RoutedEventArgs());
                foreach (var page in new[] { "Downloads", "Backups", "Files", "Settings" })
                {
                    NavigateTo(page); await CaptureUiAsync($"{page.ToLowerInvariant()}-{(dark ? "dark" : "light")}");
                }
                NavigateTo("Applications"); ShowArchiveMode(this, new RoutedEventArgs());
                await CaptureUiAsync($"archive-empty-{(dark ? "dark" : "light")}");
                foreach (var compactPage in new[] { "Applications", "Downloads", "Backups", "Files", "Settings" })
                {
                    Width = 640; Height = 520; NavigateTo(compactPage);
                    await CaptureUiAsync($"{compactPage.ToLowerInvariant()}-compact-{(dark ? "dark" : "light")}");
                }
            }
            File.WriteAllText(System.IO.Path.Combine(directory, "ui-report.json"), JsonSerializer.Serialize(results, new JsonSerializerOptions { WriteIndented = true }));
            System.Windows.Application.Current.Shutdown(0);
        }
        catch (Exception ex)
        {
            File.WriteAllText(System.IO.Path.Combine(directory, "failure.txt"), ex.ToString());
            System.Windows.Application.Current.Shutdown(1);
        }
    }
    private async Task CaptureUiAsync(string name)
    {
        await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
        await Task.Delay(250);
        UpdateLayout();
        if (ContentTabs.Visibility == Visibility.Visible && ContentTabsShell.ActualWidth > HeaderLayout.ActualWidth + 1) throw new InvalidOperationException("Вкладки выходят за границу окна: " + name);
        if (ActualWidth <= 0 || ActualHeight <= 0 || PageHost.ActualWidth <= 0) throw new InvalidOperationException("Окно не прошло компоновку: " + name);
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(ActualWidth), (int)Math.Ceiling(ActualHeight), 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(this);
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var output = File.Create(System.IO.Path.Combine(App.UiSmokeDirectory!, name + ".png")); encoder.Save(output);
    }
}
