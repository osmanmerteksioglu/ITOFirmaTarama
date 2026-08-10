using System.Globalization;
using System.Windows;

namespace ITOFirmaTarama;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // Türkçe karakterlerin (İ/i, I/ı) arama ve sıralamada doğru çalışması için
        var tr = CultureInfo.GetCultureInfo("tr-TR");
        CultureInfo.CurrentCulture = tr;
        CultureInfo.CurrentUICulture = tr;
        CultureInfo.DefaultThreadCurrentCulture = tr;
        CultureInfo.DefaultThreadCurrentUICulture = tr;

        base.OnStartup(e);
    }
}
