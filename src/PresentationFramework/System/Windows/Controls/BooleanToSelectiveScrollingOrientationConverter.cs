// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Globalization;
using System.Windows.Data;

namespace System.Windows.Controls;

[Localizability(LocalizationCategory.NeverLocalize)]
internal sealed class BooleanToSelectiveScrollingOrientationConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool && parameter is SelectiveScrollingOrientation)
        {
            var valueAsBool = (bool)value;
            var parameterSelectiveScrollingOrientation = (SelectiveScrollingOrientation)parameter;

            if (valueAsBool) return parameterSelectiveScrollingOrientation;
        }

        return SelectiveScrollingOrientation.Both;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}