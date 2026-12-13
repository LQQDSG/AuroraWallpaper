using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AuroraWallpaper.Models;

public enum WallpaperMediaType
{
    Image = 0,
    Gif = 1,
    Video = 2
}

public partial class WallpaperItem : ObservableObject
{
    public long Id { get; set; }

    [ObservableProperty]
    private string _title = string.Empty;

    public string FilePath { get; set; } = string.Empty;

    public WallpaperMediaType MediaType { get; set; }

    [ObservableProperty]
    private string _category = "默认";

    [ObservableProperty]
    private bool _isFavorite;

    public int Width { get; set; }
    public int Height { get; set; }
    public long FileSizeBytes { get; set; }

    [ObservableProperty]
    private string _thumbnailPath = string.Empty;

    public DateTime AddedAt { get; set; } = DateTime.Now;

    [ObservableProperty]
    private bool _isCurrentlyPlaying;

    public bool IsDynamic => MediaType is WallpaperMediaType.Gif or WallpaperMediaType.Video;

    public string MediaBadge => MediaType switch
    {
        WallpaperMediaType.Video => "视频",
        WallpaperMediaType.Gif => "GIF",
        _ => "静态"
    };

    public string ResolutionText => (Width > 0 && Height > 0) ? $"{Width} × {Height}" : "自动适配";

    public string FileSizeText
    {
        get
        {
            if (FileSizeBytes <= 0) return "-";
            string[] units = ["B", "KB", "MB", "GB"];
            double val = FileSizeBytes;
            int idx = 0;
            while (val >= 1024 && idx < units.Length - 1)
            {
                val /= 1024;
                idx++;
            }
            return $"{val:0.##} {units[idx]}";
        }
    }
}
