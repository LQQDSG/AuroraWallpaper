using System;
using System.IO;
using System.Text.Json;
using AuroraWallpaper.Models;
using AuroraWallpaper.Native;

namespace AuroraWallpaper.Services;

public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public string AppDataDir { get; }
    public string SettingsPath { get; }

    public SettingsService()
    {
        AppDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AuroraWallpaper");
        Directory.CreateDirectory(AppDataDir);
        SettingsPath = Path.Combine(AppDataDir, "settings.json");
    }

    public AppSettings Load()
    {
        AppSettings settings;
        try
        {
            if (File.Exists(SettingsPath))
            {
                string json = File.ReadAllText(SettingsPath);
                settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
            }
            else
            {
                settings = new AppSettings();
            }
        }
        catch
        {
            settings = new AppSettings();
        }

        // 首次启动记录用户原始 Windows 壁纸，便于退出与崩溃恢复
        if (string.IsNullOrWhiteSpace(settings.OriginalWindowsWallpaperPath))
        {
            string sysPath = DesktopWorkerW.GetCurrentSystemWallpaperPath();
            if (!string.IsNullOrWhiteSpace(sysPath))
            {
                settings.OriginalWindowsWallpaperPath = sysPath;
                Save(settings);
            }
        }

        return settings;
    }

    public void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(AppDataDir);
            string json = JsonSerializer.Serialize(settings, JsonOptions);
            File.WriteAllText(SettingsPath, json);
        }
        catch
        {
            // 避免磁盘瞬时锁导致崩溃
        }
    }
}
