using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Threading;
using AuroraWallpaper.Models;
using AuroraWallpaper.Native;

namespace AuroraWallpaper.Engine;

/// <summary>
/// 统一壁纸播放引擎调度器：管理静态/GIF/MP4/WEBM 切换、多显示器宿主、全屏与电池自动暂停、桌面安全恢复。
/// </summary>
public sealed class WallpaperEngineManager : IDisposable
{
    private readonly StaticWallpaperService _staticService = new();
    private readonly List<DesktopHostWindow> _hosts = [];
    private readonly DispatcherTimer _powerAndFullscreenTimer;
    private readonly uint _currentPid = (uint)Process.GetCurrentProcess().Id;

    private AppSettings _settings;
    private bool _manualPaused;
    private bool _autoPaused;
    private bool _disposed;

    public WallpaperItem? CurrentWallpaper { get; private set; }
    public bool IsDynamicActive => CurrentWallpaper?.IsDynamic == true && _hosts.Count > 0;
    public bool IsPaused => _manualPaused || _autoPaused;
    public string StatusReason { get; private set; } = "就绪";

    public event Action<string>? StatusChanged;

    public WallpaperEngineManager(AppSettings settings)
    {
        _settings = settings;
        _powerAndFullscreenTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(2)
        };
        _powerAndFullscreenTimer.Tick += OnMonitorStateTick;
        _powerAndFullscreenTimer.Start();
    }

    public void UpdateSettings(AppSettings settings, bool rebuildHosts = false)
    {
        _settings = settings;
        if (rebuildHosts && CurrentWallpaper?.IsDynamic == true)
        {
            RebuildHosts();
            ApplyWallpaper(CurrentWallpaper);
            return;
        }

        foreach (var host in _hosts)
        {
            host.SetAudio(_settings.IsMuted, _settings.Volume);
            host.ApplyDisplayMode(_settings.DisplayMode);
        }

        if (CurrentWallpaper != null && !CurrentWallpaper.IsDynamic)
        {
            _staticService.ApplyStaticWallpaper(CurrentWallpaper.FilePath, _settings.DisplayMode);
        }
    }

    public (bool Success, string Message) ApplyWallpaper(WallpaperItem item)
    {
        if (!File.Exists(item.FilePath))
        {
            return (false, $"壁纸文件不存在：{item.FilePath}");
        }

        CurrentWallpaper = item;
        _manualPaused = false;
        _autoPaused = false;

        if (!item.IsDynamic)
        {
            HideAllDynamicHosts();
            _staticService.ApplyStaticWallpaper(item.FilePath, _settings.DisplayMode);
            StatusReason = $"静态壁纸运行中 · {item.Title}";
            StatusChanged?.Invoke(StatusReason);
            return (true, StatusReason);
        }

        if (_hosts.Count == 0)
        {
            RebuildHosts();
        }

        if (_hosts.Count == 0 || !_hosts.Any(h => h.IsMpvAvailable))
        {
            StatusReason = "未检测到 libmpv-2.dll 动态引擎，无法播放视频/GIF 壁纸";
            StatusChanged?.Invoke(StatusReason);
            return (false, StatusReason);
        }

        foreach (var host in _hosts)
        {
            host.ApplyDisplayMode(_settings.DisplayMode);
            host.SetAudio(_settings.IsMuted, _settings.Volume);
            host.LoadFile(item.FilePath);
        }

        StatusReason = $"动态引擎播放中 · {item.Title}";
        StatusChanged?.Invoke(StatusReason);
        return (true, StatusReason);
    }

    public void ToggleManualPause()
    {
        if (!IsDynamicActive) return;
        _manualPaused = !_manualPaused;
        ApplyEffectivePauseState();
    }

    public void SetManualPause(bool paused)
    {
        if (!IsDynamicActive) return;
        _manualPaused = paused;
        ApplyEffectivePauseState();
    }

    private void OnMonitorStateTick(object? sender, EventArgs e)
    {
        if (!IsDynamicActive) return;

        bool shouldAutoPause = false;
        string? reason = null;

        if (_settings.PauseOnBattery && SystemStateMonitor.IsOnBatteryPower())
        {
            shouldAutoPause = true;
            reason = "已暂停（笔记本电池省电模式）";
        }
        else if (_settings.PauseOnFullscreen && SystemStateMonitor.IsFullscreenAppActive(_currentPid))
        {
            shouldAutoPause = true;
            reason = "已暂停（检测到全屏游戏或应用）";
        }

        if (shouldAutoPause != _autoPaused)
        {
            _autoPaused = shouldAutoPause;
            ApplyEffectivePauseState(reason);
        }
    }

    private void ApplyEffectivePauseState(string? overrideReason = null)
    {
        bool paused = _manualPaused || _autoPaused;
        foreach (var host in _hosts)
        {
            host.SetPaused(paused);
        }

        if (paused)
        {
            StatusReason = overrideReason ?? (_manualPaused ? "动态壁纸已手动暂停" : "动态壁纸已自动暂停");
        }
        else if (CurrentWallpaper != null)
        {
            StatusReason = $"动态引擎播放中 · {CurrentWallpaper.Title}";
        }
        StatusChanged?.Invoke(StatusReason);
    }

    private void RebuildHosts()
    {
        DisposeHosts();

        var targets = GetTargetMonitors();
        foreach (var mon in targets)
        {
            var host = new DesktopHostWindow(mon);
            host.Initialize(_settings);
            _hosts.Add(host);
        }
    }

    private List<MonitorInfo> GetTargetMonitors()
    {
        var all = ScreenHelper.GetMonitors();
        return _settings.MultiMonitor switch
        {
            MultiMonitorMode.PrimaryOnly => [all.FirstOrDefault(m => m.IsPrimary) ?? all[0]],
            MultiMonitorMode.SpanAll => [ScreenHelper.GetVirtualScreenBounds()],
            _ => all
        };
    }

    private void HideAllDynamicHosts()
    {
        foreach (var host in _hosts)
        {
            host.StopAndHide();
        }
    }

    private void DisposeHosts()
    {
        foreach (var host in _hosts)
        {
            host.Dispose();
        }
        _hosts.Clear();
    }

    public void RestoreDesktop()
    {
        HideAllDynamicHosts();
        DisposeHosts();
        DesktopWorkerW.RestoreOriginalDesktop(_settings.OriginalWindowsWallpaperPath);
        StatusReason = "已恢复原始 Windows 桌面";
        StatusChanged?.Invoke(StatusReason);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _powerAndFullscreenTimer.Stop();
        RestoreDesktop();
    }
}
