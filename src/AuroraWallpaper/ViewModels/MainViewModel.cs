using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using AuroraWallpaper.Data;
using AuroraWallpaper.Engine;
using AuroraWallpaper.Models;
using AuroraWallpaper.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using Wpf.Ui.Appearance;

namespace AuroraWallpaper.ViewModels;

public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".gif", ".mp4", ".webm"
    };

    private readonly WallpaperDatabase _db;
    private readonly SettingsService _settingsService;
    private readonly ThumbnailService _thumbnailService;
    private readonly WallpaperEngineManager _engine;
    private readonly RotationSchedulerService _scheduler;
    private readonly TrayService _tray;

    private List<WallpaperItem> _allWallpapers = [];

    public AppSettings Settings { get; }

    public ObservableCollection<WallpaperItem> FilteredWallpapers { get; } = [];
    public ObservableCollection<string> Categories { get; } = [];

    [ObservableProperty] private int _selectedNavIndex; // 0: 壁纸库, 1: 自动轮换, 2: 系统设置, 3: 关于软件
    [ObservableProperty] private WallpaperItem? _selectedWallpaper;
    [ObservableProperty] private WallpaperItem? _currentWallpaper;
    [ObservableProperty] private string _selectedCategory = "全部";
    [ObservableProperty] private bool _onlyFavorites;
    [ObservableProperty] private string _searchQuery = string.Empty;

    [ObservableProperty] private string _playbackStatus = "就绪 · 请选择壁纸并应用";
    [ObservableProperty] private string _countdownText = "轮换已暂停";
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _toastMessage = string.Empty;

    // 轮换绑定属性
    [ObservableProperty] private bool _rotationEnabled;
    [ObservableProperty] private int _rotationIntervalMinutes;
    [ObservableProperty] private int _rotationOrderIndex; // 0: 顺序, 1: 随机
    [ObservableProperty] private bool _allowMixedRotation;

    // 设置绑定属性
    [ObservableProperty] private int _themeIndex; // 0: 深色, 1: 浅色
    [ObservableProperty] private int _displayModeIndex; // 0: 填充, 1: 适应, 2: 拉伸, 3: 居中
    [ObservableProperty] private int _multiMonitorIndex; // 0: 多屏独立, 1: 仅主屏, 2: 跨屏平铺
    [ObservableProperty] private bool _isMuted;
    [ObservableProperty] private int _volume;
    [ObservableProperty] private bool _pauseOnFullscreen;
    [ObservableProperty] private bool _pauseOnBattery;
    [ObservableProperty] private bool _lowResourceMode;
    [ObservableProperty] private bool _startWithWindows;
    [ObservableProperty] private bool _minimizeToTrayOnClose;

    public bool IsMpvDllPresent => File.Exists(Path.Combine(AppContext.BaseDirectory, "libmpv-2.dll"));
    public string MpvEngineStatus => IsMpvDllPresent ? "已集成 libmpv-2.dll（支持 MP4 / WEBM / GIF 硬解）" : "未检测到 libmpv-2.dll（仅静态壁纸可用）";
    public string DataDirectoryPath => _settingsService.AppDataDir;

    public MainViewModel(
        WallpaperDatabase db,
        SettingsService settingsService,
        ThumbnailService thumbnailService,
        WallpaperEngineManager engine,
        RotationSchedulerService scheduler,
        TrayService tray,
        AppSettings settings)
    {
        _db = db;
        _settingsService = settingsService;
        _thumbnailService = thumbnailService;
        _engine = engine;
        _scheduler = scheduler;
        _tray = tray;
        Settings = settings;

        LoadSettingsToProperties();
        RefreshCategories();
        LoadWallpapersFromDatabase();

        _engine.StatusChanged += status =>
            Application.Current?.Dispatcher.Invoke(() =>
            {
                PlaybackStatus = status;
                _tray.UpdateMenuStates(Settings.RotationEnabled, _engine.IsPaused);
            });

        _scheduler.CountdownUpdated += text =>
            Application.Current?.Dispatcher.Invoke(() => CountdownText = text);

        _scheduler.SwitchRequested += next =>
            Application.Current?.Dispatcher.Invoke(() => ApplyWallpaperInternal(next));

        _tray.NextWallpaperRequested += () => Application.Current?.Dispatcher.Invoke(NextWallpaper);
        _tray.ToggleRotationRequested += () => Application.Current?.Dispatcher.Invoke(ToggleRotation);
        _tray.ToggleDynamicPauseRequested += () => Application.Current?.Dispatcher.Invoke(ToggleDynamicPause);

        ApplyTheme(Settings.Theme);
        RestoreLastWallpaperIfAvailable();
    }

    private void LoadSettingsToProperties()
    {
        _rotationEnabled = Settings.RotationEnabled;
        _rotationIntervalMinutes = Settings.RotationIntervalMinutes;
        _rotationOrderIndex = (int)Settings.RotationOrder;
        _allowMixedRotation = Settings.AllowMixedRotation;

        _themeIndex = (int)Settings.Theme;
        _displayModeIndex = (int)Settings.DisplayMode;
        _multiMonitorIndex = (int)Settings.MultiMonitor;
        _isMuted = Settings.IsMuted;
        _volume = Settings.Volume;
        _pauseOnFullscreen = Settings.PauseOnFullscreen;
        _pauseOnBattery = Settings.PauseOnBattery;
        _lowResourceMode = Settings.LowResourceMode;
        _startWithWindows = Settings.StartWithWindows;
        _minimizeToTrayOnClose = Settings.MinimizeToTrayOnClose;
    }

    private void RefreshCategories()
    {
        Categories.Clear();
        Categories.Add("全部");
        foreach (var cat in Settings.Categories.Distinct())
        {
            Categories.Add(cat);
        }
    }

    private void LoadWallpapersFromDatabase()
    {
        _allWallpapers = _db.GetAll();
        _scheduler.UpdatePool(_allWallpapers);
        ApplyFilter();
    }

    private void RestoreLastWallpaperIfAvailable()
    {
        if (Settings.LastWallpaperId is long lastId)
        {
            var found = _allWallpapers.FirstOrDefault(w => w.Id == lastId);
            if (found != null && File.Exists(found.FilePath))
            {
                ApplyWallpaperInternal(found);
            }
        }
    }

    partial void OnSelectedCategoryChanged(string value) => ApplyFilter();
    partial void OnOnlyFavoritesChanged(bool value) => ApplyFilter();
    partial void OnSearchQueryChanged(string value) => ApplyFilter();

    private void ApplyFilter()
    {
        IEnumerable<WallpaperItem> query = _allWallpapers;

        if (!string.IsNullOrWhiteSpace(SelectedCategory) && SelectedCategory != "全部")
        {
            query = query.Where(w => w.Category.Equals(SelectedCategory, StringComparison.OrdinalIgnoreCase));
        }

        if (OnlyFavorites)
        {
            query = query.Where(w => w.IsFavorite);
        }

        if (!string.IsNullOrWhiteSpace(SearchQuery))
        {
            string kw = SearchQuery.Trim();
            query = query.Where(w =>
                w.Title.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                w.Category.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                w.MediaBadge.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        FilteredWallpapers.Clear();
        foreach (var item in query)
        {
            FilteredWallpapers.Add(item);
        }

        if (SelectedWallpaper == null && FilteredWallpapers.Count > 0)
        {
            SelectedWallpaper = FilteredWallpapers[0];
        }
    }

    [RelayCommand]
    private void SelectNav(string indexStr)
    {
        if (int.TryParse(indexStr, out int idx))
        {
            SelectedNavIndex = idx;
        }
    }

    [RelayCommand]
    private async Task AddFilesAsync()
    {
        var dialog = new OpenFileDialog
        {
            Title = "选择壁纸文件（支持 JPG/PNG/WEBP/GIF/MP4/WEBM）",
            Multiselect = true,
            Filter = "所有支持的壁纸|*.jpg;*.jpeg;*.png;*.webp;*.gif;*.mp4;*.webm|静态图片|*.jpg;*.jpeg;*.png;*.webp|动态壁纸|*.gif;*.mp4;*.webm"
        };

        if (dialog.ShowDialog() == true && dialog.FileNames.Length > 0)
        {
            await ImportFilePathsAsync(dialog.FileNames);
        }
    }

    [RelayCommand]
    private async Task AddFolderAsync()
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "选择包含壁纸文件的文件夹（自动扫描子目录）",
            UseDescriptionForTitle = true
        };

        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK && Directory.Exists(dialog.SelectedPath))
        {
            var files = Directory.EnumerateFiles(dialog.SelectedPath, "*.*", SearchOption.AllDirectories)
                .Where(f => SupportedExtensions.Contains(Path.GetExtension(f)))
                .ToArray();

            await ImportFilePathsAsync(files);
        }
    }

    private async Task ImportFilePathsAsync(string[] paths)
    {
        if (paths.Length == 0)
        {
            ToastMessage = "未找到支持的壁纸文件。";
            return;
        }

        IsBusy = true;
        int imported = 0;

        try
        {
            await Task.Run(() =>
            {
                foreach (var filePath in paths)
                {
                    if (!File.Exists(filePath)) continue;
                    string ext = Path.GetExtension(filePath).ToLowerInvariant();
                    if (!SupportedExtensions.Contains(ext)) continue;

                    var mediaType = ext switch
                    {
                        ".mp4" or ".webm" => WallpaperMediaType.Video,
                        ".gif" => WallpaperMediaType.Gif,
                        _ => WallpaperMediaType.Image
                    };

                    var fi = new FileInfo(filePath);
                    var (thumbPath, w, h) = _thumbnailService.GenerateMetadataAndThumbnail(filePath, mediaType);

                    var item = new WallpaperItem
                    {
                        Title = Path.GetFileNameWithoutExtension(filePath),
                        FilePath = filePath,
                        MediaType = mediaType,
                        Category = mediaType == WallpaperMediaType.Video ? "动态精选" : "默认",
                        Width = w,
                        Height = h,
                        FileSizeBytes = fi.Length,
                        ThumbnailPath = thumbPath,
                        AddedAt = DateTime.Now
                    };

                    _db.Upsert(item);
                    imported++;
                }
            });

            LoadWallpapersFromDatabase();
            ToastMessage = $"成功导入 {imported} 张壁纸。";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void ApplySelectedWallpaper()
    {
        if (SelectedWallpaper != null)
        {
            ApplyWallpaperInternal(SelectedWallpaper);
        }
    }

    [RelayCommand]
    private void ApplyWallpaper(WallpaperItem? item)
    {
        if (item != null)
        {
            SelectedWallpaper = item;
            ApplyWallpaperInternal(item);
        }
    }

    private void ApplyWallpaperInternal(WallpaperItem item)
    {
        var (success, message) = _engine.ApplyWallpaper(item);
        ToastMessage = message;

        if (!success) return;

        foreach (var w in _allWallpapers)
        {
            w.IsCurrentlyPlaying = w.Id == item.Id;
        }

        CurrentWallpaper = item;
        Settings.LastWallpaperId = item.Id;
        _settingsService.Save(Settings);
        _scheduler.RecordCurrent(item.Id);
        _tray.UpdateMenuStates(Settings.RotationEnabled, _engine.IsPaused);
    }

    [RelayCommand]
    private void ToggleFavorite(WallpaperItem? item)
    {
        var target = item ?? SelectedWallpaper;
        if (target == null) return;
        target.IsFavorite = !target.IsFavorite;
        _db.UpdateFavorite(target.Id, target.IsFavorite);
        if (OnlyFavorites)
        {
            ApplyFilter();
        }
    }

    [RelayCommand]
    private void UpdateCategoryForSelected(string newCategory)
    {
        if (SelectedWallpaper == null || string.IsNullOrWhiteSpace(newCategory)) return;
        SelectedWallpaper.Category = newCategory;
        _db.UpdateCategory(SelectedWallpaper.Id, newCategory);
        ToastMessage = $"已将「{SelectedWallpaper.Title}」归类到「{newCategory}」";
    }

    [RelayCommand]
    private void DeleteWallpaper(WallpaperItem? item)
    {
        var target = item ?? SelectedWallpaper;
        if (target == null) return;

        _db.Delete(target.Id);
        _allWallpapers.Remove(target);
        _scheduler.UpdatePool(_allWallpapers);

        if (SelectedWallpaper?.Id == target.Id)
        {
            SelectedWallpaper = null;
        }

        ApplyFilter();
        ToastMessage = $"已从壁纸库移除「{target.Title}」（不删除本地原文件）";
    }

    [RelayCommand]
    private void PreviousWallpaper()
    {
        var prev = _scheduler.GetPrevious(CurrentWallpaper);
        if (prev != null) ApplyWallpaperInternal(prev);
    }

    [RelayCommand]
    private void NextWallpaper()
    {
        var next = _scheduler.GetNext(CurrentWallpaper);
        if (next != null) ApplyWallpaperInternal(next);
    }

    [RelayCommand]
    private void SwitchNow() => NextWallpaper();

    [RelayCommand]
    private void ToggleRotation()
    {
        RotationEnabled = !RotationEnabled;
    }

    [RelayCommand]
    private void ToggleDynamicPause()
    {
        _engine.ToggleManualPause();
        _tray.UpdateMenuStates(Settings.RotationEnabled, _engine.IsPaused);
    }

    [RelayCommand]
    private void SetIntervalPreset(string minutesStr)
    {
        if (int.TryParse(minutesStr, out int mins) && mins > 0)
        {
            RotationIntervalMinutes = mins;
            ToastMessage = $"自动轮换间隔已设为 {FormatInterval(mins)}";
        }
    }

    [RelayCommand]
    private void RestoreDesktop()
    {
        _engine.RestoreDesktop();
        foreach (var w in _allWallpapers)
        {
            w.IsCurrentlyPlaying = false;
        }
        CurrentWallpaper = null;
        ToastMessage = "已恢复原始 Windows 桌面壁纸。";
    }

    // 属性变更自动保存配置
    partial void OnRotationEnabledChanged(bool value)
    {
        Settings.RotationEnabled = value;
        _settingsService.Save(Settings);
        _scheduler.UpdateSettings(Settings);
        _tray.UpdateMenuStates(Settings.RotationEnabled, _engine.IsPaused);
    }

    partial void OnRotationIntervalMinutesChanged(int value)
    {
        int clamped = Math.Clamp(value, 1, 10080);
        Settings.RotationIntervalMinutes = clamped;
        _settingsService.Save(Settings);
        _scheduler.UpdateSettings(Settings);
    }

    partial void OnRotationOrderIndexChanged(int value)
    {
        Settings.RotationOrder = (RotationOrderMode)value;
        _settingsService.Save(Settings);
        _scheduler.UpdateSettings(Settings);
    }

    partial void OnAllowMixedRotationChanged(bool value)
    {
        Settings.AllowMixedRotation = value;
        _settingsService.Save(Settings);
        _scheduler.UpdateSettings(Settings);
    }

    partial void OnThemeIndexChanged(int value)
    {
        Settings.Theme = (ThemePreference)value;
        _settingsService.Save(Settings);
        ApplyTheme(Settings.Theme);
    }

    partial void OnDisplayModeIndexChanged(int value)
    {
        Settings.DisplayMode = (WallpaperDisplayMode)value;
        _settingsService.Save(Settings);
        _engine.UpdateSettings(Settings);
    }

    partial void OnMultiMonitorIndexChanged(int value)
    {
        Settings.MultiMonitor = (MultiMonitorMode)value;
        _settingsService.Save(Settings);
        _engine.UpdateSettings(Settings, rebuildHosts: true);
    }

    partial void OnIsMutedChanged(bool value)
    {
        Settings.IsMuted = value;
        _settingsService.Save(Settings);
        _engine.UpdateSettings(Settings);
    }

    partial void OnVolumeChanged(int value)
    {
        Settings.Volume = Math.Clamp(value, 0, 100);
        _settingsService.Save(Settings);
        _engine.UpdateSettings(Settings);
    }

    partial void OnPauseOnFullscreenChanged(bool value)
    {
        Settings.PauseOnFullscreen = value;
        _settingsService.Save(Settings);
        _engine.UpdateSettings(Settings);
    }

    partial void OnPauseOnBatteryChanged(bool value)
    {
        Settings.PauseOnBattery = value;
        _settingsService.Save(Settings);
        _engine.UpdateSettings(Settings);
    }

    partial void OnLowResourceModeChanged(bool value)
    {
        Settings.LowResourceMode = value;
        _settingsService.Save(Settings);
        _engine.UpdateSettings(Settings, rebuildHosts: true);
    }

    partial void OnStartWithWindowsChanged(bool value)
    {
        Settings.StartWithWindows = value;
        _settingsService.Save(Settings);
        StartupService.SetStartupEnabled(value);
    }

    partial void OnMinimizeToTrayOnCloseChanged(bool value)
    {
        Settings.MinimizeToTrayOnClose = value;
        _settingsService.Save(Settings);
    }

    private static void ApplyTheme(ThemePreference pref)
    {
        ApplicationThemeManager.Apply(
            pref == ThemePreference.Light ? ApplicationTheme.Light : ApplicationTheme.Dark);
    }

    private static string FormatInterval(int mins) => mins switch
    {
        < 60 => $"{mins} 分钟",
        _ when mins % 60 == 0 => $"{mins / 60} 小时",
        _ => $"{mins} 分钟"
    };

    public void Dispose()
    {
        _scheduler.Dispose();
        _engine.Dispose();
        _tray.Dispose();
    }
}
