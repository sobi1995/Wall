<div align="center">

# Wall — مدیر والپیپر پویا برای ویندوز

**یک مدیر والپیپر مدرن، سبک و دوزبانه (فارسی / انگلیسی) برای ویندوز با پشتیبانی از چند مانیتور، دسته‌بندی‌های متنوع، رنگ‌های ساده و گرادیانت و تغییر خودکار روزانه بدون تکرار.**

[![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![WPF](https://img.shields.io/badge/UI-WPF%20Windows-0078D4?logo=windows&logoColor=white)](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/)
[![License](https://img.shields.io/badge/Platform-Windows%2010%2F11-10B981)](#)
[![Donate](https://img.shields.io/badge/Donate-Coffeete-FF813F?logo=buy-me-a-coffee&logoColor=white)](https://coffeete.ir/sobhan)

</div>

---

## پیش‌نمایش برنامه

<p align="center">
  <img src="docs/screenshots/colors.png" alt="Wall App - Solid Colors & Gradient Wallpaper" width="900" />
</p>

---

## ویژگی‌های کلیدی

- **تصاویر باکیفیت بالا (Full HD / 4K / Ultrawide):** در جستجو و دسته‌بندی‌ها فقط تصاویر با رزولوشن حداقل `1920x1080` (و برای دو مانیتور حداقل `2560x1080`) دریافت و نمایش داده می‌شوند.
- **بیش از ۱۰۰ دسته‌بندی موضوعی با بارگذاری تدریجی (Infinite Scroll):** شامل فیلترهای اختصاصی **دو مانیتور (Dual Monitor)** و **انیمه / انیمیشن (Anime)** همراه با بارگذاری خودکار عکس‌های بیشتر هنگام اسکرول.
- **پشتیبانی واقعی از دو مانیتور (Span):** تصاویر دو مانیتوره به‌صورت یکپارچه روی هر دو صفحه پخش می‌شوند (نه تکرار یک عکس روی هر دو مانیتور).
- **تغییر خودکار هوشمند بدون تکرار:** می‌توانید هر دسته‌بندی را به‌عنوان پس‌زمینه‌ی چرخشی انتخاب کنید؛ برنامه تاریخچه عکس‌های اعمال‌شده را در SQLite نگه می‌دارد و هر روز تصاویر جدید و غیرتکراری دریافت می‌کند.
- **پس‌زمینه رنگ ساده و گرادیانت (Solid Colors & Gradients):** انتخاب از بین رنگ‌ها و گرادیانت‌های آماده یا ساخت رنگ دلخواه با کد Hex و اعمال آن با کیفیت `4K` (`3840x2160`).
- **داشبورد آماری و گرافیکی:** نمایش لحظه‌ای مصرف CPU و RAM برنامه، تعداد دفعات تغییر والپیپر، تعداد علاقه‌مندی‌ها، نمودار دسته‌بندی‌های پرکاربرد و منابع دریافت تصویر.
- **دوزبانه (فارسی و انگلیسی) با فونت وزیر:** تغییر سریع زبان از نوار بالایی برنامه، چیدمان راست‌به‌چپ (RTL) برای فارسی با فونت **Vazir** و پشتیبانی از تم تاریک و روشن.
- **سبک و بومی ویندوز:** ساخته شده با WPF و .NET 8، همراه با اجرای پس‌زمینه در System Tray و مصرف بسیار پایین منابع نسبت به برنامه‌های Electron.

---

## منابع دریافت تصویر

| منبع | کاربرد | نیاز به کلید API |
| --- | --- | --- |
| **Wallhaven** | منبع اصلی والپیپرهای HD / 4K، فیلتر رزولوشن، انیمه و Ultrawide | اختیاری |
| **Wikimedia Commons** | تصاویر باکیفیت و آزاد در موضوعات متنوع | ندارد |
| **NASA Images** | تصاویر فضایی و نجومی باکیفیت | ندارد |
| **پوشه محلی (Local Folder)** | استفاده از تصاویر شخصی کاربر | ندارد |

> افزودن منبع جدید تنها با پیاده‌سازی اینترفیس `IWallpaperProvider` و ثبت آن در `ProviderRegistry` انجام می‌شود.

---

## معماری پروژه

```text
src/Wall/
├── Core/
│   ├── Models/         # مدل‌ها (WallpaperItem, SearchQuery, AppSettings, WallpaperCategory)
│   ├── Native/         # ارتباط مستقیم با COM و IDesktopWallpaper ویندوز
│   ├── Providers/      # ارائه‌دهندگان تصویر (Wallhaven, Wikimedia, NASA, Picsum, Local)
│   └── Services/       # Scheduler, WallpaperEngine, ImageComposer, LibraryStore (SQLite), Cache
├── Themes/             # تم تاریک (Dark.xaml)، روشن (Light.xaml) و استایل کنترل‌ها
├── Ui/                 # سیستم دوزبانه (Loc.cs)، فونت وزیر (FontManager.cs) و مبدل‌ها
├── ViewModels/         # لایه MVVM با CommunityToolkit.Mvvm
└── MainWindow.xaml     # رابط کاربری واکنش‌گرا (Responsive)
```

---

## پیش‌نیازها و نحوه اجرا

### پیش‌نیازها
- **Windows 10 / 11**
- **[.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)**

### کلون و اجرا
```bash
git clone https://github.com/<your-username>/wall.git
cd wall
dotnet build src/Wall/Wall.csproj -c Release
dotnet run --project src/Wall/Wall.csproj
```

### ساخت نسخه قابل انتشار (Publish)
```bash
dotnet publish src/Wall/Wall.csproj -c Release -r win-x64 --self-contained false
```

---

## تکنولوژی‌ها

- **C# / .NET 8 (WPF)**
- **CommunityToolkit.Mvvm** برای معماری MVVM
- **Microsoft.Data.Sqlite** برای ذخیره تاریخچه، علاقه‌مندی‌ها، دانلودها و آمار
- **Windows `IDesktopWallpaper` COM API** برای اعمال دقیق والپیپر روی یک یا چند مانیتور
- **Windows DPAPI** برای نگهداری امن کلیدهای API در سطح کاربر

---

## حمایت از پروژه (Donate)

اگر این برنامه برایتان مفید بوده است، می‌توانید از توسعه آن حمایت کنید:

<p align="center">
  <a href="https://coffeete.ir/sobhan">
    <img src="https://img.shields.io/badge/حمایت_مالی_در_کافیته-coffeete.ir%2Fsobhan-10B981?style=for-the-badge&logo=buy-me-a-coffee&logoColor=white" alt="Donate on Coffeete" />
  </a>
</p>
