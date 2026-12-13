using System;
using System.Collections.Generic;
using System.Text;

namespace AuroraWallpaper.Native;

/// <summary>
/// 监测全屏游戏/应用与笔记本电池供电状态，用于自动暂停动态壁纸以降低资源占用。
/// </summary>
public static class SystemStateMonitor
{
    private static readonly HashSet<string> IgnoredShellClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Progman",
        "WorkerW",
        "Shell_TrayWnd",
        "Shell_SecondaryTrayWnd",
        "Windows.UI.Core.CoreWindow",
        "XamlExplorerHostIslandWindow"
    };

    public static bool IsOnBatteryPower()
    {
        if (Win32Native.GetSystemPowerStatus(out var status))
        {
            // ACLineStatus == 0 表示断开交流电源（使用电池）
            return status.ACLineStatus == 0;
        }
        return false;
    }

    public static bool IsFullscreenAppActive(uint currentProcessId)
    {
        IntPtr fg = Win32Native.GetForegroundWindow();
        if (fg == IntPtr.Zero || !Win32Native.IsWindowVisible(fg))
        {
            return false;
        }

        Win32Native.GetWindowThreadProcessId(fg, out uint pid);
        if (pid == currentProcessId)
        {
            return false;
        }

        var className = new StringBuilder(256);
        Win32Native.GetClassName(fg, className, className.Capacity);
        if (IgnoredShellClasses.Contains(className.ToString()))
        {
            return false;
        }

        if (!Win32Native.GetWindowRect(fg, out var rect))
        {
            return false;
        }

        var monitors = ScreenHelper.GetMonitors();
        foreach (var mon in monitors)
        {
            bool coversMonitor =
                rect.Left <= mon.Left + 2 &&
                rect.Top <= mon.Top + 2 &&
                rect.Right >= mon.Left + mon.Width - 2 &&
                rect.Bottom >= mon.Top + mon.Height - 2;

            if (coversMonitor)
            {
                return true;
            }
        }

        return false;
    }
}
