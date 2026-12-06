// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Contains the ZoomPercentageConverter: TypeConverter for the
//                ZoomPercentage property of DocumentViewer.
//

using System.Globalization;
using System.Windows.Data;

namespace System.Windows.Documents;

public sealed class ZoomPercentageConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        // Check if the targetType has been defined correctly.
        if (targetType == null) return DependencyProperty.UnsetValue;

        // Ensure that the value given is a double.
        if (value is not null
            and double)
        {
            var percent = (double)value;

            // If string requested, format string.
            // If object is requested, then return a formated string.  This covers cases
            // similar to ButtonBase.CommandParameter, etc.
            if (targetType == typeof(string) || targetType == typeof(object))
            {
                // Check that value is a valid double.
                if (double.IsNaN(percent) || double.IsInfinity(percent)) return DependencyProperty.UnsetValue;

                // Ensure output string is formatted to current globalization standards.
                return $"{percent:0.##}%";
            }

            // If double requested, return direct value.

            if (targetType == typeof(double)) return percent;
        }

        return DependencyProperty.UnsetValue;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (targetType == typeof(double) && value != null)
        {
            var zoomValue = 0.0;
            var isValidArg = false;

            // If value an int, then cast
            if (value is int)
            {
                zoomValue = (int)value;
                isValidArg = true;
            }
            // If value is a double, then cast
            else if (value is double)
            {
                zoomValue = (double)value;
                isValidArg = true;
            }
            // If value is a string, then parse
            else if (value is string zoomString) // Remove whitespace on either end of the string.
            {
                try
                {
                    if (culture != null && !string.IsNullOrEmpty(zoomString))
                    {
                        zoomString = ((string)value).Trim();

                        // If this is not a neutral culture attempt to remove the percent symbol.
                        if (!culture.IsNeutralCulture && zoomString.Length > 0 && culture.NumberFormat != null)
                            // This will strip the percent sign (if it exists) depending on the culture information.
                            switch (culture.NumberFormat.PercentPositivePattern)
                            {
                                case 0: // n %
                                case 1: // n%
                                    // Remove the last character if it is a percent sign
                                    if (zoomString.Length - 1 == zoomString.LastIndexOf(
                                            culture.NumberFormat.PercentSymbol,
                                            StringComparison.CurrentCultureIgnoreCase))
                                        zoomString = zoomString[..^1];
                                    break;
                                case 2: // %n
                                    // Remove the first character if it is a percent sign.
                                    if (0 == zoomString.IndexOf(
                                            culture.NumberFormat.PercentSymbol,
                                            StringComparison.CurrentCultureIgnoreCase))
                                        zoomString = zoomString[1..];
                                    break;
                            }

                        // If this conversion throws then the string wasn't a valid zoom value.
                        zoomValue = System.Convert.ToDouble(zoomString, culture);
                        isValidArg = true;
                    }
                }

                // Catch only the expected parse exceptions
                catch (ArgumentOutOfRangeException)
                {
                }
                catch (ArgumentNullException)
                {
                }
                catch (FormatException)
                {
                }
                catch (OverflowException)
                {
                }
            }

            // Argument wasn't a valid percent, set error value.
            if (!isValidArg) return DependencyProperty.UnsetValue;
            return zoomValue;
        }
        // Requested type is not supported.

        return DependencyProperty.UnsetValue;
    }
}