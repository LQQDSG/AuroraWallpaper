using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using AuroraWallpaper.Models;

namespace AuroraWallpaper.Native;

public static class ScreenHelper
{
    private const uint MONITORINFOF_PRIMARY = 0x00000001;

    public static List<MonitorInfo> GetMonitors()
    {
        var monitors = new List<MonitorInfo>();

        Win32Native.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr hMonitor, IntPtr _, ref Win32Native.RECT _, IntPtr _) =>
        {
            var info = new Win32Native.MONITORINFOEX
            {
                cbSize = Marshal.SizeOf<Win32Native.MONITORINFOEX>()
            };

            if (Win32Native.GetMonitorInfo(hMonitor, ref info))
            {
                monitors.Add(new MonitorInfo
                {
                    DeviceName = info.szDevice,
                    Left = info.rcMonitor.Left,
                    Top = info.rcMonitor.Top,
                    Width = info.rcMonitor.Width,
                    Height = info.rcMonitor.Height,
                    IsPrimary = (info.dwFlags & MONITORINFOF_PRIMARY) != 0
                });
            }
            return true;
        }, IntPtr.Zero);

        if (monitors.Count == 0)
        {
            monitors.Add(new MonitorInfo
            {
                DeviceName = "PRIMARY",
                Left = 0,
                Top = 0,
                Width = 1920,
                Height = 1080,
                IsPrimary = true
            });
        }

        return monitors;
    }

    public static MonitorInfo GetVirtualScreenBounds()
    {
        return new MonitorInfo
        {
            DeviceName = "VIRTUAL_ALL",
            Left = Win32Native.GetSystemMetrics(Win32Native.SM_XVIRTUALSCREEN),
            Top = Win32Native.GetSystemMetrics(Win32Native.SM_YVIRTUALSCREEN),
            Width = Win32Native.GetSystemMetrics(Win32Native.SM_CXVIRTUALSCREEN),
            Height = Win32Native.GetSystemMetrics(Win32Native.SM_CYVIRTUALSCREEN),
            IsPrimary = true
        };
    }
}
