using System;
using System.Globalization;
using System.Windows.Data;

namespace Haunt.App.Converters;

/// <summary>true ↔ false. Нужен, чтобы кнопка-шестерёнка не открывала панель заново тем же кликом, которым её закрыли.</summary>
public sealed class InverseBooleanConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is bool flag ? !flag : value;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => value is bool flag ? !flag : value;
}
