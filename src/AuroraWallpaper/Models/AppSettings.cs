using System.Collections.Generic;

namespace AuroraWallpaper.Models;

public enum ThemePreference
{
    Dark = 0,
    Light = 1
}

public enum WallpaperDisplayMode
{
    Fill = 0,
    Fit = 1,
    Stretch = 2,
    Center = 3
}

public enum MultiMonitorMode
{
    PerMonitor = 0,
    PrimaryOnly = 1,
    SpanAll = 2
}

public enum RotationOrderMode
{
    Sequential = 0,
    Random = 1
}

public class AppSettings
{
    public ThemePreference Theme { get; set; } = ThemePreference.Dark;
    public WallpaperDisplayMode DisplayMode { get; set; } = WallpaperDisplayMode.Fill;
    public MultiMonitorMode MultiMonitor { get; set; } = MultiMonitorMode.PerMonitor;

    public bool IsMuted { get; set; } = true;
    public int Volume { get; set; } = 0;

    public bool RotationEnabled { get; set; } = false;
    public int RotationIntervalMinutes { get; set; } = 30;
    public RotationOrderMode RotationOrder { get; set; } = RotationOrderMode.Sequential;
    public bool AllowMixedRotation { get; set; } = true;

    public bool PauseOnFullscreen { get; set; } = true;
    public bool PauseOnBattery { get; set; } = true;
    public bool LowResourceMode { get; set; } = true;

    public bool StartWithWindows { get; set; } = false;
    public bool MinimizeToTrayOnClose { get; set; } = true;

    public long? LastWallpaperId { get; set; }
    public string? OriginalWindowsWallpaperPath { get; set; }
    public List<string> Categories { get; set; } = ["默认", "风景", "赛博", "动漫", "极简", "动态精选"];
}
