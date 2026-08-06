using System.Globalization;
using ASCIIWallpaperStudio.Core.Models;
using Avalonia.Data.Converters;

namespace ASCIIWallpaperStudio.App.Converters;

public sealed class ColorModeDisplayConverter : IValueConverter
{
    public static readonly ColorModeDisplayConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        ColorMode.Rgb => "RGB",
        ColorMode mode => mode.ToString(),
        _ => value,
    };

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
