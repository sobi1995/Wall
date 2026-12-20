using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Wall.Core;
using Wall.Core.Models;
using Wall.Core.Services;
using Wall.Ui;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;
using SaveFileDialog = Microsoft.Win32.SaveFileDialog;

namespace Wall.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly AppServices _services;
    private CancellationTokenSource? _galleryCts;
    private bool _coversLoading;
    private int _categoryPage = 1;
    private bool _categoryHasMore = true;
    private bool _loadingMoreCategory;
    private bool _galleryHasMore = true;
    private bool _loadingMoreGallery;
    private int _visibleCategoryCount;
    private bool _coversPending;
    private readonly System.Windows.Threading.DispatcherTimer _usageTimer;

    public ObservableCollection<WallpaperCard> Gallery { get; } = [];
    public ObservableCollection<WallpaperCard> CategoryPhotos { get; } = [];
    public ObservableCollection<CategoryCard> Categories { get; } = [];
    public ObservableCollection<CategoryCard> VisibleCategories { get; } = [];
    public ObservableCollection<WallpaperCard> TopApplied { get; } = [];
    public ObservableCollection<WallpaperCard> FavoriteHighlights { get; } = [];
    public ObservableCollection<StatBar> CategoryStats { get; } = [];
    public ObservableCollection<MonitorCard> Monitors { get; } = [];
    public ObservableCollection<DownloadCard> Downloads { get; } = [];
    public ObservableCollection<WallpaperCollection> Collections { get; } = [];
    public ObservableCollection<WallpaperCard> History { get; } = [];

    public ObservableCollection<IntervalOption> Intervals { get; } = [];
    public ObservableCollection<FitOption> FitModes { get; } = [];

    public IReadOnlyList<string> AspectOptions { get; } = ["auto", "16:9", "16:10", "21:9", "4:3"];
    public ObservableCollection<ThemeOption> Themes { get; } = [];

    [ObservableProperty] private string currentPage = "dashboard";
    [ObservableProperty] private string statusText = Loc.Translate("Ready");
    [ObservableProperty] private System.Windows.FlowDirection uiFlow = Loc.Current.Flow;
    [ObservableProperty] private string nextChangeText = "—";
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool isStarting = true;
    [ObservableProperty] private WallpaperItem? currentWallpaper;
    [ObservableProperty] private string? currentPreviewPath;
    [ObservableProperty] private WallpaperItem? previewWallpaper;
    [ObservableProperty] private string? previewPath;
    [ObservableProperty] private bool isPreviewOpen;
    [ObservableProperty] private bool isFavorite;
    [ObservableProperty] private string searchText = "";
    [ObservableProperty] private string gallerySource = "online";
    [ObservableProperty] private string? selectedCollectionId;
    [ObservableProperty] private string newCollectionName = "";
    [ObservableProperty] private int galleryPage = 1;
    [ObservableProperty] private string downloadUsageText = "0 B";
    [ObservableProperty] private string cacheUsageText = "0 B";
    [ObservableProperty] private string bandwidthText = "0 B";
    [ObservableProperty] private string wallhavenApiKey = "";
    [ObservableProperty] private string localFolder = "";
    [ObservableProperty] private string downloadFolder = "";
    [ObservableProperty] private string activeFrom = "";
    [ObservableProperty] private string activeTo = "";
    [ObservableProperty] private bool autoChangeEnabled;
    [ObservableProperty] private bool downloadWhenApplied;
    [ObservableProperty] private bool animationsEnabled;
    [ObservableProperty] private bool closeToTray;
    [ObservableProperty] private bool startWithWindows;
    [ObservableProperty] private bool startMinimized;
    [ObservableProperty] private bool wallhavenEnabled;
    [ObservableProperty] private bool nasaEnabled;
    [ObservableProperty] private bool wikimediaEnabled;
    [ObservableProperty] private bool picsumEnabled;
    [ObservableProperty] private bool localFolderEnabled;
    [ObservableProperty] private string? activeCategoryId;
    [ObservableProperty] private string activeCategoryTitle = "";
    [ObservableProperty] private bool galleryEmpty;
    [ObservableProperty] private bool categoryPhotosEmpty;
    [ObservableProperty] private bool loadingMore;
    [ObservableProperty] private int animationDurationMs;
    [ObservableProperty] private int minWidth;
    [ObservableProperty] private int minHeight;
    [ObservableProperty] private int cacheMaxMb;
    [ObservableProperty] private int dailyBandwidthLimitMb;
    [ObservableProperty] private ChangeInterval selectedInterval;
    [ObservableProperty] private FitMode selectedFitMode;
    [ObservableProperty] private AppTheme selectedTheme;
    [ObservableProperty] private string selectedAspect = "auto";

    public string PhotoSourcesText
    {
        get
        {
            var settings = _services.Settings.Current;
            var sites = new List<string>();
            if (settings.WallhavenEnabled)
                sites.Add("wallhaven.cc");
            if (settings.WikimediaEnabled)
                sites.Add("commons.wikimedia.org");
            if (settings.NasaEnabled)
                sites.Add("images.nasa.gov");
            if (settings.PicsumEnabled)
                sites.Add("picsum.photos");
            if (settings.LocalFolderEnabled)
                sites.Add("local");
            return sites.Count == 0 ? "—" : string.Join("  ·  ", sites);
        }
    }

    public string NavPage => CurrentPage == "category" ? "categories" : CurrentPage;
    [ObservableProperty] private MonitorLayoutMode monitorLayout;
    [ObservableProperty] private AnimationKind selectedAnimation;
    [ObservableProperty] private string monitorSummary = "";
    [ObservableProperty] private string cpuText = "0%";
    [ObservableProperty] private string ramText = "0 MB";
    [ObservableProperty] private double cpuPercent;
    [ObservableProperty] private double ramPercent;
    [ObservableProperty] private int changeCount;
    [ObservableProperty] private int favoriteCount;
    [ObservableProperty] private string categoryFilter = "all";
    [ObservableProperty] private bool categoriesHaveMore = true;
    [ObservableProperty] private bool categoryHasMore;
    [ObservableProperty] private string customColorHex = "#10B981";
    [ObservableProperty] private string customColorHex2 = "#0F172A";

    public IReadOnlyList<ColorPreset> SolidColors { get; } =
    [
        new("ذغالی", "Charcoal", "#111215"),
        new("مشکی مطلق", "Obsidian", "#09090B"),
        new("سرمه‌ای", "Midnight", "#0F172A"),
        new("آبی تیره", "Deep Navy", "#172554"),
        new("سبز زمردی", "Emerald", "#065F46"),
        new("فیروزه‌ای تیره", "Deep Teal", "#115E59"),
        new("بنفش شب", "Night Plum", "#2E1065"),
        new("زرشکی تیره", "Burgundy", "#4C0519"),
        new("قهوه‌ای گرم", "Espresso", "#292524"),
        new("خاکستری آرام", "Slate", "#334155"),
        new("آبی آسمانی", "Sky", "#0284C7"),
        new("زمردی روشن", "Mint", "#10B981"),
        new("کهربایی", "Amber", "#D97706"),
        new("مرجانی", "Coral", "#E11D48"),
        new("بنفش نرم", "Violet", "#7C3AED"),
        new("شیری روشن", "Warm White", "#F3F4F6")
    ];

    public IReadOnlyList<ColorPreset> GradientColors { get; } =
    [
        new("شب زمردی", "Emerald Night", "#0F172A", "#065F46"),
        new("اقیانوس عمیق", "Deep Ocean", "#0F172A", "#0369A1"),
        new("غروب گرم", "Warm Sunset", "#7C2D12", "#BE123C"),
        new("شفق قطبی", "Aurora", "#064E3B", "#1D4ED8"),
        new("گرافیت مدرن", "Modern Slate", "#111827", "#374151"),
        new("بنفش شبانه", "Night Violet", "#1E1B4B", "#6D28D9"),
        new("جنگل مه‌آلود", "Misty Forest", "#14532D", "#115E59"),
        new("طلایی تیره", "Dark Amber", "#1C1917", "#B45309")
    ];

    public MainViewModel(AppServices services)
    {
        _services = services;
        LoadSettingsIntoUi();
        RebuildLabels();
        Loc.Current.LanguageChanged += (_, _) =>
        {
            UiFlow = Loc.Current.Flow;
            RebuildLabels();
            foreach (var category in Categories)
                category.RefreshLanguage();
            RefreshActiveCategoryTitle();
            RefreshMonitors();
            _services.Scheduler.RefreshLanguage();
            FontManager.Apply(Loc.Current.IsFa);
            RefreshDashboardStats();
            RefreshStatus();
        };
        foreach (var category in CategoryCatalog.Browseable)
        {
            Categories.Add(new CategoryCard
            {
                Category = category,
                IsSelected = services.Settings.Current.SelectedCategoryIds.Contains(category.Id)
            });
        }

        ShowMoreCategories();
        _usageTimer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(2)
        };
        _usageTimer.Tick += (_, _) => RefreshUsage();
        _usageTimer.Start();
        RefreshUsage();
        FontManager.Apply(Loc.Current.IsFa);

        services.Scheduler.Tick += (_, _) => Application.Current?.Dispatcher.Invoke(RefreshStatus);
        services.Engine.Changed += (_, _) => Application.Current?.Dispatcher.Invoke(RefreshCurrent);
        services.Settings.Changed += (_, _) => Application.Current?.Dispatcher.Invoke(RefreshStatus);
    }

    public async Task InitializeAsync()
    {
        IsStarting = true;
        try
        {
            RefreshMonitors();
            RefreshCollections();
            RefreshDownloads();
            RefreshHistory();
            await RestoreCurrentAsync();
            RefreshStatus();
            RefreshStorage();
            RefreshDashboardStats();
            _ = LoadCategoryCoversAsync();
        }
        finally
        {
            IsStarting = false;
        }
    }

    [RelayCommand]
    private void SetLanguage(string language)
    {
        Loc.Current.Language = language;
        _services.Settings.Update(s => s.Language = Loc.Current.Language);
        FontManager.Apply(Loc.Current.IsFa);
    }

    partial void OnCurrentPageChanged(string value) => OnPropertyChanged(nameof(NavPage));

    [RelayCommand]
    private void Navigate(string page)
    {
        CurrentPage = page;
        if (page == "gallery")
            _ = LoadGalleryAsync();
        if (page == "categories")
        {
            CategoryFilter = "all";
            _ = LoadCategoryCoversAsync();
        }
        if (page == "category")
            _ = LoadCategoryPhotosAsync();
        if (page == "monitors")
            RefreshMonitors();
        if (page == "downloads")
        {
            RefreshDownloads();
            RefreshStorage();
        }
        if (page == "dashboard")
        {
            RefreshHistory();
            RefreshDashboardStats();
            RefreshUsage();
        }
    }

    [RelayCommand]
    private void SetCategoryFilter(string filter)
    {
        CategoryFilter = string.IsNullOrWhiteSpace(filter) ? "all" : filter;
        if (CategoryFilter is "dual" or "anime")
        {
            var category = CategoryCatalog.Find(CategoryFilter);
            if (category is null)
                return;
            ActiveCategoryId = category.Id;
            RefreshActiveCategoryTitle();
            CurrentPage = "category";
            _categoryPage = 1;
            _categoryHasMore = true;
            _ = LoadCategoryPhotosAsync();
            return;
        }

        CurrentPage = "categories";
    }

    public void ShowMoreCategories()
    {
        const int batch = 12;
        var next = Categories.Skip(_visibleCategoryCount).Take(batch).ToList();
        foreach (var card in next)
            VisibleCategories.Add(card);
        _visibleCategoryCount += next.Count;
        CategoriesHaveMore = _visibleCategoryCount < Categories.Count;
        if (next.Count == 0)
            return;
        if (_coversLoading)
            _coversPending = true;
        else
            _ = LoadCategoryCoversAsync();
    }

    private void RefreshUsage()
    {
        var sample = _services.Usage.Sample();
        CpuPercent = sample.CpuPercent;
        CpuText = $"{sample.CpuPercent:0.0}%";
        RamText = FormatBytes(sample.RamBytes);
        RamPercent = Math.Clamp(sample.RamBytes / (512.0 * 1024 * 1024) * 100.0, 4, 100);
    }

    private void RefreshDashboardStats()
    {
        ChangeCount = _services.Library.GetChangeCount();
        FavoriteCount = _services.Library.GetFavoriteCount();

        TopApplied.Clear();
        foreach (var (item, _) in _services.Library.GetTopApplied(6))
        {
            var card = new WallpaperCard { Item = item, IsFavorite = _services.Library.IsFavorite(item.Id) };
            TopApplied.Add(card);
            _ = LoadThumbAsync(card, CancellationToken.None);
        }

        FavoriteHighlights.Clear();
        foreach (var item in _services.Library.GetFavorites().Take(6))
        {
            var card = new WallpaperCard { Item = item, IsFavorite = true };
            FavoriteHighlights.Add(card);
            _ = LoadThumbAsync(card, CancellationToken.None);
        }

        CategoryStats.Clear();
        var rows = _services.Library.GetHistoryByCategory();
        var max = Math.Max(1, rows.Count == 0 ? 1 : rows.Max(x => x.Count));
        foreach (var (categoryId, count) in rows)
        {
            var category = CategoryCatalog.Find(categoryId);
            var title = category is null
                ? (string.IsNullOrWhiteSpace(categoryId) ? Loc.Translate("Unknown") : categoryId)
                : (Loc.Current.IsFa ? category.TitleFa : category.TitleEn);
            CategoryStats.Add(new StatBar
            {
                Label = title,
                Count = count,
                Percent = count * 100.0 / max
            });
        }
    }

    [RelayCommand]
    private async Task NextWallpaper()
    {
        _services.Log.Info("Next wallpaper requested");
        await RunBusy(() => _services.Scheduler.NextAsync());
    }

    [RelayCommand]
    private async Task PreviousWallpaper() => await RunBusy(() => _services.Scheduler.PreviousAsync());

    [RelayCommand]
    private async Task RandomWallpaper() => await RunBusy(() => _services.Scheduler.RandomAsync());

    [RelayCommand]
    private void ToggleAutoChange()
    {
        AutoChangeEnabled = !AutoChangeEnabled;
        PersistSettings();
        _services.Scheduler.RecalculateNext();
    }

    [RelayCommand]
    private async Task RefreshGallery()
    {
        GalleryPage = 1;
        await LoadGalleryAsync();
    }

    [RelayCommand]
    private async Task SearchGallery()
    {
        GalleryPage = 1;
        await LoadGalleryAsync();
    }

    [RelayCommand]
    private async Task NextGalleryPage()
    {
        GalleryPage++;
        await LoadGalleryAsync();
    }

    [RelayCommand]
    private async Task PreviousGalleryPage()
    {
        if (GalleryPage > 1)
            GalleryPage--;
        await LoadGalleryAsync();
    }

    [RelayCommand]
    private void ShowSource(string source)
    {
        GallerySource = source;
        GalleryPage = 1;
        _ = LoadGalleryAsync();
    }

    [RelayCommand]
    private async Task OpenPreview(WallpaperCard? card)
    {
        if (card is null)
            return;
        PreviewWallpaper = card.Item;
        IsPreviewOpen = true;
        try
        {
            PreviewPath = await _services.Cache.EnsureLocalAsync(card.Item, CancellationToken.None);
        }
        catch (Exception ex)
        {
            StatusText = Friendly(ex);
        }
    }

    [RelayCommand]
    private void ClosePreview() => IsPreviewOpen = false;

    [RelayCommand]
    private async Task ApplyPreview()
    {
        if (PreviewWallpaper is null)
            return;
        await ApplyItem(PreviewWallpaper);
        IsPreviewOpen = false;
    }

    [RelayCommand]
    private async Task ApplyColorPreset(ColorPreset? preset)
    {
        if (preset is null)
            return;
        CustomColorHex = preset.Hex;
        if (!string.IsNullOrWhiteSpace(preset.Hex2))
            CustomColorHex2 = preset.Hex2;
        await ApplyColorAsync(preset.Hex, preset.Hex2, preset.Label);
    }

    [RelayCommand]
    private async Task ApplyCustomSolidColor() =>
        await ApplyColorAsync(CustomColorHex, null, CustomColorHex);

    [RelayCommand]
    private async Task ApplyCustomGradientColor() =>
        await ApplyColorAsync(CustomColorHex, CustomColorHex2, $"{CustomColorHex} → {CustomColorHex2}");

    private async Task ApplyColorAsync(string hex1, string? hex2, string title)
    {
        var path = _services.Composer.CreateColorWallpaper(hex1, hex2);
        var id = $"color:{Path.GetFileNameWithoutExtension(path)}";
        var item = new WallpaperItem
        {
            Id = id,
            ProviderId = "Color",
            Title = title,
            Photographer = "Wall",
            SourceUrl = path,
            PreviewUrl = path,
            FullUrl = path,
            LocalPath = path,
            Width = 3840,
            Height = 2160,
            CategoryId = "color"
        };
        await ApplyItem(item);
        StatusText = Loc.Translate("ColorApplied");
    }

    [RelayCommand]
    private async Task ApplyCard(WallpaperCard? card)
    {
        if (card is not null)
            await ApplyItem(card.Item);
    }

    [RelayCommand]
    private void ToggleFavorite(WallpaperCard? card)
    {
        var item = card?.Item ?? CurrentWallpaper;
        if (item is null)
            return;
        var next = !_services.Library.IsFavorite(item.Id);
        _services.Library.SetFavorite(item.Id, next);
        if (card is not null)
            card.IsFavorite = next;
        if (CurrentWallpaper?.Id == item.Id)
            IsFavorite = next;
        if (GallerySource == "favorites")
            _ = LoadGalleryAsync();
        RefreshDashboardStats();
    }

    [RelayCommand]
    private async Task DownloadCard(WallpaperCard? card)
    {
        var item = card?.Item ?? PreviewWallpaper ?? CurrentWallpaper;
        if (item is null)
            return;
        await RunBusy(async () =>
        {
            await _services.Downloads.DownloadAsync(item, CancellationToken.None);
            StatusText = Loc.Translate("Saved");
            RefreshDownloads();
            RefreshStorage();
        });
    }

    [RelayCommand]
    private void OpenDonate()
    {
        Process.Start(new ProcessStartInfo("https://coffeete.ir/sobhan") { UseShellExecute = true });
    }

    [RelayCommand]
    private void OpenSource(WallpaperItem? item)
    {
        item ??= PreviewWallpaper ?? CurrentWallpaper;
        if (item is null || string.IsNullOrWhiteSpace(item.SourceUrl))
            return;
        if (item.SourceUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            Process.Start(new ProcessStartInfo(item.SourceUrl) { UseShellExecute = true });
        else if (File.Exists(item.SourceUrl))
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{item.SourceUrl}\"") { UseShellExecute = true });
    }

    [RelayCommand]
    private void ToggleCategory(CategoryCard? card)
    {
        if (card is null)
            return;
        card.IsSelected = !card.IsSelected;
        PersistSettings();
    }

    [RelayCommand]
    private void OpenCategory(CategoryCard? card)
    {
        if (card is null)
            return;
        ActiveCategoryId = card.Category.Id;
        CategoryFilter = card.Category.Id is "dual" or "anime" ? card.Category.Id : "all";
        RefreshActiveCategoryTitle();
        CurrentPage = "category";
        _categoryPage = 1;
        _categoryHasMore = true;
        _ = LoadCategoryPhotosAsync();
    }

    [RelayCommand]
    private async Task SetCategoryBackground(CategoryCard? card)
    {
        if (card is null)
            return;

        foreach (var category in Categories)
            category.IsSelected = category.Category.Id == card.Category.Id;

        AutoChangeEnabled = true;
        PersistSettings();
        _services.Scheduler.RecalculateNext();
        await RunBusy(() => _services.Scheduler.NextAsync());
        StatusText = Loc.Translate("BackgroundSet");
        OnPropertyChanged(nameof(PhotoSourcesText));
    }

    [RelayCommand]
    public async Task LoadMoreCategoryPhotosAsync()
    {
        if (_loadingMoreCategory || !_categoryHasMore || IsBusy || CategoryPhotos.Count == 0
            || string.IsNullOrWhiteSpace(ActiveCategoryId) || CurrentPage != "category")
            return;

        _loadingMoreCategory = true;
        LoadingMore = true;
        var categoryId = ActiveCategoryId;
        var ct = _galleryCts?.Token ?? CancellationToken.None;
        try
        {
            _categoryPage++;
            var items = await _services.Providers.SearchAsync(new SearchQuery
            {
                CategoryIds = [categoryId],
                MinWidth = categoryId == "dual" ? 2560 : _services.Settings.Current.MinWidth,
                MinHeight = categoryId == "dual" ? 1080 : _services.Settings.Current.MinHeight,
                AspectRatio = _services.Settings.Current.AspectRatioFilter == "auto" ? null : _services.Settings.Current.AspectRatioFilter,
                Page = _categoryPage,
                DualMonitor = categoryId == "dual",
                Anime = categoryId == "anime"
            }, ct);

            if (!string.Equals(ActiveCategoryId, categoryId, StringComparison.OrdinalIgnoreCase) || CurrentPage != "category")
                return;

            var existing = CategoryPhotos.Select(c => c.Item.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var added = 0;
            foreach (var item in items.Where(i => existing.Add(i.Id)))
            {
                var card = new WallpaperCard
                {
                    Item = item,
                    IsFavorite = _services.Library.IsFavorite(item.Id)
                };
                CategoryPhotos.Add(card);
                _ = LoadThumbAsync(card, ct);
                added++;
            }

            if (added == 0)
            {
                _categoryHasMore = false;
                CategoryHasMore = false;
            }
            else
            {
                StatusText = $"{CategoryPhotos.Count} {Loc.Translate("ImageCount")}";
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            _categoryHasMore = false;
            CategoryHasMore = false;
            _services.Log.Warn($"More category photos failed: {ex.Message}");
        }
        finally
        {
            _loadingMoreCategory = false;
            LoadingMore = false;
        }
    }

    public async Task LoadMoreGalleryAsync()
    {
        if (_loadingMoreGallery || !_galleryHasMore || IsBusy || Gallery.Count == 0
            || CurrentPage != "gallery" || GallerySource != "online")
            return;

        _loadingMoreGallery = true;
        LoadingMore = true;
        try
        {
            GalleryPage++;
            var items = await _services.Providers.SearchAsync(new SearchQuery
            {
                Text = string.IsNullOrWhiteSpace(SearchText) ? null : SearchText.Trim(),
                CategoryIds = _services.Settings.Current.SelectedCategoryIds,
                MinWidth = _services.Settings.Current.MinWidth,
                MinHeight = _services.Settings.Current.MinHeight,
                AspectRatio = _services.Settings.Current.AspectRatioFilter == "auto" ? null : _services.Settings.Current.AspectRatioFilter,
                Page = GalleryPage
            }, CancellationToken.None);

            var existing = Gallery.Select(c => c.Item.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var added = 0;
            foreach (var item in items.Where(i => existing.Add(i.Id)))
            {
                var card = new WallpaperCard
                {
                    Item = item,
                    IsFavorite = _services.Library.IsFavorite(item.Id)
                };
                Gallery.Add(card);
                _ = LoadThumbAsync(card, CancellationToken.None);
                added++;
            }

            if (added == 0)
                _galleryHasMore = false;
            GalleryEmpty = Gallery.Count == 0;
        }
        catch (Exception ex)
        {
            _galleryHasMore = false;
            _services.Log.Warn($"More gallery photos failed: {ex.Message}");
        }
        finally
        {
            _loadingMoreGallery = false;
            LoadingMore = false;
        }
    }

    [RelayCommand]
    private void BackToCategories()
    {
        CategoryFilter = "all";
        CurrentPage = "categories";
        _ = LoadCategoryCoversAsync();
    }

    [RelayCommand]
    private void SaveSettings()
    {
        PersistSettings();
        ThemeManager.Apply(SelectedTheme);
        _services.Startup.SetEnabled(StartWithWindows);
        _services.Scheduler.RecalculateNext();
        OnPropertyChanged(nameof(PhotoSourcesText));
        StatusText = Loc.Translate("SettingsSaved");
        RefreshStorage();
    }

    [RelayCommand]
    private void BrowseDownloadFolder()
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog { SelectedPath = DownloadFolder };
        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            DownloadFolder = dialog.SelectedPath;
    }

    [RelayCommand]
    private void BrowseLocalFolder()
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog { SelectedPath = LocalFolder };
        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            LocalFolder = dialog.SelectedPath;
    }

    [RelayCommand]
    private void OpenDownloadFolder()
    {
        Directory.CreateDirectory(DownloadFolder);
        Process.Start(new ProcessStartInfo(DownloadFolder) { UseShellExecute = true });
    }

    [RelayCommand]
    private void DeleteDownload(DownloadCard? card)
    {
        if (card is null)
            return;
        _services.Downloads.Delete(card.Record);
        RefreshDownloads();
        RefreshStorage();
    }

    [RelayCommand]
    private void ClearCache()
    {
        _services.Cache.ClearCache();
        RefreshStorage();
        StatusText = Loc.Translate("CacheCleared");
    }

    [RelayCommand]
    private void RefreshMonitorsUi() => RefreshMonitors();

    [RelayCommand]
    private void SetLayout(string mode)
    {
        MonitorLayout = mode switch
        {
            "independent" => MonitorLayoutMode.Independent,
            "span" => MonitorLayoutMode.Span,
            _ => MonitorLayoutMode.SameOnAll
        };
        PersistSettings();
    }

    [RelayCommand]
    private async Task ApplyMonitorWallpaper(MonitorCard? card)
    {
        if (card is null)
            return;
        PersistSettings();
        var item = PreviewWallpaper ?? CurrentWallpaper;
        if (item is null)
        {
            StatusText = Loc.Translate("PickImageFirst");
            return;
        }

        await RunBusy(() => _services.Engine.ApplyToMonitorAsync(item, card.Monitor.Id));
        RefreshMonitors();
    }

    [RelayCommand]
    private void CreateCollection()
    {
        if (string.IsNullOrWhiteSpace(NewCollectionName))
            return;
        _services.Library.CreateCollection(NewCollectionName.Trim());
        NewCollectionName = "";
        RefreshCollections();
    }

    [RelayCommand]
    private void AddPreviewToCollection(WallpaperCollection? collection)
    {
        var item = PreviewWallpaper ?? CurrentWallpaper;
        if (collection is null || item is null)
            return;
        _services.Library.UpsertWallpaper(item);
        _services.Library.AddToCollection(collection.Id, item.Id);
        RefreshCollections();
        StatusText = Loc.Translate("AddedToCollection");
    }

    [RelayCommand]
    private void OpenCollection(WallpaperCollection? collection)
    {
        if (collection is null)
            return;
        SelectedCollectionId = collection.Id;
        GallerySource = "collection";
        CurrentPage = "gallery";
        _ = LoadGalleryAsync();
    }

    [RelayCommand]
    private void DeleteCollection(WallpaperCollection? collection)
    {
        if (collection is null)
            return;
        _services.Library.DeleteCollection(collection.Id);
        RefreshCollections();
    }

    public void PersistSettings()
    {
        _services.Settings.Update(s =>
        {
            s.SelectedCategoryIds = Categories.Where(c => c.IsSelected).Select(c => c.Category.Id).ToList();
            if (s.SelectedCategoryIds.Count == 0)
                s.SelectedCategoryIds.Add("nature");
            s.Interval = SelectedInterval;
            s.AutoChangeEnabled = AutoChangeEnabled;
            s.ActiveFrom = string.IsNullOrWhiteSpace(ActiveFrom) ? null : ActiveFrom.Trim();
            s.ActiveTo = string.IsNullOrWhiteSpace(ActiveTo) ? null : ActiveTo.Trim();
            s.DownloadWhenApplied = DownloadWhenApplied;
            s.DownloadFolder = string.IsNullOrWhiteSpace(DownloadFolder) ? AppPaths.DefaultDownloadFolder : DownloadFolder;
            s.AnimationsEnabled = AnimationsEnabled;
            s.AnimationDurationMs = Math.Clamp(AnimationDurationMs, 120, 2000);
            s.Animation = SelectedAnimation;
            s.DefaultFitMode = SelectedFitMode;
            s.MonitorLayout = MonitorLayout;
            s.CloseToTray = CloseToTray;
            s.StartWithWindows = StartWithWindows;
            s.StartMinimized = StartMinimized;
            s.Theme = SelectedTheme;
            s.MinWidth = Math.Max(640, MinWidth);
            s.MinHeight = Math.Max(480, MinHeight);
            s.AspectRatioFilter = SelectedAspect;
            s.CacheMaxMb = Math.Max(128, CacheMaxMb);
            s.DailyBandwidthLimitMb = Math.Max(0, DailyBandwidthLimitMb);
            s.WallhavenEnabled = WallhavenEnabled;
            s.NasaEnabled = NasaEnabled;
            s.WikimediaEnabled = WikimediaEnabled;
            s.PicsumEnabled = PicsumEnabled;
            s.LocalFolderEnabled = LocalFolderEnabled;
            s.LocalFolder = LocalFolder;
            s.Language = Loc.Current.Language;
            foreach (var monitor in Monitors)
                s.MonitorFitModes[monitor.Monitor.Id] = monitor.FitMode;
        });

        if (!string.IsNullOrWhiteSpace(WallhavenApiKey) && WallhavenApiKey != "********")
            _services.Settings.SetWallhavenApiKey(WallhavenApiKey);
    }

    private async Task ApplyItem(WallpaperItem item)
    {
        await RunBusy(async () =>
        {
            await _services.Engine.ApplyAsync(item);
            RefreshCurrent();
            RefreshHistory();
            _services.Scheduler.RecalculateNext();
        });
    }

    private async Task LoadGalleryAsync()
    {
        _galleryCts?.Cancel();
        _galleryCts = new CancellationTokenSource();
        var ct = _galleryCts.Token;
        IsBusy = true;
        StatusText = Loc.Translate("LoadingGallery");
        try
        {
            IReadOnlyList<WallpaperItem> items = GallerySource switch
            {
                "favorites" => _services.Library.GetFavorites(),
                "history" => _services.Library.GetHistory(),
                "downloads" => _services.Library.GetDownloads().Select(d => d.Item).Where(i => i is not null).Cast<WallpaperItem>().ToList(),
                "collection" when SelectedCollectionId is not null => _services.Library.GetCollectionItems(SelectedCollectionId),
                _ => await _services.Providers.SearchAsync(new SearchQuery
                {
                    Text = string.IsNullOrWhiteSpace(SearchText) ? null : SearchText.Trim(),
                    CategoryIds = _services.Settings.Current.SelectedCategoryIds,
                    MinWidth = _services.Settings.Current.MinWidth,
                    MinHeight = _services.Settings.Current.MinHeight,
                    AspectRatio = _services.Settings.Current.AspectRatioFilter == "auto" ? null : _services.Settings.Current.AspectRatioFilter,
                    Page = GalleryPage
                }, ct)
            };

            if (!string.IsNullOrWhiteSpace(SearchText) && GallerySource != "online")
            {
                items = items.Where(i =>
                    i.Title.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                    i.Photographer.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                    i.CategoryId.Contains(SearchText, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            Gallery.Clear();
            foreach (var item in items)
            {
                var card = new WallpaperCard
                {
                    Item = item,
                    IsFavorite = _services.Library.IsFavorite(item.Id)
                };
                Gallery.Add(card);
                _ = LoadThumbAsync(card, ct);
            }

            GalleryEmpty = Gallery.Count == 0;
            _galleryHasMore = GallerySource == "online" && Gallery.Count > 0;
            StatusText = Gallery.Count == 0 ? Loc.Translate("NoImages") : $"{Gallery.Count} {Loc.Translate("ImageCount")}";
        }
        catch (OperationCanceledException)
        {
            // A newer gallery request replaced this one.
        }
        catch (Exception ex)
        {
            StatusText = Friendly(ex);
            _services.Log.Error("Gallery load failed", ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadCategoryCoversAsync()
    {
        if (_coversLoading)
            return;
        _coversLoading = true;
        StatusText = Loc.Translate("LoadingCovers");
        using var gate = new SemaphoreSlim(3);
        var tasks = VisibleCategories.ToList().Select(async card =>
        {
            if (!string.IsNullOrWhiteSpace(card.CoverPath) && File.Exists(card.CoverPath))
                return;

            await gate.WaitAsync();
            try
            {
                var tried = new List<string>();
                for (var attempt = 0; attempt < 6; attempt++)
                {
                    var item = await _services.Providers.GetCoverAsync(card.Category.Id, CancellationToken.None, tried);
                    if (item is null)
                        break;

                    tried.Add(item.Id);
                    var existingThumb = _services.Cache.GetThumbPath(item);
                    if (File.Exists(existingThumb) && new FileInfo(existingThumb).Length > 32)
                    {
                        await Application.Current.Dispatcher.InvokeAsync(() => card.CoverPath = existingThumb);
                        break;
                    }

                    await _services.Cache.EnsureThumbAsync(item, CancellationToken.None);
                    var thumb = _services.Cache.GetThumbPath(item);
                    if (!File.Exists(thumb) && !string.IsNullOrWhiteSpace(item.LocalPath) && File.Exists(item.LocalPath))
                        thumb = item.LocalPath;
                    if (!File.Exists(thumb) || new FileInfo(thumb).Length < 32)
                        continue;

                    await Application.Current.Dispatcher.InvokeAsync(() => card.CoverPath = thumb);
                    break;
                }
            }
            catch (Exception ex)
            {
                _services.Log.Warn($"Category cover failed for {card.Category.Id}: {ex.Message}");
            }
            finally
            {
                gate.Release();
            }
        });

        try
        {
            await Task.WhenAll(tasks);
        }
        finally
        {
            _coversLoading = false;
            if (_coversPending)
            {
                _coversPending = false;
                _ = LoadCategoryCoversAsync();
            }
            RefreshStatus();
        }
    }

    private async Task LoadCategoryPhotosAsync()
    {
        if (string.IsNullOrWhiteSpace(ActiveCategoryId))
            return;

        _galleryCts?.Cancel();
        _galleryCts = new CancellationTokenSource();
        var ct = _galleryCts.Token;
        var categoryId = ActiveCategoryId;
        IsBusy = true;
        LoadingMore = true;
        CategoryPhotosEmpty = false;
        CategoryHasMore = false;
        CategoryPhotos.Clear();
        StatusText = Loc.Translate("LoadingGallery");
        var shouldPrefetchNext = false;
        try
        {
            var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var cached = _services.Library.GetCachedByCategories([categoryId], 40);
            foreach (var item in cached)
            {
                if (!existing.Add(item.Id))
                    continue;
                var card = new WallpaperCard
                {
                    Item = item,
                    IsFavorite = _services.Library.IsFavorite(item.Id)
                };
                CategoryPhotos.Add(card);
                _ = LoadThumbAsync(card, ct);
            }

            var items = await _services.Providers.SearchAsync(new SearchQuery
            {
                CategoryIds = [categoryId],
                MinWidth = categoryId == "dual" ? 2560 : _services.Settings.Current.MinWidth,
                MinHeight = categoryId == "dual" ? 1080 : _services.Settings.Current.MinHeight,
                AspectRatio = _services.Settings.Current.AspectRatioFilter == "auto" ? null : _services.Settings.Current.AspectRatioFilter,
                Page = 1,
                DualMonitor = categoryId == "dual",
                Anime = categoryId == "anime"
            }, ct);

            ct.ThrowIfCancellationRequested();
            if (!string.Equals(ActiveCategoryId, categoryId, StringComparison.OrdinalIgnoreCase) || CurrentPage != "category")
                return;

            foreach (var item in items)
            {
                if (!existing.Add(item.Id))
                    continue;
                var card = new WallpaperCard
                {
                    Item = item,
                    IsFavorite = _services.Library.IsFavorite(item.Id)
                };
                CategoryPhotos.Add(card);
                _ = LoadThumbAsync(card, ct);
            }

            CategoryPhotosEmpty = CategoryPhotos.Count == 0;
            _categoryHasMore = CategoryPhotos.Count > 0;
            CategoryHasMore = _categoryHasMore;
            StatusText = CategoryPhotos.Count == 0 ? Loc.Translate("NoImages") : $"{CategoryPhotos.Count} {Loc.Translate("ImageCount")}";
            shouldPrefetchNext = _categoryHasMore;
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            StatusText = Friendly(ex);
            _services.Log.Error("Category gallery load failed", ex);
        }
        finally
        {
            if (_galleryCts?.Token == ct)
            {
                IsBusy = false;
                LoadingMore = false;
            }
        }

        if (shouldPrefetchNext)
            _ = LoadMoreCategoryPhotosAsync();
    }

    private void RefreshActiveCategoryTitle()
    {
        var category = string.IsNullOrWhiteSpace(ActiveCategoryId) ? null : CategoryCatalog.Find(ActiveCategoryId);
        ActiveCategoryTitle = category is null
            ? ""
            : Loc.Current.IsFa ? category.TitleFa : category.TitleEn;
    }

    private async Task LoadThumbAsync(WallpaperCard card, CancellationToken ct)
    {
        try
        {
            await _services.Cache.EnsureThumbAsync(card.Item, ct);
            var thumb = _services.Cache.GetThumbPath(card.Item);
            if (File.Exists(thumb))
            {
                await Application.Current.Dispatcher.InvokeAsync(() => card.ThumbPath = thumb);
                return;
            }

            if (!string.IsNullOrWhiteSpace(card.Item.LocalPath) && File.Exists(card.Item.LocalPath))
                await Application.Current.Dispatcher.InvokeAsync(() => card.ThumbPath = card.Item.LocalPath);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            _services.Log.Warn($"Thumb load failed: {ex.Message}");
        }
    }

    private async Task RestoreCurrentAsync()
    {
        var id = _services.Settings.Current.CurrentWallpaperId;
        if (string.IsNullOrWhiteSpace(id))
            return;
        var item = _services.Library.GetWallpaper(id);
        if (item is null)
            return;
        CurrentWallpaper = item;
        IsFavorite = _services.Library.IsFavorite(item.Id);
        try
        {
            CurrentPreviewPath = await _services.Cache.EnsureLocalAsync(item, CancellationToken.None);
        }
        catch
        {
            CurrentPreviewPath = item.LocalPath;
        }
    }

    private void RefreshCurrent()
    {
        CurrentWallpaper = _services.Engine.Current ?? CurrentWallpaper;
        if (CurrentWallpaper is not null)
        {
            IsFavorite = _services.Library.IsFavorite(CurrentWallpaper.Id);
            CurrentPreviewPath = CurrentWallpaper.LocalPath ?? CurrentPreviewPath;
        }
        RefreshStatus();
        RefreshDashboardStats();
    }

    private void RefreshStatus()
    {
        StatusText = _services.Scheduler.Status;
        if (_services.Scheduler.IsBusy)
            IsBusy = true;
        if (_services.Scheduler.NextChangeAt is { } next)
        {
            var remain = next - DateTimeOffset.Now;
            NextChangeText = remain <= TimeSpan.Zero ? Loc.Translate("Soon") : remain.ToString(remain.TotalHours >= 1 ? @"h\:mm\:ss" : @"m\:ss");
        }
        else
        {
            NextChangeText = Loc.Translate("Paused");
        }
    }

    private void RefreshMonitors()
    {
        Monitors.Clear();
        var monitors = _services.Monitors.GetMonitors();
        foreach (var monitor in monitors)
        {
            var fit = _services.Settings.Current.MonitorFitModes.TryGetValue(monitor.Id, out var stored)
                ? stored
                : _services.Settings.Current.DefaultFitMode;
            _services.Engine.CurrentByMonitor.TryGetValue(monitor.Id, out var current);
            Monitors.Add(new MonitorCard
            {
                Monitor = monitor,
                FitMode = fit,
                CurrentTitle = current?.Title ?? CurrentWallpaper?.Title ?? "—"
            });
        }

        MonitorSummary = monitors.Count <= 1
            ? Loc.Translate("OneMonitor")
            : $"{monitors.Count} {Loc.Translate("ManyMonitors")}";
    }

    private void RefreshDownloads()
    {
        Downloads.Clear();
        foreach (var record in _services.Library.GetDownloads())
            Downloads.Add(new DownloadCard { Record = record });
    }

    private void RefreshHistory()
    {
        History.Clear();
        foreach (var item in _services.Library.GetHistory(12))
        {
            var card = new WallpaperCard { Item = item, IsFavorite = _services.Library.IsFavorite(item.Id) };
            History.Add(card);
            _ = LoadThumbAsync(card, CancellationToken.None);
        }
    }

    private void RefreshCollections()
    {
        Collections.Clear();
        foreach (var collection in _services.Library.GetCollections())
            Collections.Add(collection);
    }

    private void RefreshStorage()
    {
        DownloadUsageText = FormatBytes(_services.Downloads.GetUsedBytes());
        CacheUsageText = FormatBytes(_services.Cache.GetCacheBytes());
        BandwidthText = FormatBytes(_services.Library.GetTodayBandwidth());
    }

    private void LoadSettingsIntoUi()
    {
        var s = _services.Settings.Current;
        AutoChangeEnabled = s.AutoChangeEnabled;
        DownloadWhenApplied = s.DownloadWhenApplied;
        AnimationsEnabled = s.AnimationsEnabled;
        CloseToTray = s.CloseToTray;
        StartWithWindows = s.StartWithWindows || _services.Startup.IsEnabled();
        StartMinimized = s.StartMinimized;
        WallhavenEnabled = s.WallhavenEnabled;
        NasaEnabled = s.NasaEnabled;
        WikimediaEnabled = s.WikimediaEnabled;
        PicsumEnabled = s.PicsumEnabled;
        LocalFolderEnabled = s.LocalFolderEnabled;
        AnimationDurationMs = s.AnimationDurationMs;
        MinWidth = s.MinWidth;
        MinHeight = s.MinHeight;
        CacheMaxMb = s.CacheMaxMb;
        DailyBandwidthLimitMb = s.DailyBandwidthLimitMb;
        SelectedInterval = s.Interval;
        SelectedFitMode = s.DefaultFitMode;
        SelectedTheme = s.Theme;
        SelectedAspect = s.AspectRatioFilter;
        MonitorLayout = s.MonitorLayout;
        SelectedAnimation = s.Animation;
        DownloadFolder = s.DownloadFolder;
        LocalFolder = s.LocalFolder;
        ActiveFrom = s.ActiveFrom ?? "";
        ActiveTo = s.ActiveTo ?? "";
        WallhavenApiKey = string.IsNullOrWhiteSpace(_services.Settings.GetWallhavenApiKey()) ? "" : "********";
        Loc.Current.Language = s.Language;
        UiFlow = Loc.Current.Flow;
    }

    private void RebuildLabels()
    {
        Intervals.Clear();
        Intervals.Add(new(ChangeInterval.Manual, Loc.Translate("Manual")));
        Intervals.Add(new(ChangeInterval.OneMinute, Loc.Translate("Every1m")));
        Intervals.Add(new(ChangeInterval.FiveMinutes, Loc.Translate("Every5m")));
        Intervals.Add(new(ChangeInterval.FifteenMinutes, Loc.Translate("Every15m")));
        Intervals.Add(new(ChangeInterval.ThirtyMinutes, Loc.Translate("Every30m")));
        Intervals.Add(new(ChangeInterval.OneHour, Loc.Translate("Every1h")));
        Intervals.Add(new(ChangeInterval.ThreeHours, Loc.Translate("Every3h")));
        Intervals.Add(new(ChangeInterval.SixHours, Loc.Translate("Every6h")));
        Intervals.Add(new(ChangeInterval.TwelveHours, Loc.Translate("Every12h")));
        Intervals.Add(new(ChangeInterval.TwentyFourHours, Loc.Translate("Every24h")));

        Themes.Clear();
        Themes.Add(new(AppTheme.Dark, Loc.Translate("ThemeDark")));
        Themes.Add(new(AppTheme.Light, Loc.Translate("ThemeLight")));
        Themes.Add(new(AppTheme.System, Loc.Translate("ThemeSystem")));

        FitModes.Clear();
        FitModes.Add(new(FitMode.Fill, Loc.Translate("FitFill")));
        FitModes.Add(new(FitMode.Fit, Loc.Translate("FitFit")));
        FitModes.Add(new(FitMode.Stretch, Loc.Translate("FitStretch")));
        FitModes.Add(new(FitMode.Center, Loc.Translate("FitCenter")));
        OnPropertyChanged(nameof(SelectedInterval));
        OnPropertyChanged(nameof(SelectedTheme));
        OnPropertyChanged(nameof(SelectedFitMode));
    }

    private async Task RunBusy(Func<Task> action)
    {
        IsBusy = true;
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            StatusText = Friendly(ex);
            _services.Log.Error("UI action failed", ex);
        }
        finally
        {
            IsBusy = false;
            RefreshStatus();
        }
    }

    private static string Friendly(Exception ex) =>
        ex is WallpaperServiceException ? ex.Message : Loc.Translate("ActionFailed");

    private static string FormatBytes(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB"];
        double size = bytes;
        var unit = 0;
        while (size >= 1024 && unit < units.Length - 1)
        {
            size /= 1024;
            unit++;
        }
        return $"{size:0.##} {units[unit]}";
    }
}

public partial class WallpaperCard : ObservableObject
{
    public required WallpaperItem Item { get; init; }
    [ObservableProperty] private string? thumbPath;
    [ObservableProperty] private bool isFavorite;
}

public partial class CategoryCard : ObservableObject
{
    public required WallpaperCategory Category { get; init; }
    [ObservableProperty] private bool isSelected;
    [ObservableProperty] private string? coverPath;

    public string Title => Loc.Current.IsFa ? Category.TitleFa : Category.TitleEn;
    public string Description => Loc.Current.IsFa ? Category.Description : Category.DescriptionEn;

    public void RefreshLanguage()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Description));
    }
}

public partial class MonitorCard : ObservableObject
{
    public required MonitorInfo Monitor { get; init; }
    [ObservableProperty] private FitMode fitMode;
    [ObservableProperty] private string currentTitle = "—";
}

public sealed class DownloadCard
{
    public required DownloadRecord Record { get; init; }
    public string Title => Record.Item?.Title ?? System.IO.Path.GetFileName(Record.Path);
    public string Path => Record.Path;
    public long Bytes => Record.Bytes;
    public string When => Record.DownloadedAt.ToLocalTime().ToString("yyyy/MM/dd HH:mm");
}

public sealed class StatBar
{
    public string Label { get; init; } = "";
    public int Count { get; init; }
    public double Percent { get; init; }
}

public sealed class ColorPreset(string titleFa, string titleEn, string hex, string? hex2 = null)
{
    public string TitleFa { get; } = titleFa;
    public string TitleEn { get; } = titleEn;
    public string Hex { get; } = hex;
    public string? Hex2 { get; } = hex2;
    public string Label => Loc.Current.IsFa ? TitleFa : TitleEn;
}

public sealed record IntervalOption(ChangeInterval Value, string Label);
public sealed record FitOption(FitMode Value, string Label);
public sealed record ThemeOption(AppTheme Value, string Label);
