using System;
using System.IO;
using System.Text;

namespace AuroraWallpaper.Native;

/// <summary>
/// 负责将动态壁纸宿主窗口挂载到 Windows 桌面图标层（SHELLDLL_DefView）后方的 WorkerW，
/// 兼容 Windows 10 与 Windows 11（含 24H2/25H2 Raised Desktop 架构）。
/// </summary>
public static class DesktopWorkerW
{
    private const uint WM_SPAWN_WORKER = 0x052C;

    public static IntPtr GetWorkerWHandle()
    {
        IntPtr progman = Win32Native.FindWindow("Progman", null);
        if (progman == IntPtr.Zero)
        {
            return IntPtr.Zero;
        }

        // 发送未公开消息 0x052C，促使桌面管理器在图标层下方创建 WorkerW
        Win32Native.SendMessageTimeout(
            progman,
            WM_SPAWN_WORKER,
            new IntPtr(0xD),
            new IntPtr(0x1),
            Win32Native.SMTO_NORMAL,
            1000,
            out _);

        IntPtr workerW = IntPtr.Zero;

        // 1. 经典 Windows 10 / Windows 11 22H2-23H2：WorkerW 是包含 SHELLDLL_DefView 的顶层窗口的下一个兄弟窗口
        Win32Native.EnumWindows((topHandle, _) =>
        {
            IntPtr shellView = Win32Native.FindWindowEx(topHandle, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (shellView != IntPtr.Zero)
            {
                workerW = Win32Native.FindWindowEx(IntPtr.Zero, topHandle, "WorkerW", null);
                return false;
            }
            return true;
        }, IntPtr.Zero);

        if (workerW != IntPtr.Zero)
        {
            return workerW;
        }

        // 2. Windows 11 24H2+ Raised Desktop：WorkerW 作为 Progman 的子窗口存在，位于 SHELLDLL_DefView 之后
        IntPtr defViewInProgman = Win32Native.FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
        if (defViewInProgman != IntPtr.Zero)
        {
            workerW = Win32Native.FindWindowEx(progman, defViewInProgman, "WorkerW", null);
            if (workerW != IntPtr.Zero)
            {
                return workerW;
            }
        }

        return progman;
    }

    public static bool AttachToDesktop(IntPtr childHwnd, int screenLeft, int screenTop, int width, int height)
    {
        IntPtr workerW = GetWorkerWHandle();
        if (workerW == IntPtr.Zero || childHwnd == IntPtr.Zero)
        {
            return false;
        }

        // 调整样式为无边框子窗口，避免出现在任务栏或 Alt+Tab
        long style = Win32Native.GetWindowLongPtr(childHwnd, Win32Native.GWL_STYLE).ToInt64();
        style &= ~(long)(Win32Native.WS_POPUP | Win32Native.WS_CAPTION | Win32Native.WS_THICKFRAME);
        style |= (long)(Win32Native.WS_CHILD | Win32Native.WS_VISIBLE);
        Win32Native.SetWindowLongPtr(childHwnd, Win32Native.GWL_STYLE, new IntPtr(style));

        long exStyle = Win32Native.GetWindowLongPtr(childHwnd, Win32Native.GWL_EXSTYLE).ToInt64();
        exStyle |= (long)(Win32Native.WS_EX_TOOLWINDOW | Win32Native.WS_EX_NOACTIVATE);
        Win32Native.SetWindowLongPtr(childHwnd, Win32Native.GWL_EXSTYLE, new IntPtr(exStyle));

        Win32Native.SetParent(childHwnd, workerW);

        // 将虚拟屏幕绝对坐标转换为 WorkerW 相对坐标
        int virtualLeft = Win32Native.GetSystemMetrics(Win32Native.SM_XVIRTUALSCREEN);
        int virtualTop = Win32Native.GetSystemMetrics(Win32Native.SM_YVIRTUALSCREEN);
        int relX = screenLeft - virtualLeft;
        int relY = screenTop - virtualTop;

        Win32Native.SetWindowPos(
            childHwnd,
            IntPtr.Zero,
            relX,
            relY,
            width,
            height,
            Win32Native.SWP_NOZORDER | Win32Native.SWP_NOACTIVATE | Win32Native.SWP_FRAMECHANGED | Win32Native.SWP_SHOWWINDOW);

        Win32Native.ShowWindow(childHwnd, Win32Native.SW_SHOWNOACTIVATE);
        return true;
    }

    public static string GetCurrentSystemWallpaperPath()
    {
        var sb = new StringBuilder(1024);
        if (Win32Native.SystemParametersInfo(Win32Native.SPI_GETDESKWALLPAPER, (uint)sb.Capacity, sb, 0))
        {
            return sb.ToString();
        }
        return string.Empty;
    }

    /// <summary>
    /// 退出或崩溃恢复时刷新桌面并还原原始系统壁纸，防止桌面残留黑屏或冻结帧。
    /// </summary>
    public static void RestoreOriginalDesktop(string? originalWallpaperPath)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(originalWallpaperPath) && File.Exists(originalWallpaperPath))
            {
                Win32Native.SystemParametersInfo(
                    Win32Native.SPI_SETDESKWALLPAPER,
                    0,
                    originalWallpaperPath,
                    Win32Native.SPIF_UPDATEINIFILE | Win32Native.SPIF_SENDWININICHANGE);
            }
            else
            {
                string current = GetCurrentSystemWallpaperPath();
                if (!string.IsNullOrWhiteSpace(current) && File.Exists(current))
                {
                    Win32Native.SystemParametersInfo(
                        Win32Native.SPI_SETDESKWALLPAPER,
                        0,
                        current,
                        Win32Native.SPIF_SENDWININICHANGE);
                }
            }

            IntPtr progman = Win32Native.FindWindow("Progman", null);
            if (progman != IntPtr.Zero)
            {
                Win32Native.RedrawWindow(
                    progman,
                    IntPtr.Zero,
                    IntPtr.Zero,
                    Win32Native.RDW_INVALIDATE | Win32Native.RDW_ERASE | Win32Native.RDW_ALLCHILDREN | Win32Native.RDW_UPDATENOW);
            }

            Win32Native.SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero);
        }
        catch
        {
            // 恢复逻辑绝不抛出未捕获异常
        }
    }
}
