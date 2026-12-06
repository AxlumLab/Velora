// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Used to show or hide arrow buttons in scrolling menus.
//

using System.Globalization;
using System.Windows.Data;
using MS.Internal;

namespace System.Windows.Controls;

public sealed class MenuScrollingVisibilityConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        //
        // Parameter Validation
        //
        if (parameter == null ||
            values == null ||
            values.Length != 4 ||
            values[0] is not Visibility ||
            values[1] is not double ||
            values[2] is not double ||
            values[3] is not double)
            return DependencyProperty.UnsetValue;

        if (parameter is not double and not string) return DependencyProperty.UnsetValue;

        //
        // Conversion
        //

        // If the scroll bar should be visible, then so should our buttons
        var computedVerticalScrollBarVisibility = (Visibility)values[0];
        if (computedVerticalScrollBarVisibility == Visibility.Visible)
        {
            double target;

            if (parameter is string)
                target = double.Parse((string)parameter, NumberFormatInfo.InvariantInfo);
            else
                target = (double)parameter;

            var verticalOffset = (double)values[1];
            var extentHeight = (double)values[2];
            var viewportHeight = (double)values[3];

            if (extentHeight != viewportHeight) // Avoid divide by 0
            {
                // Calculate the percent so that we can see if we are near the edge of the range
                var percent = Math.Min(100.0, Math.Max(0.0, verticalOffset * 100.0 / (extentHeight - viewportHeight)));

                if (DoubleUtil.AreClose(percent, target))
                    // We are at the end of the range, so no need for this button to be shown
                    return Visibility.Collapsed;
            }

            return Visibility.Visible;
        }

        return Visibility.Collapsed;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        return [Binding.DoNothing];
    }
}