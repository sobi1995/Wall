using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using Wall.Core;
using Wall.Ui;
using Wall.ViewModels;

namespace Wall;

public partial class App : System.Windows.Application
{
    private Mutex? _mutex;
    private bool _ownsMutex;
    private EventWaitHandle? _showEvent;
    private CancellationTokenSource? _showWatch;
    private AppServices? _services;
    private MainViewModel? _viewModel;
    private MainWindow? _window;

    protected override async void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += OnUnhandled;

        _mutex = new Mutex(false, @"Local\WallDesktopSingleton");
        try
        {
            _ownsMutex = _mutex.WaitOne(0);
        }
        catch (AbandonedMutexException)
        {
            _ownsMutex = true;
        }

        if (!_ownsMutex)
        {
            SignalExistingInstance();
            if (Debugger.IsAttached)
            {
                Loc.Current.Language = "fa";
                System.Windows.MessageBox.Show(Loc.Translate("AlreadyRunning"), "Wall");
            }

            _mutex.Dispose();
            _mutex = null;
            Shutdown();
            return;
        }

        try
        {
            base.OnStartup(e);
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            _services = new AppServices();
            Loc.Current.Language = _services.Settings.Current.Language;
            FontManager.Apply(Loc.Current.IsFa);
            ThemeManager.Apply(_services.Settings.Current.Theme);
            _viewModel = new MainViewModel(_services);
            _window = new MainWindow(_services, _viewModel);
            MainWindow = _window;
            FontManager.Apply(Loc.Current.IsFa);

            var trayOnly = e.Args.Contains("--tray") && !Debugger.IsAttached;
            if (!trayOnly || Debugger.IsAttached)
                _window.ShowMain();

            StartShowWatcher();
            _services.Scheduler.Start();
            await _viewModel.InitializeAsync();

            if (e.Args.Contains("--next")
                || (string.IsNullOrWhiteSpace(_services.Settings.Current.CurrentWallpaperId)
                    && _services.Settings.Current.AutoChangeEnabled))
                await _viewModel.NextWallpaperCommand.ExecuteAsync(null);
        }
        catch (Exception ex)
        {
            _services?.Log.Error("Startup failed", ex);
            System.Windows.MessageBox.Show(ex.Message, "Wall");
            Shutdown();
        }
    }

    public void ShowMainWindow() => _window?.ShowMain();

    protected override void OnExit(ExitEventArgs e)
    {
        _showWatch?.Cancel();
        _showEvent?.Dispose();
        _services?.Scheduler.Stop();
        _services?.Dispose();
        ReleaseSingleton();
        base.OnExit(e);
    }

    private void StartShowWatcher()
    {
        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\WallShowMainWindow");
        _showWatch = new CancellationTokenSource();
        var token = _showWatch.Token;
        _ = Task.Run(() =>
        {
            while (!token.IsCancellationRequested)
            {
                if (_showEvent.WaitOne(400))
                    Dispatcher.BeginInvoke(ShowMainWindow, DispatcherPriority.Normal);
            }
        }, token);
    }

    private static void SignalExistingInstance()
    {
        try
        {
            using var handle = EventWaitHandle.OpenExisting(@"Local\WallShowMainWindow");
            handle.Set();
        }
        catch
        {
            // The first instance may still be starting.
        }
    }

    private void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        _services?.Log.Error("Unhandled UI error", e.Exception);
        e.Handled = true;
        System.Windows.MessageBox.Show(e.Exception.Message, "Wall");
    }

    private void ReleaseSingleton()
    {
        if (_mutex is null)
            return;

        try
        {
            if (_ownsMutex)
                _mutex.ReleaseMutex();
        }
        catch (ApplicationException)
        {
        }
        finally
        {
            _ownsMutex = false;
            _mutex.Dispose();
            _mutex = null;
        }
    }
}
