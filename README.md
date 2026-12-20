# Wall

مدیر والپیپر پویا برای ویندوز. برنامه تصاویر باکیفیت را از سرویس‌های آنلاین می‌گیرد، روی یک یا چند مانیتور اعمال می‌کند و در پس‌زمینه با مصرف منابع پایین کار می‌کند.

## انتخاب تکنولوژی

- **زبان و UI:** C# و WPF روی .NET 8
- **چرا این انتخاب:** دسترسی مستقیم به APIهای ویندوز، System Tray، چندمانیتوره، و مصرف RAM/CPU کمتر از Electron
- **ذخیره داده:** JSON برای تنظیمات، SQLite برای تاریخچه/علاقه‌مندی/دانلود
- **کلید API:** رمزنگاری با Windows DPAPI در سطح کاربر جاری

## معماری

```
UI (WPF / MVVM)
  └── ViewModels
        └── Core
              ├── Providers   Wallhaven / NASA / Local folder
              ├── Services    Cache, Download, Scheduler, Wallpaper engine
              └── Native      IDesktopWallpaper
```

افزودن سرویس جدید فقط با پیاده‌سازی `IWallpaperProvider` و ثبت آن در `ProviderRegistry` انجام می‌شود.

## منابع تصویر

| سرویس | نقش | کلید |
| --- | --- | --- |
| Wallhaven | منبع اصلی والپیپر، فیلتر رزولوشن و نسبت تصویر | اختیاری |
| NASA Images | تصاویر عمومی دامنه برای دسته فضا | لازم نیست |
| پوشه محلی | تصاویر خود کاربر | لازم نیست |

Unsplash و Pexels عمداً منبع پیش‌فرض نیستند؛ شرایط استفاده آن‌ها ساخت اپ والپیپر را محدود می‌کند.

## تغییر والپیپر و چند مانیتور

- شناسایی مانیتورها با `IDesktopWallpaper` و در صورت نیاز `Screen.AllScreens`
- حالت‌های Fill / Fit / Stretch / Center با پیش‌رندر تصویر برای هر مانیتور
- حالت Span یک بوم مشترک روی دسکتاپ مجازی می‌سازد
- ویندوز فقط یک Position سراسری دارد؛ برای تصویر جدا روی هر مانیتور، تصاویر از پیش آماده‌شده روی یک بوم Span چیده می‌شوند
- انیمیشن Fade/Crossfade با پنجره پوششی کوتاه انجام می‌شود؛ API رسمی والپیپر انیمیشن قابل‌تنظیم ندارد
- والپیپر متحرک در معماری با `ILiveWallpaperProvider` برای آینده در نظر گرفته شده است

## محدودیت‌های ویندوز

- انیمیشن بومی تغییر والپیپر قابل کنترل دقیق نیست و به تنظیمات انیمیشن ویندوز وابسته است
- Position تصویر برای همه مانیتورها مشترک است
- والپیپر ویدیویی API پایدار رسمی ندارد و باید جداگانه روی WorkerW پیاده شود

## اجرا

```powershell
dotnet run --project src\Wall\Wall.csproj
```

## انتشار و نصب

```powershell
powershell -ExecutionPolicy Bypass -File scripts\publish.ps1
powershell -ExecutionPolicy Bypass -File dist\Wall\Install-Wall.ps1
```

حذف:

```powershell
powershell -ExecutionPolicy Bypass -File "$env:LOCALAPPDATA\Programs\Wall\Uninstall-Wall.ps1"
```

داده‌های برنامه در `%LOCALAPPDATA%\Wall` ذخیره می‌شود. گزارش‌ها در `%LOCALAPPDATA%\Wall\logs` هستند.
