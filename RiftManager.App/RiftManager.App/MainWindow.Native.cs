using System;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Threading;
namespace RiftManager.App;
public partial class MainWindow
{
    private HwndSource? _nativeSource;
    private readonly DispatcherTimer _usbRefreshTimer = new() { Interval = TimeSpan.FromMilliseconds(700) };
    private void AttachNativeWindow()
    {
        _nativeSource = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
        _nativeSource?.AddHook(WindowMessage);
        _usbRefreshTimer.Tick += async (_, _) => { _usbRefreshTimer.Stop(); if (!App.IsUiSmoke) await PollDevicesAsync(); };
        SetNativeCaptionTheme(_appliedDarkTheme == true);
    }
    private nint WindowMessage(nint hwnd, int message, nint wparam, nint lparam, ref bool handled)
    {
        if (message == 0x0219 && !App.IsUiSmoke) { _usbRefreshTimer.Stop(); _usbRefreshTimer.Start(); }
        return 0;
    }
    private void DetachNativeWindow() { _usbRefreshTimer.Stop(); _nativeSource?.RemoveHook(WindowMessage); _nativeSource = null; }
    private void SetNativeCaptionTheme(bool dark)
    {
        nint handle = new WindowInteropHelper(this).Handle; if (handle == 0) return;
        int value = dark ? 1 : 0;
        try { if (DwmSetWindowAttribute(handle, 20, ref value, sizeof(int)) != 0) DwmSetWindowAttribute(handle, 19, ref value, sizeof(int)); }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException) { }
    }
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(nint hwnd, int attribute, ref int value, int size);
}
