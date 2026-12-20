namespace Wall.Core.Models;

public sealed class AppSettings
{
    public List<string> SelectedCategoryIds { get; set; } = ["nature", "mountains", "space"];
    public ChangeInterval Interval { get; set; } = ChangeInterval.ThirtyMinutes;
    public bool AutoChangeEnabled { get; set; } = true;
    public string? ActiveFrom { get; set; }
    public string? ActiveTo { get; set; }
    public bool DownloadWhenApplied { get; set; }
    public string DownloadFolder { get; set; } = "";
    public bool AnimationsEnabled { get; set; } = true;
    public AnimationKind Animation { get; set; } = AnimationKind.Crossfade;
    public int AnimationDurationMs { get; set; } = 450;
    public FitMode DefaultFitMode { get; set; } = FitMode.Fill;
    public MonitorLayoutMode MonitorLayout { get; set; } = MonitorLayoutMode.SameOnAll;
    public Dictionary<string, FitMode> MonitorFitModes { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> MonitorWallpaperIds { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public bool StartWithWindows { get; set; }
    public bool CloseToTray { get; set; } = true;
    public bool StartMinimized { get; set; }
    public AppTheme Theme { get; set; } = AppTheme.Dark;
    public int MinWidth { get; set; } = 1920;
    public int MinHeight { get; set; } = 1080;
    public string AspectRatioFilter { get; set; } = "auto";
    public int DailyBandwidthLimitMb { get; set; }
    public int CacheMaxMb { get; set; } = 1024;
    public bool WallhavenEnabled { get; set; } = true;
    public bool NasaEnabled { get; set; } = true;
    public bool WikimediaEnabled { get; set; } = true;
    public bool PicsumEnabled { get; set; } = true;
    public bool LocalFolderEnabled { get; set; }
    public string LocalFolder { get; set; } = "";
    public string WallhavenApiKeyProtected { get; set; } = "";
    public string Language { get; set; } = "fa";
    public string? CurrentWallpaperId { get; set; }
    public List<string> RecentWallpaperIds { get; set; } = [];
    public int RecentMemory { get; set; } = 40;
}
