// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Used to create a Gap in the Border for GroupBox style
//

using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;

namespace System.Windows.Controls;

public class BorderGapMaskConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        //
        // Parameter Validation
        //
        if (parameter == null ||
            values == null ||
            values.Length != 3 ||
            values[0] is not double ||
            values[1] is not double ||
            values[2] is not double)
            return DependencyProperty.UnsetValue;

        if (parameter is not double and not string) return DependencyProperty.UnsetValue;

        //
        // Conversion
        //

        var headerWidth = (double)values[0];
        var borderWidth = (double)values[1];
        var borderHeight = (double)values[2];

        // Doesn't make sense to have a Grid
        // with 0 as width or height
        if (borderWidth == 0
            || borderHeight == 0)
            return null;

        // Width of the line to the left of the header
        // to be used to set the width of the first column of the Grid
        double lineWidth;
        if (parameter is string)
            lineWidth = double.Parse((string)parameter, NumberFormatInfo.InvariantInfo);
        else
            lineWidth = (double)parameter;

        Grid grid = new()
        {
            Width = borderWidth,
            Height = borderHeight
        };
        ColumnDefinition colDef1 = new();
        ColumnDefinition colDef2 = new();
        ColumnDefinition colDef3 = new();
        colDef1.Width = new GridLength(lineWidth);
        colDef2.Width = new GridLength(headerWidth);
        colDef3.Width = new GridLength(1, GridUnitType.Star);
        grid.ColumnDefinitions.Add(colDef1);
        grid.ColumnDefinitions.Add(colDef2);
        grid.ColumnDefinitions.Add(colDef3);
        RowDefinition rowDef1 = new();
        RowDefinition rowDef2 = new();
        rowDef1.Height = new GridLength(borderHeight / 2);
        rowDef2.Height = new GridLength(1, GridUnitType.Star);
        grid.RowDefinitions.Add(rowDef1);
        grid.RowDefinitions.Add(rowDef2);

        Rectangle rectColumn1 = new();
        Rectangle rectColumn2 = new();
        Rectangle rectColumn3 = new();
        rectColumn1.Fill = Brushes.Black;
        rectColumn2.Fill = Brushes.Black;
        rectColumn3.Fill = Brushes.Black;

        Grid.SetRowSpan(rectColumn1, 2);
        Grid.SetRow(rectColumn1, 0);
        Grid.SetColumn(rectColumn1, 0);

        Grid.SetRow(rectColumn2, 1);
        Grid.SetColumn(rectColumn2, 1);

        Grid.SetRowSpan(rectColumn3, 2);
        Grid.SetRow(rectColumn3, 0);
        Grid.SetColumn(rectColumn3, 2);

        grid.Children.Add(rectColumn1);
        grid.Children.Add(rectColumn2);
        grid.Children.Add(rectColumn3);

        return new VisualBrush(grid);
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        return [Binding.DoNothing];
    }
}