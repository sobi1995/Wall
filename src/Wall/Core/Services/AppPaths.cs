namespace Wall.Core.Services;

public static class AppPaths
{
    public static string Root { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Wall");

    public static string SettingsFile => Path.Combine(Root, "settings.json");
    public static string DatabaseFile => Path.Combine(Root, "wall.db");
    public static string LogFolder => Path.Combine(Root, "logs");
    public static string CacheFolder => Path.Combine(Root, "cache");
    public static string ThumbFolder => Path.Combine(Root, "thumbs");
    public static string PreparedFolder => Path.Combine(Root, "prepared");
    public static string DefaultDownloadFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Wall");

    public static void EnsureCreated()
    {
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(LogFolder);
        Directory.CreateDirectory(CacheFolder);
        Directory.CreateDirectory(ThumbFolder);
        Directory.CreateDirectory(PreparedFolder);
    }
}
