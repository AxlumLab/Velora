// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace Microsoft.Windows.Themes
{
    public class ProgressBarBrushConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values == null ||
                values.Length < 4 ||
                values[0] is not Brush brush ||
                values[1] is not bool isIndeterminate ||
                values[2] is not double width ||
                values[3] is not double height)
            {
                return null;
            }

            if (width <= 0.0 || double.IsInfinity(width) || double.IsNaN(width) ||
                height <= 0.0 || double.IsInfinity(height) || double.IsNaN(height))
            {
                return null;
            }

            double blockWidth = 6.0;
            double blockGap = 2.0;
            double blockTotal = blockWidth + blockGap;

            DrawingGroup drawingGroup = new DrawingGroup();
            using (DrawingContext dc = drawingGroup.Open())
            {
                int count = isIndeterminate
                    ? Math.Max(1, (int)Math.Ceiling(width / blockTotal))
                    : Math.Max(1, (int)Math.Floor(width / blockTotal));

                for (int i = 0; i < count; i++)
                {
                    double x = i * blockTotal;
                    dc.DrawRectangle(brush, null, new Rect(x, 0.0, blockWidth, height));
                }
            }

            DrawingBrush drawingBrush = new DrawingBrush(drawingGroup)
            {
                Viewport = new Rect(0, 0, blockTotal, height),
                ViewportUnits = BrushMappingMode.Absolute,
                TileMode = TileMode.Tile,
                Stretch = Stretch.None
            };
            return drawingBrush;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            return null;
        }
    }
}
