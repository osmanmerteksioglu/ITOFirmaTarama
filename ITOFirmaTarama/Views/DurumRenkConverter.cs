using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using ITOFirmaTarama.Models;

namespace ITOFirmaTarama.Views;

public class DurumRenkConverter : IValueConverter
{
    public static readonly DurumRenkConverter Instance = new();

    private static readonly SolidColorBrush Faal = new(Color.FromRgb(0x3C, 0x9D, 0x5C));
    private static readonly SolidColorBrush Askida = new(Color.FromRgb(0xD9, 0x53, 0x4F));

    public object Convert(object? value, Type targetType, object parameter, CultureInfo culture)
        => value is CompanyStatus.Askida ? Askida : Faal;

    public object ConvertBack(object? value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
