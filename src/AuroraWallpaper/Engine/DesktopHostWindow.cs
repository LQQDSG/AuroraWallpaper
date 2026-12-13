using System;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using AuroraWallpaper.Models;
using AuroraWallpaper.Native;

namespace AuroraWallpaper.Engine;

/// <summary>
/// 挂载在 WorkerW 下的单个显示器动态壁纸宿主窗口，内部托管 libmpv 渲染实例。
/// </summary>
public sealed class DesktopHostWindow : IDisposable
{
    private readonly Window _hostWindow;
    private IntPtr _hwnd = IntPtr.Zero;
    private IntPtr _mpvHandle = IntPtr.Zero;
    private bool _disposed;

    public MonitorInfo Monitor { get; }
    public bool IsMpvAvailable { get; private set; }

    public DesktopHostWindow(MonitorInfo monitor)
    {
        Monitor = monitor;
        _hostWindow = new Window
        {
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            ShowActivated = false,
            AllowsTransparency = false,
            Background = Brushes.Black,
            Left = monitor.Left,
            Top = monitor.Top,
            Width = monitor.Width,
            Height = monitor.Height,
            Title = $"AuroraWallpaperHost_{monitor.DeviceName}"
        };
    }

    public void Initialize(AppSettings settings)
    {
        if (_hwnd != IntPtr.Zero) return;

        var helper = new WindowInteropHelper(_hostWindow);
        _hwnd = helper.EnsureHandle();

        DesktopWorkerW.AttachToDesktop(_hwnd, Monitor.Left, Monitor.Top, Monitor.Width, Monitor.Height);

        string dllPath = Path.Combine(AppContext.BaseDirectory, "libmpv-2.dll");
        if (!File.Exists(dllPath))
        {
            IsMpvAvailable = false;
            return;
        }

        _mpvHandle = MpvInterop.mpv_create();
        if (_mpvHandle == IntPtr.Zero)
        {
            IsMpvAvailable = false;
            return;
        }

        MpvInterop.SetOptionString(_mpvHandle, "wid", _hwnd.ToInt64().ToString());
        MpvInterop.SetOptionString(_mpvHandle, "vo", "gpu");
        MpvInterop.SetOptionString(_mpvHandle, "gpu-api", "d3d11");
        MpvInterop.SetOptionString(_mpvHandle, "hwdec", "auto-safe");
        MpvInterop.SetOptionString(_mpvHandle, "loop-file", "inf");
        MpvInterop.SetOptionString(_mpvHandle, "osc", "no");
        MpvInterop.SetOptionString(_mpvHandle, "osd-level", "0");
        MpvInterop.SetOptionString(_mpvHandle, "input-default-bindings", "no");
        MpvInterop.SetOptionString(_mpvHandle, "input-vo-keyboard", "no");
        MpvInterop.SetOptionString(_mpvHandle, "keep-open", "yes");
        MpvInterop.SetOptionString(_mpvHandle, "idle", "yes");
        MpvInterop.SetOptionString(_mpvHandle, "mute", settings.IsMuted ? "yes" : "no");
        MpvInterop.SetOptionString(_mpvHandle, "volume", settings.Volume.ToString());

        if (settings.LowResourceMode)
        {
            MpvInterop.SetOptionString(_mpvHandle, "profile", "fast");
            MpvInterop.SetOptionString(_mpvHandle, "demuxer-max-bytes", "32MiB");
        }

        ApplyDisplayModeInternal(settings.DisplayMode);

        int initResult = MpvInterop.mpv_initialize(_mpvHandle);
        IsMpvAvailable = initResult >= 0;
        if (!IsMpvAvailable)
        {
            MpvInterop.mpv_terminate_destroy(_mpvHandle);
            _mpvHandle = IntPtr.Zero;
        }
    }

    public void LoadFile(string filePath)
    {
        if (!IsMpvAvailable || _mpvHandle == IntPtr.Zero) return;
        Show();
        MpvInterop.Command(_mpvHandle, "loadfile", filePath, "replace");
        MpvInterop.SetPropertyString(_mpvHandle, "pause", "no");
    }

    public void SetPaused(bool paused)
    {
        if (!IsMpvAvailable || _mpvHandle == IntPtr.Zero) return;
        MpvInterop.SetPropertyString(_mpvHandle, "pause", paused ? "yes" : "no");
    }

    public void SetAudio(bool muted, int volume)
    {
        if (!IsMpvAvailable || _mpvHandle == IntPtr.Zero) return;
        MpvInterop.SetPropertyString(_mpvHandle, "mute", muted ? "yes" : "no");
        MpvInterop.SetPropertyString(_mpvHandle, "volume", Math.Clamp(volume, 0, 100).ToString());
    }

    public void ApplyDisplayMode(WallpaperDisplayMode mode)
    {
        if (!IsMpvAvailable || _mpvHandle == IntPtr.Zero) return;
        ApplyDisplayModeInternal(mode);
    }

    private void ApplyDisplayModeInternal(WallpaperDisplayMode mode)
    {
        if (_mpvHandle == IntPtr.Zero) return;
        switch (mode)
        {
            case WallpaperDisplayMode.Fill:
                MpvInterop.SetPropertyString(_mpvHandle, "keepaspect", "yes");
                MpvInterop.SetPropertyString(_mpvHandle, "panscan", "1.0");
                MpvInterop.SetPropertyString(_mpvHandle, "video-unscaled", "no");
                break;
            case WallpaperDisplayMode.Fit:
                MpvInterop.SetPropertyString(_mpvHandle, "keepaspect", "yes");
                MpvInterop.SetPropertyString(_mpvHandle, "panscan", "0.0");
                MpvInterop.SetPropertyString(_mpvHandle, "video-unscaled", "no");
                break;
            case WallpaperDisplayMode.Stretch:
                MpvInterop.SetPropertyString(_mpvHandle, "keepaspect", "no");
                MpvInterop.SetPropertyString(_mpvHandle, "panscan", "0.0");
                MpvInterop.SetPropertyString(_mpvHandle, "video-unscaled", "no");
                break;
            case WallpaperDisplayMode.Center:
                MpvInterop.SetPropertyString(_mpvHandle, "keepaspect", "yes");
                MpvInterop.SetPropertyString(_mpvHandle, "panscan", "0.0");
                MpvInterop.SetPropertyString(_mpvHandle, "video-unscaled", "yes");
                break;
        }
    }

    public void Show()
    {
        if (_hwnd != IntPtr.Zero)
        {
            Win32Native.ShowWindow(_hwnd, Win32Native.SW_SHOWNOACTIVATE);
        }
    }

    public void StopAndHide()
    {
        if (IsMpvAvailable && _mpvHandle != IntPtr.Zero)
        {
            MpvInterop.Command(_mpvHandle, "stop");
        }
        if (_hwnd != IntPtr.Zero)
        {
            Win32Native.ShowWindow(_hwnd, Win32Native.SW_HIDE);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        try
        {
            if (_mpvHandle != IntPtr.Zero)
            {
                MpvInterop.mpv_terminate_destroy(_mpvHandle);
                _mpvHandle = IntPtr.Zero;
            }
        }
        catch { }

        try
        {
            if (_hwnd != IntPtr.Zero)
            {
                Win32Native.ShowWindow(_hwnd, Win32Native.SW_HIDE);
                Win32Native.SetParent(_hwnd, IntPtr.Zero);
            }
            _hostWindow.Close();
        }
        catch { }
    }
}
