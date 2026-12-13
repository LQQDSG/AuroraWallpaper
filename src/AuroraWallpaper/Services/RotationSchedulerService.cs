using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Threading;
using AuroraWallpaper.Models;

namespace AuroraWallpaper.Services;

/// <summary>
/// 自动轮换调度器：支持 1m~24h 预设与自定义间隔、顺序/随机、静动混合、上一张/下一张/立即切换及实时倒计时。
/// </summary>
public sealed class RotationSchedulerService : IDisposable
{
    private readonly DispatcherTimer _timer;
    private readonly Random _random = new();
    private readonly List<long> _history = [];
    private int _historyIndex = -1;
    private DateTime _nextSwitchUtc;

    private AppSettings _settings;
    private IReadOnlyList<WallpaperItem> _pool = [];

    public bool IsEnabled => _settings.RotationEnabled;
    public TimeSpan RemainingTime => IsEnabled ? MaxZero(_nextSwitchUtc - DateTime.UtcNow) : TimeSpan.Zero;

    public event Action<WallpaperItem>? SwitchRequested;
    public event Action<string>? CountdownUpdated;

    public RotationSchedulerService(AppSettings settings)
    {
        _settings = settings;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += OnTick;
        ResetTimer();
        _timer.Start();
    }

    public void UpdatePool(IReadOnlyList<WallpaperItem> allWallpapers)
    {
        _pool = allWallpapers;
    }

    public void UpdateSettings(AppSettings settings)
    {
        bool intervalChanged = _settings.RotationIntervalMinutes != settings.RotationIntervalMinutes;
        bool enabledChanged = _settings.RotationEnabled != settings.RotationEnabled;
        _settings = settings;
        if (intervalChanged || enabledChanged)
        {
            ResetTimer();
        }
        PublishCountdown();
    }

    public void RecordCurrent(long wallpaperId)
    {
        if (_historyIndex >= 0 && _historyIndex < _history.Count && _history[_historyIndex] == wallpaperId)
        {
            ResetTimer();
            return;
        }

        if (_historyIndex < _history.Count - 1)
        {
            _history.RemoveRange(_historyIndex + 1, _history.Count - _historyIndex - 1);
        }

        _history.Add(wallpaperId);
        if (_history.Count > 200)
        {
            _history.RemoveAt(0);
        }
        _historyIndex = _history.Count - 1;
        ResetTimer();
    }

    public WallpaperItem? GetPrevious(WallpaperItem? current)
    {
        var eligible = GetEligiblePool();
        if (eligible.Count == 0) return null;

        if (_historyIndex > 0)
        {
            _historyIndex--;
            long targetId = _history[_historyIndex];
            var found = eligible.FirstOrDefault(w => w.Id == targetId);
            if (found != null)
            {
                ResetTimer();
                return found;
            }
        }

        if (current == null) return eligible[^1];
        int idx = eligible.FindIndex(w => w.Id == current.Id);
        int prevIdx = idx <= 0 ? eligible.Count - 1 : idx - 1;
        ResetTimer();
        return eligible[prevIdx];
    }

    public WallpaperItem? GetNext(WallpaperItem? current)
    {
        var eligible = GetEligiblePool();
        if (eligible.Count == 0) return null;
        if (eligible.Count == 1)
        {
            ResetTimer();
            return eligible[0];
        }

        if (_historyIndex >= 0 && _historyIndex < _history.Count - 1)
        {
            _historyIndex++;
            long targetId = _history[_historyIndex];
            var found = eligible.FirstOrDefault(w => w.Id == targetId);
            if (found != null)
            {
                ResetTimer();
                return found;
            }
        }

        WallpaperItem next;
        if (_settings.RotationOrder == RotationOrderMode.Random)
        {
            var candidates = current == null
                ? eligible
                : eligible.Where(w => w.Id != current.Id).ToList();
            next = candidates[_random.Next(candidates.Count)];
        }
        else
        {
            int idx = current == null ? -1 : eligible.FindIndex(w => w.Id == current.Id);
            next = eligible[(idx + 1) % eligible.Count];
        }

        RecordCurrent(next.Id);
        return next;
    }

    public void ResetTimer()
    {
        int mins = Math.Clamp(_settings.RotationIntervalMinutes, 1, 10080);
        _nextSwitchUtc = DateTime.UtcNow.AddMinutes(mins);
        PublishCountdown();
    }

    private List<WallpaperItem> GetEligiblePool()
    {
        if (_settings.AllowMixedRotation)
        {
            return _pool.ToList();
        }
        return _pool.Where(w => !w.IsDynamic).ToList();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (!_settings.RotationEnabled)
        {
            CountdownUpdated?.Invoke("轮换已暂停");
            return;
        }

        if (DateTime.UtcNow >= _nextSwitchUtc)
        {
            var eligible = GetEligiblePool();
            if (eligible.Count > 0)
            {
                WallpaperItem? current = _historyIndex >= 0 && _historyIndex < _history.Count
                    ? eligible.FirstOrDefault(w => w.Id == _history[_historyIndex])
                    : null;
                var next = GetNext(current);
                if (next != null)
                {
                    SwitchRequested?.Invoke(next);
                }
            }
            ResetTimer();
        }

        PublishCountdown();
    }

    private void PublishCountdown()
    {
        if (!_settings.RotationEnabled)
        {
            CountdownUpdated?.Invoke("轮换已暂停");
            return;
        }

        var rem = RemainingTime;
        string text = rem.TotalHours >= 1
            ? $"下次切换：{(int)rem.TotalHours:D2}:{rem.Minutes:D2}:{rem.Seconds:D2}"
            : $"下次切换：{rem.Minutes:D2}:{rem.Seconds:D2}";
        CountdownUpdated?.Invoke(text);
    }

    private static TimeSpan MaxZero(TimeSpan ts) => ts < TimeSpan.Zero ? TimeSpan.Zero : ts;

    public void Dispose()
    {
        _timer.Stop();
    }
}
