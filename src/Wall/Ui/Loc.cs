using System.ComponentModel;
using System.Globalization;

namespace Wall.Ui;

public sealed class Loc : INotifyPropertyChanged
{
    public static Loc Current { get; } = new();

    private readonly Dictionary<string, (string Fa, string En)> _map = new(StringComparer.OrdinalIgnoreCase)
    {
        ["AppSubtitle"] = ("مدیریت والپیپر پویا", "Dynamic wallpaper manager"),
        ["Dashboard"] = ("داشبورد", "Dashboard"),
        ["Categories"] = ("دسته‌بندی‌ها", "Categories"),
        ["Gallery"] = ("گالری", "Gallery"),
        ["Monitors"] = ("چند مانیتور", "Multi-monitor"),
        ["Downloads"] = ("دانلودها", "Downloads"),
        ["Settings"] = ("تنظیمات", "Settings"),
        ["NextChange"] = ("تغییر بعدی", "Next change"),
        ["DashboardHint"] = ("آمار مصرف برنامه و منابع دریافت تصویر", "App usage statistics and image sources"),
        ["NoWallpaper"] = ("هنوز تصویری اعمال نشده", "No wallpaper applied yet"),
        ["Resolution"] = ("رزولوشن", "Resolution"),
        ["Next"] = ("بعدی", "Next"),
        ["Previous"] = ("قبلی", "Previous"),
        ["Random"] = ("تصادفی", "Random"),
        ["Favorite"] = ("علاقه‌مندی", "Favorite"),
        ["Download"] = ("دانلود", "Download"),
        ["SourcePage"] = ("صفحه منبع", "Source page"),
        ["AutoChange"] = ("تغییر خودکار فعال باشد", "Enable automatic change"),
        ["RecentHistory"] = ("تاریخچه اخیر", "Recent history"),
        ["CategoriesHint"] = ("روی دسته بزنید تا عکس‌ها را ببینید. کلیک راست کنید تا همان دسته پس‌زمینه شود و خودکار عوض شود.", "Open a category to browse photos. Right-click to use it as the rotating desktop background."),
        ["Selected"] = ("در چرخش", "In rotation"),
        ["UseInRotation"] = ("استفاده در تغییر خودکار", "Use in automatic change"),
        ["ViewPhotos"] = ("مشاهده عکس‌ها", "View photos"),
        ["BackToCategories"] = ("بازگشت به دسته‌ها", "Back to categories"),
        ["CategoryPhotos"] = ("عکس‌های این دسته", "Photos in this category"),
        ["LoadingCovers"] = ("در حال آوردن عکس دسته‌ها...", "Loading category photos..."),
        ["GalleryTitle"] = ("گالری تصاویر", "Wallpaper gallery"),
        ["Search"] = ("جست‌وجو", "Search"),
        ["Online"] = ("آنلاین", "Online"),
        ["Favorites"] = ("علاقه‌مندی‌ها", "Favorites"),
        ["History"] = ("تاریخچه", "History"),
        ["Downloaded"] = ("دانلودشده", "Downloaded"),
        ["Refresh"] = ("تازه‌سازی", "Refresh"),
        ["PrevPage"] = ("صفحه قبل", "Previous page"),
        ["NextPage"] = ("صفحه بعد", "Next page"),
        ["Apply"] = ("اعمال", "Apply"),
        ["MonitorsHint"] = ("چیدمان تصویر برای هر نمایشگر", "Layout wallpapers across displays"),
        ["SameOnAll"] = ("یک تصویر برای همه", "Same image on all"),
        ["Independent"] = ("تصویر جدا برای هر مانیتور", "Different image per monitor"),
        ["Span"] = ("تصویر گسترده", "Span across monitors"),
        ["DetectAgain"] = ("شناسایی دوباره", "Detect again"),
        ["ApplyOnMonitor"] = ("اعمال روی این مانیتور", "Apply on this monitor"),
        ["CurrentImage"] = ("تصویر فعلی", "Current image"),
        ["DownloadSpace"] = ("فضای دانلود", "Download space"),
        ["Cache"] = ("کش", "Cache"),
        ["TodayNet"] = ("اینترنت امروز", "Today's network"),
        ["OpenFolder"] = ("باز کردن پوشه", "Open folder"),
        ["ClearCache"] = ("پاک کردن کش", "Clear cache"),
        ["Collections"] = ("مجموعه‌ها", "Collections"),
        ["CreateCollection"] = ("ساخت مجموعه", "Create collection"),
        ["Images"] = ("تصویر", "images"),
        ["View"] = ("مشاهده", "View"),
        ["AddCurrent"] = ("افزودن تصویر فعلی", "Add current image"),
        ["Delete"] = ("حذف", "Delete"),
        ["Appearance"] = ("ظاهر و اجرا", "Appearance and startup"),
        ["Theme"] = ("پوسته", "Theme"),
        ["Language"] = ("زبان", "Language"),
        ["CloseToTray"] = ("با بستن پنجره در System Tray بماند", "Keep running in the tray when the window closes"),
        ["StartWithWindows"] = ("اجرا همراه با ویندوز", "Start with Windows"),
        ["StartMinimized"] = ("شروع به‌صورت کمینه در Tray", "Start minimized to the tray"),
        ["AutoChangeSection"] = ("تغییر خودکار", "Automatic change"),
        ["AutoChangeEnabled"] = ("فعال بودن تغییر خودکار", "Automatic change enabled"),
        ["ActiveHours"] = ("ساعت شروع و پایان، مثلاً 08:00 و 23:00. خالی یعنی تمام روز.", "Start and end time, e.g. 08:00 and 23:00. Empty means all day."),
        ["ImageQuality"] = ("تصویر و کیفیت", "Image and quality"),
        ["DefaultFit"] = ("حالت نمایش پیش‌فرض", "Default fit mode"),
        ["MinResolution"] = ("حداقل رزولوشن", "Minimum resolution"),
        ["AspectRatio"] = ("نسبت تصویر", "Aspect ratio"),
        ["AnimateWallpaper"] = ("انیمیشن هنگام تغییر والپیپر", "Animate wallpaper changes"),
        ["AnimationDuration"] = ("مدت انیمیشن (میلی‌ثانیه)", "Animation duration (ms)"),
        ["DownloadCache"] = ("دانلود و کش", "Downloads and cache"),
        ["DownloadWhenApplied"] = ("دانلود والپیپر هنگام اعمال", "Download wallpaper when applied"),
        ["SavePath"] = ("مسیر ذخیره تصاویر", "Save folder"),
        ["Browse"] = ("انتخاب", "Browse"),
        ["CacheLimit"] = ("سقف کش (مگابایت)", "Cache limit (MB)"),
        ["BandwidthLimit"] = ("سقف اینترنت روزانه، صفر یعنی نامحدود", "Daily bandwidth limit, 0 means unlimited"),
        ["Sources"] = ("منابع تصویر", "Image sources"),
        ["NasaSpace"] = ("NASA Images برای دسته فضا", "NASA Images for the Space category"),
        ["WikimediaSource"] = ("ویکی‌مدیا کامنز، تصاویر آزاد", "Wikimedia Commons free images"),
        ["PicsumSource"] = ("Picsum برای وقتی سرویس‌های دیگر خالی باشند", "Picsum fallback when other sources are empty"),
        ["LocalFolder"] = ("پوشه محلی", "Local folder"),
        ["BrowseFolder"] = ("انتخاب پوشه", "Choose folder"),
        ["ApiKey"] = ("کلید API اختیاری Wallhaven", "Optional Wallhaven API key"),
        ["SaveSettings"] = ("ذخیره تنظیمات", "Save settings"),
        ["ApplyThis"] = ("اعمال این تصویر", "Apply this image"),
        ["Close"] = ("بستن", "Close"),
        ["Ready"] = ("آماده", "Ready"),
        ["Soon"] = ("به‌زودی", "Soon"),
        ["Paused"] = ("متوقف", "Paused"),
        ["Saved"] = ("تصویر ذخیره شد", "Image saved"),
        ["SettingsSaved"] = ("تنظیمات ذخیره شد", "Settings saved"),
        ["CacheCleared"] = ("کش پاک شد", "Cache cleared"),
        ["PickImageFirst"] = ("ابتدا یک تصویر انتخاب کنید", "Select an image first"),
        ["AddedToCollection"] = ("به مجموعه اضافه شد", "Added to collection"),
        ["LoadingGallery"] = ("در حال بارگذاری گالری...", "Loading gallery..."),
        ["NoImages"] = ("تصویری پیدا نشد", "No images found"),
        ["ImageCount"] = ("تصویر", "images"),
        ["OneMonitor"] = ("یک نمایشگر شناسایی شد", "One display detected"),
        ["ManyMonitors"] = ("نمایشگر شناسایی شد", "displays detected"),
        ["ActionFailed"] = ("عملیات انجام نشد. جزئیات در فایل گزارش ذخیره شد.", "The action failed. Details were written to the log."),
        ["TrayKept"] = ("برنامه در پس‌زمینه فعال ماند.", "Wall is still running in the background."),
        ["ShowApp"] = ("نمایش برنامه", "Show Wall"),
        ["NextWallpaper"] = ("والپیپر بعدی", "Next wallpaper"),
        ["PrevWallpaper"] = ("والپیپر قبلی", "Previous wallpaper"),
        ["ToggleAuto"] = ("توقف / ادامه", "Pause / resume"),
        ["Exit"] = ("خروج", "Exit"),
        ["StatusPaused"] = ("تغییر خودکار متوقف است", "Automatic change is paused"),
        ["StatusScheduled"] = ("زمان‌بندی فعال است", "Schedule is active"),
        ["StatusNoPrevious"] = ("تصویر قبلی در تاریخچه نیست", "No previous wallpaper in history"),
        ["StatusFetching"] = ("در حال دریافت تصویر...", "Fetching image..."),
        ["StatusApplying"] = ("در حال اعمال والپیپر...", "Applying wallpaper..."),
        ["StatusUpdated"] = ("والپیپر به‌روز شد", "Wallpaper updated"),
        ["StatusFailed"] = ("تغییر والپیپر ناموفق بود", "Wallpaper change failed"),
        ["NetworkError"] = ("ارتباط با سرویس برقرار نشد. اتصال اینترنت را بررسی کنید.", "Could not reach the service. Check your internet connection."),
        ["RateLimited"] = ("محدودیت تعداد درخواست سرویس فعال شد. کمی بعد دوباره تلاش کنید.", "The service rate limit was hit. Try again shortly."),
        ["AccessDenied"] = ("دسترسی به سرویس رد شد. کلید API را بررسی کنید.", "Access was denied. Check the API key."),
        ["BadResponse"] = ("سرویس پاسخ نامعتبر داد", "The service returned an invalid response"),
        ["TempLimited"] = ("سرویس موقتاً محدود شده است.", "The service is temporarily limited."),
        ["InvalidPath"] = ("مسیر تصویر معتبر نیست.", "The image path is invalid."),
        ["BandwidthFull"] = ("سقف مصرف اینترنت روزانه پر شده است.", "The daily bandwidth limit has been reached."),
        ["PrimaryMonitor"] = ("نمایشگر اصلی", "Primary display"),
        ["Manual"] = ("تغییر دستی", "Manual"),
        ["Every1m"] = ("هر ۱ دقیقه", "Every 1 minute"),
        ["Every5m"] = ("هر ۵ دقیقه", "Every 5 minutes"),
        ["Every15m"] = ("هر ۱۵ دقیقه", "Every 15 minutes"),
        ["Every30m"] = ("هر ۳۰ دقیقه", "Every 30 minutes"),
        ["Every1h"] = ("هر ۱ ساعت", "Every 1 hour"),
        ["Every3h"] = ("هر ۳ ساعت", "Every 3 hours"),
        ["Every6h"] = ("هر ۶ ساعت", "Every 6 hours"),
        ["Every12h"] = ("هر ۱۲ ساعت", "Every 12 hours"),
        ["Every24h"] = ("هر ۲۴ ساعت", "Every 24 hours"),
        ["ThemeDark"] = ("تیره", "Dark"),
        ["ThemeLight"] = ("روشن", "Light"),
        ["ThemeSystem"] = ("مطابق ویندوز", "System"),
        ["FitFill"] = ("پر کردن", "Fill"),
        ["FitFit"] = ("جا شدن", "Fit"),
        ["FitStretch"] = ("کشیده", "Stretch"),
        ["FitCenter"] = ("وسط", "Center"),
        ["LangFa"] = ("فارسی", "Persian"),
        ["LangEn"] = ("انگلیسی", "English"),
        ["AlreadyRunning"] = ("Wall از قبل در حال اجراست. پنجره فعلی نمایش داده شد.", "Wall is already running. The existing window was brought forward."),
        ["SetAsBackground"] = ("تنظیم به‌عنوان پس‌زمینه خودکار", "Set as automatic background"),
        ["BackgroundSet"] = ("این دسته پس‌زمینه شد و خودکار عوض می‌شود", "This category is now the rotating desktop background"),
        ["SourceFrom"] = ("منبع", "Source"),
        ["LoadingMore"] = ("در حال آوردن عکس‌های بیشتر...", "Loading more photos..."),
        ["ScrollHint"] = ("برای دیدن عکس‌های بیشتر اسکرول کنید", "Scroll to load more photos"),
        ["PhotoSources"] = ("عکس‌ها از این سایت‌ها می‌آیند", "Photos come from these sites"),
        ["StatsTitle"] = ("آمار برنامه", "App statistics"),
        ["CpuUsage"] = ("پردازنده", "CPU"),
        ["RamUsage"] = ("حافظه", "Memory"),
        ["ChangeCount"] = ("تعداد تعویض عکس", "Wallpaper changes"),
        ["FavoriteCount"] = ("علاقه‌مندی‌ها", "Favorites"),
        ["MostApplied"] = ("بیشتر این عکس‌ها عوض شده‌اند", "Most applied wallpapers"),
        ["LikedPhotos"] = ("عکس‌هایی که دوست داشتیم", "Photos we liked"),
        ["CategoryChart"] = ("دسته‌هایی که بیشتر استفاده شده‌اند", "Most used categories"),
        ["FilterAll"] = ("همه دسته‌ها", "All categories"),
        ["FilterDual"] = ("دو مانیتور", "Dual monitor"),
        ["FilterAnime"] = ("انیمیشنی", "Animated"),
        ["Unknown"] = ("نامشخص", "Unknown"),
        ["LoadMoreCategories"] = ("برای دیدن دسته‌های بیشتر اسکرول کنید", "Scroll to load more categories"),
        ["StartingApp"] = ("در حال آماده‌سازی برنامه...", "Preparing Wall..."),
        ["LoadingData"] = ("در حال بارگذاری...", "Loading..."),
        ["Colors"] = ("رنگ پس‌زمینه", "Solid colors"),
        ["ColorsHint"] = ("رنگ ساده یا گرادیان انتخاب کنید و مستقیم پس‌زمینه دسکتاپ بگذارید", "Pick a solid color or gradient and apply it as your desktop background"),
        ["SolidColors"] = ("رنگ‌های ساده", "Solid colors"),
        ["GradientColors"] = ("گرادیان‌های آماده", "Gradients"),
        ["CustomColor"] = ("رنگ دلخواه", "Custom color"),
        ["PrimaryColor"] = ("رنگ اول (مثلاً #10B981)", "Primary color (e.g. #10B981)"),
        ["SecondColor"] = ("رنگ دوم برای گرادیان (اختیاری)", "Second color for gradient (optional)"),
        ["ApplySolid"] = ("اعمال رنگ ساده", "Apply solid color"),
        ["ApplyGradient"] = ("اعمال گرادیان", "Apply gradient"),
        ["ColorApplied"] = ("رنگ پس‌زمینه اعمال شد", "Color background applied"),
        ["LoadMore"] = ("بارگذاری عکس‌های بیشتر", "Load more photos"),
        ["Donate"] = ("حمایت", "Donate")
    };

    private string _language = "fa";

    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler? LanguageChanged;

    public string Language
    {
        get => _language;
        set
        {
            var next = string.Equals(value, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "fa";
            if (_language == next)
                return;
            _language = next;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsRtl)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Flow)));
            LanguageChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public bool IsFa => Language == "fa";
    public bool IsRtl => IsFa;
    public System.Windows.FlowDirection Flow => IsRtl
        ? System.Windows.FlowDirection.RightToLeft
        : System.Windows.FlowDirection.LeftToRight;

    public string this[string key] => T(key);

    public string T(string key)
    {
        if (!_map.TryGetValue(key, out var pair))
            return key;
        return IsFa ? pair.Fa : pair.En;
    }

    public static string Translate(string key) => Current.T(key);
}
