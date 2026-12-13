using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using AuroraWallpaper.Models;

namespace AuroraWallpaper.Services;

/// <summary>
/// 生成壁纸卡片缩略图：静态图/GIF 使用 WPF WIC 解码，MP4/WEBM 使用 Windows Shell 原生缩略图提取。
/// </summary>
public sealed class ThumbnailService
{
    private readonly string _thumbDir;

    public ThumbnailService()
    {
        _thumbDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AuroraWallpaper",
            "thumbnails");
        Directory.CreateDirectory(_thumbDir);
    }

    public (string ThumbnailPath, int Width, int Height) GenerateMetadataAndThumbnail(string filePath, WallpaperMediaType mediaType)
    {
        string safeKey = Math.Abs(filePath.ToLowerInvariant().GetHashCode()).ToString("X8");
        string outPath = Path.Combine(_thumbDir, $"thumb_{safeKey}.jpg");

        int width = 0;
        int height = 0;

        try
        {
            if (mediaType is WallpaperMediaType.Image or WallpaperMediaType.Gif)
            {
                using var fs = File.OpenRead(filePath);
                var decoder = BitmapDecoder.Create(fs, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
                if (decoder.Frames.Count > 0)
                {
                    width = decoder.Frames[0].PixelWidth;
                    height = decoder.Frames[0].PixelHeight;
                }

                if (!File.Exists(outPath))
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.UriSource = new Uri(filePath, UriKind.Absolute);
                    bmp.DecodePixelWidth = 420;
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.EndInit();
                    bmp.Freeze();

                    SaveBitmapSourceAsJpg(bmp, outPath);
                }

                return (File.Exists(outPath) ? outPath : filePath, width, height);
            }

            // 视频文件通过 Windows Shell 提取原生缩略图
            if (!File.Exists(outPath))
            {
                var shellThumb = ExtractShellThumbnail(filePath, 420, 236);
                if (shellThumb != null)
                {
                    SaveBitmapSourceAsJpg(shellThumb, outPath);
                }
            }
        }
        catch
        {
            // 缩略图失败不影响壁纸导入与播放
        }

        return (File.Exists(outPath) ? outPath : string.Empty, width, height);
    }

    private static void SaveBitmapSourceAsJpg(BitmapSource source, string outPath)
    {
        var encoder = new JpegBitmapEncoder { QualityLevel = 84 };
        encoder.Frames.Add(BitmapFrame.Create(source));
        using var outStream = File.Create(outPath);
        encoder.Save(outStream);
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
    private static extern int SHCreateItemFromParsingName(
        [MarshalAs(UnmanagedType.LPWStr)] string pszPath,
        IntPtr pbc,
        [MarshalAs(UnmanagedType.LPStruct)] Guid riid,
        out IShellItemImageFactory ppv);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(IntPtr hObject);

    [ComImport]
    [Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory
    {
        [PreserveSig]
        int GetImage(SIZE size, int flags, out IntPtr phbm);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SIZE
    {
        public int cx;
        public int cy;
    }

    private static BitmapSource? ExtractShellThumbnail(string filePath, int width, int height)
    {
        Guid factoryGuid = new("bcc18b79-ba16-442f-80c4-8a59c30c463b");
        int hr = SHCreateItemFromParsingName(filePath, IntPtr.Zero, factoryGuid, out var factory);
        if (hr != 0 || factory == null) return null;

        try
        {
            int hrImg = factory.GetImage(new SIZE { cx = width, cy = height }, 0x04, out IntPtr hBitmap);
            if (hrImg != 0 || hBitmap == IntPtr.Zero) return null;

            try
            {
                var source = Imaging.CreateBitmapSourceFromHBitmap(
                    hBitmap,
                    IntPtr.Zero,
                    Int32Rect.Empty,
                    BitmapSizeOptions.FromEmptyOptions());
                source.Freeze();
                return source;
            }
            finally
            {
                DeleteObject(hBitmap);
            }
        }
        finally
        {
            Marshal.ReleaseComObject(factory);
        }
    }
}
