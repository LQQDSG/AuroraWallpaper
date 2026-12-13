using System;
using System.IO;
using System.Windows.Media.Imaging;
using AuroraWallpaper.Models;
using AuroraWallpaper.Native;
using Microsoft.Win32;

namespace AuroraWallpaper.Engine;

/// <summary>
/// 静态壁纸设置器：零 GPU/内存常驻占用，自动将 WEBP 转码为 PNG 缓存后交由 Windows 桌面绘制。
/// </summary>
public sealed class StaticWallpaperService
{
    private readonly string _cacheDir;

    public StaticWallpaperService()
    {
        _cacheDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AuroraWallpaper",
            "static_cache");
        Directory.CreateDirectory(_cacheDir);
    }

    public void ApplyStaticWallpaper(string filePath, WallpaperDisplayMode displayMode)
    {
        if (!File.Exists(filePath)) return;

        string targetPath = filePath;
        string ext = Path.GetExtension(filePath).ToLowerInvariant();
        if (ext == ".webp")
        {
            targetPath = ConvertToPngCache(filePath);
        }

        ApplyRegistryStyle(displayMode);

        Win32Native.SystemParametersInfo(
            Win32Native.SPI_SETDESKWALLPAPER,
            0,
            targetPath,
            Win32Native.SPIF_UPDATEINIFILE | Win32Native.SPIF_SENDWININICHANGE);
    }

    private string ConvertToPngCache(string sourcePath)
    {
        string hash = Math.Abs(sourcePath.GetHashCode()).ToString("X8");
        string outPath = Path.Combine(_cacheDir, $"webp_{hash}.png");

        using var stream = File.OpenRead(sourcePath);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(decoder.Frames[0]));
        using var outStream = File.Create(outPath);
        encoder.Save(outStream);
        return outPath;
    }

    private static void ApplyRegistryStyle(WallpaperDisplayMode mode)
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop", writable: true);
        if (key == null) return;

        // Windows 桌面壁纸样式: 10=填充, 6=适应, 2=拉伸, 0=居中
        string style = mode switch
        {
            WallpaperDisplayMode.Fill => "10",
            WallpaperDisplayMode.Fit => "6",
            WallpaperDisplayMode.Stretch => "2",
            WallpaperDisplayMode.Center => "0",
            _ => "10"
        };

        key.SetValue("WallpaperStyle", style);
        key.SetValue("TileWallpaper", "0");
    }
}
