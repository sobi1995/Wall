using Wall.Core.Models;
using Wall.Core.Providers;
using Wall.Ui;

namespace Wall.Core.Services;

public sealed class SchedulerService : IDisposable
{
    private readonly SettingsService _settings;
    private readonly ProviderRegistry _providers;
    private readonly WallpaperEngine _engine;
    private readonly LibraryStore _library;
    private readonly LogService _log;
    private readonly System.Timers.Timer _timer;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private CancellationTokenSource? _cts;

    private string _statusKey = "Ready";
    private string? _statusRaw;

    public DateTimeOffset? NextChangeAt { get; private set; }
    public bool IsBusy { get; private set; }
    public string Status => _statusRaw ?? Loc.Translate(_statusKey);

    public event EventHandler? Tick;

    public SchedulerService(
        SettingsService settings,
        ProviderRegistry providers,
        WallpaperEngine engine,
        LibraryStore library,
        LogService log)
    {
        _settings = settings;
        _providers = providers;
        _engine = engine;
        _library = library;
        _log = log;
        _timer = new System.Timers.Timer(1000) { AutoReset = true };
        _timer.Elapsed += (_, _) => OnTick();
    }

    public void Start()
    {
        _cts = new CancellationTokenSource();
        _timer.Start();
        RecalculateNext();
        _log.Info("Scheduler started");
    }

    public void Stop()
    {
        _timer.Stop();
        _cts?.Cancel();
    }

    public void RecalculateNext()
    {
        var interval = IntervalMap.ToTimeSpan(_settings.Current.Interval);
        if (!_settings.Current.AutoChangeEnabled || interval is null)
        {
            NextChangeAt = null;
            SetStatus("StatusPaused");
            Tick?.Invoke(this, EventArgs.Empty);
            return;
        }

        NextChangeAt = DateTimeOffset.Now.Add(interval.Value);
        SetStatus("StatusScheduled");
        Tick?.Invoke(this, EventArgs.Empty);
    }

    public void RefreshLanguage() => Tick?.Invoke(this, EventArgs.Empty);

    public async Task NextAsync()
    {
        await ChangeAsync(previous: false).ConfigureAwait(true);
        RecalculateNext();
    }

    public async Task PreviousAsync()
    {
        var previous = _library.GetPreviousHistory(_engine.Current?.Id ?? _settings.Current.CurrentWallpaperId);
        if (previous is null)
        {
            SetStatus("StatusNoPrevious");
            Tick?.Invoke(this, EventArgs.Empty);
            return;
        }

        await ApplySafeAsync(previous).ConfigureAwait(true);
        RecalculateNext();
    }

    public async Task RandomAsync()
    {
        await ChangeAsync(previous: false).ConfigureAwait(true);
        RecalculateNext();
    }

    private void OnTick()
    {
        Tick?.Invoke(this, EventArgs.Empty);
        if (NextChangeAt is null || DateTimeOffset.Now < NextChangeAt)
            return;
        if (!IsWithinActiveHours())
        {
            NextChangeAt = DateTimeOffset.Now.AddMinutes(1);
            return;
        }

        _ = NextAsync();
    }

    private async Task ChangeAsync(bool previous)
    {
        if (!await _gate.WaitAsync(0).ConfigureAwait(true))
            return;

        IsBusy = true;
        SetStatus("StatusFetching");
        Tick?.Invoke(this, EventArgs.Empty);
        try
        {
            var settings = _settings.Current;
            var query = new SearchQuery
            {
                CategoryIds = settings.SelectedCategoryIds,
                MinWidth = settings.MinWidth,
                MinHeight = settings.MinHeight,
                AspectRatio = settings.AspectRatioFilter == "auto" ? null : settings.AspectRatioFilter,
                Random = true
            };

            var seen = _library.GetAppliedWallpaperIds();
            foreach (var id in settings.RecentWallpaperIds)
                seen.Add(id);

            var item = await _providers.GetRandomAsync(query, seen, _cts?.Token ?? CancellationToken.None)
                .ConfigureAwait(true);
            if (item is null)
            {
                SetStatus("NoImages");
                _log.Warn("Scheduler found no wallpaper");
                return;
            }

            await ApplySafeAsync(item).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            if (ex is WallpaperServiceException wse)
                SetStatusRaw(wse.Message);
            else
                SetStatus("StatusFailed");
            _log.Error("Scheduled change failed", ex);
        }
        finally
        {
            IsBusy = false;
            Tick?.Invoke(this, EventArgs.Empty);
            _gate.Release();
        }
    }

    private async Task ApplySafeAsync(WallpaperItem item)
    {
        SetStatus("StatusApplying");
        Tick?.Invoke(this, EventArgs.Empty);
        await _engine.ApplyAsync(item, null, _cts?.Token ?? CancellationToken.None).ConfigureAwait(true);
        SetStatus("StatusUpdated");
    }

    private void SetStatus(string key)
    {
        _statusKey = key;
        _statusRaw = null;
    }

    private void SetStatusRaw(string text)
    {
        _statusRaw = text;
    }

    private bool IsWithinActiveHours()
    {
        var from = _settings.Current.ActiveFrom;
        var to = _settings.Current.ActiveTo;
        if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to))
            return true;
        if (!TimeSpan.TryParse(from, out var start) || !TimeSpan.TryParse(to, out var end))
            return true;

        var now = DateTime.Now.TimeOfDay;
        return start <= end ? now >= start && now <= end : now >= start || now <= end;
    }

    public void Dispose()
    {
        Stop();
        _timer.Dispose();
        _cts?.Dispose();
        _gate.Dispose();
    }
}
