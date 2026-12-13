using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using AuroraWallpaper.Data;
using AuroraWallpaper.Engine;
using AuroraWallpaper.Models;
using AuroraWallpaper.Services;
using AuroraWallpaper.ViewModels;
using AuroraWallpaper.Views;

namespace AuroraWallpaper;

public partial class App : Application
{
    private Mutex? _singleInstanceMutex;
    private MainViewModel? _mainViewModel;
    private MainWindow? _mainWindow;
    private AppSettings? _settings;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstanceMutex = new Mutex(true, "AuroraWallpaper_SingleInstance_Mutex", out bool createdNew);
        if (!createdNew)
        {
            MessageBox.Show("Aurora Wallpaper（极光壁纸）已在后台运行，请在系统托盘中打开。", "极光壁纸", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        var settingsService = new SettingsService();
        _settings = settingsService.Load();

        // 注册全局崩溃保护，确保异常退出时恢复原始 Windows 桌面
        DispatcherUnhandledException += (_, args) =>
        {
            CrashGuardService.LogAndRestore(args.Exception, _settings?.OriginalWindowsWallpaperPath);
            args.Handled = false;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            CrashGuardService.LogAndRestore(args.ExceptionObject as Exception, _settings?.OriginalWindowsWallpaperPath);
        };
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            CrashGuardService.LogAndRestore(args.Exception, _settings?.OriginalWindowsWallpaperPath);
            args.SetObserved();
        };

        var db = new WallpaperDatabase();
        var thumbService = new ThumbnailService();
        var engine = new WallpaperEngineManager(_settings);
        var scheduler = new RotationSchedulerService(_settings);
        var tray = new TrayService();

        _mainViewModel = new MainViewModel(db, settingsService, thumbService, engine, scheduler, tray, _settings);
        _mainWindow = new MainWindow(_mainViewModel);

        tray.ShowMainWindowRequested += ShowMainWindow;
        tray.ExitApplicationRequested += ExitCleanly;

        bool startMinimized = e.Args.Any(a => a.Equals("--minimized", StringComparison.OrdinalIgnoreCase));
        if (!startMinimized)
        {
            _mainWindow.Show();
        }
        else
        {
            tray.ShowBalloon("Aurora Wallpaper", "极光壁纸已在系统托盘后台运行。");
        }
    }

    private void ShowMainWindow()
    {
        Dispatcher.Invoke(() =>
        {
            if (_mainWindow == null) return;
            _mainWindow.Show();
            if (_mainWindow.WindowState == WindowState.Minimized)
            {
                _mainWindow.WindowState = WindowState.Normal;
            }
            _mainWindow.Activate();
        });
    }

    private void ExitCleanly()
    {
        Dispatcher.Invoke(() =>
        {
            _mainViewModel?.Dispose();
            _mainWindow?.ForceClose();
            Shutdown();
        });
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            _mainViewModel?.Dispose();
            _singleInstanceMutex?.ReleaseMutex();
            _singleInstanceMutex?.Dispose();
        }
        catch { }
        base.OnExit(e);
    }
}
