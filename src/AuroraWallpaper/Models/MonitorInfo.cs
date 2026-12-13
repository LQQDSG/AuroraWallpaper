namespace AuroraWallpaper.Models;

public sealed class MonitorInfo
{
    public string DeviceName { get; init; } = string.Empty;
    public int Left { get; init; }
    public int Top { get; init; }
    public int Width { get; init; }
    public int Height { get; init; }
    public bool IsPrimary { get; init; }
}
