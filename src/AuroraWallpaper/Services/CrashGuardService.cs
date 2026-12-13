using System;
using System.IO;
using AuroraWallpaper.Native;

namespace AuroraWallpaper.Services;

/// <summary>
/// 崩溃保护服务：捕获未处理异常并立即恢复原始 Windows 桌面，防止桌面异常。
/// </summary>
public static class CrashGuardService
{
    public static void LogAndRestore(Exception? ex, string? originalWallpaperPath)
    {
        try
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AuroraWallpaper");
            Directory.CreateDirectory(dir);
            string logPath = Path.Combine(dir, "crash.log");
            string entry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}{Environment.NewLine}{new string('-', 60)}{Environment.NewLine}";
            File.AppendAllText(logPath, entry);
        }
        catch { }

        DesktopWorkerW.RestoreOriginalDesktop(originalWallpaperPath);
    }
}
