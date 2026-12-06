// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Globalization;
using System.Windows.Data;

namespace System.Windows.Controls;

[Localizability(LocalizationCategory.NeverLocalize)]
public sealed class BooleanToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var bValue = false;
        if (value is bool)
        {
            bValue = (bool)value;
        }
        else if (value is bool?)
        {
            var tmp = (bool?)value;
            bValue = tmp ?? false;
        }

        return bValue ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is Visibility) return (Visibility)value == Visibility.Visible;

        return false;
    }
}