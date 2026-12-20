using System.Windows.Media;
using Application = System.Windows.Application;
using FontFamily = System.Windows.Media.FontFamily;

namespace Wall.Ui;

public static class FontManager
{
    public static void Apply(bool persian)
    {
        var family = persian
            ? new FontFamily(new Uri("pack://application:,,,/"), "./Assets/Fonts/#Vazir")
            : new FontFamily("Segoe UI, Tahoma");

        var app = Application.Current;
        if (app is null)
            return;

        app.Resources["AppFont"] = family;
        if (app.MainWindow is not null)
            app.MainWindow.FontFamily = family;
    }
}
