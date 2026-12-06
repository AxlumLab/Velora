// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Convert between index and a list of values.
//

using System.Collections;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Markup;

namespace System.Windows.Controls;

[ContentProperty("Values")]
public class AlternationConverter : IValueConverter
{
    private readonly List<object> _values = new();
    public IList Values => _values;

    public object Convert(object o, Type targetType, object parameter, CultureInfo culture)
    {
        if (_values.Count > 0 && o is int)
        {
            var index = (int)o % _values.Count;
            if (index < 0) // Adjust for incorrect definition of the %-operator for negative arguments.
                index += _values.Count;
            return _values[index];
        }

        return DependencyProperty.UnsetValue;
    }

    public object ConvertBack(object o, Type targetType, object parameter, CultureInfo culture)
    {
        return _values.IndexOf(o);
    }
}