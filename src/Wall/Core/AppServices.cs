using Wall.Core.Providers;
using Wall.Core.Services;

namespace Wall.Core;

public sealed class AppServices : IDisposable
{
    public LogService Log { get; }
    public SettingsService Settings { get; }
    public LibraryStore Library { get; }
    public HttpGateway Http { get; }
    public CacheService Cache { get; }
    public DownloadService Downloads { get; }
    public MonitorService Monitors { get; }
    public ImageComposer Composer { get; }
    public TransitionService Transitions { get; }
    public WallpaperEngine Engine { get; }
    public ProviderRegistry Providers { get; }
    public SchedulerService Scheduler { get; }
    public StartupService Startup { get; }
    public ProcessUsageService Usage { get; }

    public AppServices()
    {
        AppPaths.EnsureCreated();
        Log = new LogService();
        Settings = new SettingsService(Log);
        Library = new LibraryStore(Log);
        Http = new HttpGateway(Log);
        Cache = new CacheService(Http, Settings, Library, Log);
        Downloads = new DownloadService(Cache, Library, Settings, Log);
        Monitors = new MonitorService();
        Composer = new ImageComposer();
        Transitions = new TransitionService();
        Engine = new WallpaperEngine(Monitors, Composer, Transitions, Settings, Cache, Downloads, Library, Log);
        Providers = new ProviderRegistry(
        [
            new WallhavenProvider(Http, Settings),
            new WikimediaProvider(Http, Settings),
            new NasaProvider(Http, Settings),
            new PicsumProvider(Settings),
            new LocalFolderProvider(Settings)
        ], Library, Log, Http);
        Scheduler = new SchedulerService(Settings, Providers, Engine, Library, Log);
        Startup = new StartupService();
        Usage = new ProcessUsageService();
    }

    public void Dispose()
    {
        Scheduler.Dispose();
        Library.Dispose();
        Http.Dispose();
    }
}
