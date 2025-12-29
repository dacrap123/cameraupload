using System;
using System.Globalization;
using System.Windows.Data;
using PhotoCardImporter.Utilities;

namespace PhotoCardImporter.Converters;

public sealed class ByteSizeConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is long l)
            return FormatHelpers.FormatBytes(l);
        if (value is int i)
            return FormatHelpers.FormatBytes(i);
        return "0 B";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => System.Windows.Data.Binding.DoNothing;
}
