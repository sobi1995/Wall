namespace Wall.Core.Models;

public enum FitMode
{
    Fill,
    Fit,
    Stretch,
    Center,
    Span
}

public enum MonitorLayoutMode
{
    SameOnAll,
    Independent,
    Span
}

public enum ChangeInterval
{
    Manual,
    OneMinute,
    FiveMinutes,
    FifteenMinutes,
    ThirtyMinutes,
    OneHour,
    ThreeHours,
    SixHours,
    TwelveHours,
    TwentyFourHours
}

public enum AppTheme
{
    Dark,
    Light,
    System
}

public enum AnimationKind
{
    None,
    Fade,
    Crossfade
}

public enum GallerySource
{
    Online,
    Favorites,
    History,
    Downloads,
    Collection
}

public static class IntervalMap
{
    public static TimeSpan? ToTimeSpan(ChangeInterval interval) => interval switch
    {
        ChangeInterval.OneMinute => TimeSpan.FromMinutes(1),
        ChangeInterval.FiveMinutes => TimeSpan.FromMinutes(5),
        ChangeInterval.FifteenMinutes => TimeSpan.FromMinutes(15),
        ChangeInterval.ThirtyMinutes => TimeSpan.FromMinutes(30),
        ChangeInterval.OneHour => TimeSpan.FromHours(1),
        ChangeInterval.ThreeHours => TimeSpan.FromHours(3),
        ChangeInterval.SixHours => TimeSpan.FromHours(6),
        ChangeInterval.TwelveHours => TimeSpan.FromHours(12),
        ChangeInterval.TwentyFourHours => TimeSpan.FromHours(24),
        _ => null
    };
}
