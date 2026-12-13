using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace AuroraWallpaper.Services;

/// <summary>
/// 系统托盘管理服务（严格隔离 WinForms 命名空间以避免与 WPF 冲突）。
/// </summary>
public sealed class TrayService : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _rotationToggleItem;
    private readonly ToolStripMenuItem _pauseVideoItem;
    private bool _disposed;

    public event Action? ShowMainWindowRequested;
    public event Action? NextWallpaperRequested;
    public event Action? ToggleRotationRequested;
    public event Action? ToggleDynamicPauseRequested;
    public event Action? ExitApplicationRequested;

    public TrayService()
    {
        var menu = new ContextMenuStrip();

        var openItem = new ToolStripMenuItem("打开 极光壁纸");
        openItem.Click += (_, _) => ShowMainWindowRequested?.Invoke();
        menu.Items.Add(openItem);

        var nextItem = new ToolStripMenuItem("立即切换下一张");
        nextItem.Click += (_, _) => NextWallpaperRequested?.Invoke();
        menu.Items.Add(nextItem);

        _rotationToggleItem = new ToolStripMenuItem("暂停/恢复自动轮换");
        _rotationToggleItem.Click += (_, _) => ToggleRotationRequested?.Invoke();
        menu.Items.Add(_rotationToggleItem);

        _pauseVideoItem = new ToolStripMenuItem("暂停/恢复动态壁纸");
        _pauseVideoItem.Click += (_, _) => ToggleDynamicPauseRequested?.Invoke();
        menu.Items.Add(_pauseVideoItem);

        menu.Items.Add(new ToolStripSeparator());

        var exitItem = new ToolStripMenuItem("退出并恢复桌面");
        exitItem.Click += (_, _) => ExitApplicationRequested?.Invoke();
        menu.Items.Add(exitItem);

        Icon? appIcon = LoadIcon();
        _notifyIcon = new NotifyIcon
        {
            Text = "Aurora Wallpaper 极光壁纸",
            Icon = appIcon ?? SystemIcons.Application,
            ContextMenuStrip = menu,
            Visible = true
        };

        _notifyIcon.DoubleClick += (_, _) => ShowMainWindowRequested?.Invoke();
    }

    public void UpdateMenuStates(bool rotationEnabled, bool dynamicPaused)
    {
        _rotationToggleItem.Text = rotationEnabled ? "暂停自动轮换" : "恢复自动轮换";
        _pauseVideoItem.Text = dynamicPaused ? "恢复动态壁纸" : "暂停动态壁纸";
    }

    public void ShowBalloon(string title, string message)
    {
        _notifyIcon.ShowBalloonTip(2500, title, message, ToolTipIcon.Info);
    }

    private static Icon? LoadIcon()
    {
        try
        {
            string iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "aurora.ico");
            if (File.Exists(iconPath))
            {
                return new Icon(iconPath);
            }
        }
        catch { }
        return null;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
    }
}
