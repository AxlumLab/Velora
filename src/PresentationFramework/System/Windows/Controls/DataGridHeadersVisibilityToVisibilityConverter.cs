// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Globalization;
using System.Windows.Data;

namespace System.Windows.Controls;

[Localizability(LocalizationCategory.NeverLocalize)]
internal sealed class DataGridHeadersVisibilityToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var visible = false;

        if (value is DataGridHeadersVisibility && parameter is DataGridHeadersVisibility)
        {
            var valueAsDataGridHeadersVisibility = (DataGridHeadersVisibility)value;
            var parameterAsDataGridHeadersVisibility = (DataGridHeadersVisibility)parameter;

            switch (valueAsDataGridHeadersVisibility)
            {
                case DataGridHeadersVisibility.All:
                    visible = true;
                    break;
                case DataGridHeadersVisibility.Column:
                    visible = parameterAsDataGridHeadersVisibility is DataGridHeadersVisibility.Column or
                        DataGridHeadersVisibility.None;
                    break;
                case DataGridHeadersVisibility.Row:
                    visible = parameterAsDataGridHeadersVisibility is DataGridHeadersVisibility.Row or
                        DataGridHeadersVisibility.None;
                    break;
            }
        }

        if (targetType == typeof(Visibility)) return visible ? Visibility.Visible : Visibility.Collapsed;

        return DependencyProperty.UnsetValue;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}