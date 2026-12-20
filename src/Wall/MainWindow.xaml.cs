using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using Wall.Core;
using Wall.Ui;
using Wall.ViewModels;
using Application = System.Windows.Application;
using Screen = System.Windows.Forms.Screen;

namespace Wall;

public partial class MainWindow : Window
{
    private readonly AppServices _services;
    private readonly MainViewModel _viewModel;
    private readonly System.Windows.Forms.NotifyIcon _tray;
    private bool _exitRequested;

    public MainWindow(AppServices services, MainViewModel viewModel)
    {
        _services = services;
        _viewModel = viewModel;
        InitializeComponent();
        DataContext = viewModel;
        ShowInTaskbar = true;
        WindowStartupLocation = WindowStartupLocation.Manual;
        SourceInitialized += (_, _) =>
        {
            EnableDarkTitleBar();
            PlaceBottomLeft();
        };
        Loaded += (_, _) => PlayShowAnimation();
        Loc.Current.LanguageChanged += (_, _) => RebuildTrayMenu();

        _tray = new System.Windows.Forms.NotifyIcon
        {
            Text = "Wall",
            Visible = true,
            Icon = LoadTrayIcon()
        };
        _tray.DoubleClick += (_, _) => ShowMain();
        RebuildTrayMenu();
    }

    public void ShowMain()
    {
        ShowInTaskbar = true;
        Visibility = Visibility.Visible;
        Show();
        WindowState = WindowState.Normal;
        PlaceBottomLeft();
        BringToFront();
        PlayShowAnimation();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_exitRequested && _viewModel.CloseToTray)
        {
            e.Cancel = true;
            Hide();
            _tray.ShowBalloonTip(1500, "Wall", Loc.Translate("TrayKept"), System.Windows.Forms.ToolTipIcon.Info);
            return;
        }

        _tray.Visible = false;
        _tray.Dispose();
        base.OnClosing(e);
        Application.Current.Shutdown();
    }

    private void PlaceBottomLeft()
    {
        var area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720);
        var source = PresentationSource.FromVisual(this);
        var fromDevice = source?.CompositionTarget?.TransformFromDevice;
        var scaleX = fromDevice?.M11 ?? 1.0;
        var scaleY = fromDevice?.M22 ?? 1.0;

        var width = ActualWidth > 0 ? ActualWidth : Width;
        var height = ActualHeight > 0 ? ActualHeight : Height;
        Left = area.Left * scaleX + 16;
        Top = Math.Max(area.Top * scaleY + 16, area.Bottom * scaleY - height - 16);
        if (Left + width > area.Right * scaleX)
            Left = Math.Max(area.Left * scaleX + 8, area.Right * scaleX - width - 8);
    }

    private void BringToFront()
    {
        Activate();
        Topmost = true;
        Topmost = false;
        Focus();

        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero)
            return;

        ShowWindow(hwnd, 9);
        SetWindowPos(hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0040);
        SetForegroundWindow(hwnd);
        SetWindowPos(hwnd, new IntPtr(-2), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0040);
    }

    private void PlayShowAnimation()
    {
        BeginAnimation(OpacityProperty, null);
        Opacity = 0;
        var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(280))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        BeginAnimation(OpacityProperty, fade);
    }

    private void OnOpenCategoryMenuClick(object sender, RoutedEventArgs e)
    {
        if (TryGetCategoryCard(sender, out var card))
            _viewModel.OpenCategoryCommand.Execute(card);
    }

    private async void OnSetCategoryBackgroundMenuClick(object sender, RoutedEventArgs e)
    {
        if (TryGetCategoryCard(sender, out var card))
            await _viewModel.SetCategoryBackgroundCommand.ExecuteAsync(card);
    }

    private static bool TryGetCategoryCard(object sender, out CategoryCard card)
    {
        card = null!;
        if (sender is not MenuItem item)
            return false;

        if (item.DataContext is CategoryCard fromItem)
        {
            card = fromItem;
            return true;
        }

        if (item.Parent is ContextMenu { PlacementTarget: FrameworkElement target } && target.DataContext is CategoryCard fromTarget)
        {
            card = fromTarget;
            return true;
        }

        return false;
    }

    private void OnCategoriesScroll(object sender, ScrollChangedEventArgs e)
    {
        if (sender is not ScrollViewer viewer || !_viewModel.CategoriesHaveMore)
            return;
        if (viewer.ScrollableHeight <= 0 || viewer.VerticalOffset + viewer.ViewportHeight >= viewer.ExtentHeight - 280)
            _viewModel.ShowMoreCategories();
    }

    private async void OnCategoryPhotosScroll(object sender, ScrollChangedEventArgs e)
    {
        if (sender is not ScrollViewer viewer)
            return;
        if (viewer.ScrollableHeight <= 0 || viewer.VerticalOffset + viewer.ViewportHeight >= viewer.ExtentHeight - 280)
            await _viewModel.LoadMoreCategoryPhotosAsync();
    }

    private async void OnGalleryScroll(object sender, ScrollChangedEventArgs e)
    {
        if (sender is not ScrollViewer viewer)
            return;
        if (viewer.ScrollableHeight <= 0 || viewer.VerticalOffset + viewer.ViewportHeight >= viewer.ExtentHeight - 280)
            await _viewModel.LoadMoreGalleryAsync();
    }

    private void RebuildTrayMenu()
    {
        var menu = new System.Windows.Forms.ContextMenuStrip();
        menu.Items.Add(Loc.Translate("ShowApp"), null, (_, _) => ShowMain());
        menu.Items.Add(Loc.Translate("NextWallpaper"), null, async (_, _) => await _viewModel.NextWallpaperCommand.ExecuteAsync(null));
        menu.Items.Add(Loc.Translate("PrevWallpaper"), null, async (_, _) => await _viewModel.PreviousWallpaperCommand.ExecuteAsync(null));
        menu.Items.Add(Loc.Translate("ToggleAuto"), null, (_, _) => _viewModel.ToggleAutoChangeCommand.Execute(null));
        menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
        menu.Items.Add(Loc.Translate("Exit"), null, (_, _) =>
        {
            _exitRequested = true;
            Close();
        });
        _tray.ContextMenuStrip = menu;
    }

    private void OnSettingChanged(object sender, RoutedEventArgs e)
    {
        if (IsLoaded)
            _viewModel.PersistSettings();
    }

    private void OnAutoChanged(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded)
            return;
        _viewModel.PersistSettings();
        _services.Scheduler.RecalculateNext();
    }

    private void OnSettingChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (IsLoaded)
            _viewModel.PersistSettings();
    }

    private void EnableDarkTitleBar()
    {
        try
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            var useDark = 1;
            DwmSetWindowAttribute(hwnd, 20, ref useDark, sizeof(int));
        }
        catch
        {
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    private static System.Drawing.Icon LoadTrayIcon()
    {
        try
        {
            var path = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico");
            if (System.IO.File.Exists(path))
                return new System.Drawing.Icon(path);
        }
        catch
        {
        }

        return System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath ?? "") ?? SystemIcons.Application;
    }
}
