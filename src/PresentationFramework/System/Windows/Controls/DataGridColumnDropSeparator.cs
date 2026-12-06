// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

internal class DataGridColumnDropSeparator : Separator
{
    static DataGridColumnDropSeparator()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(DataGridColumnDropSeparator),
            new FrameworkPropertyMetadata(DataGridColumnHeader.ColumnHeaderDropSeparatorStyleKey));

        WidthProperty.OverrideMetadata(
            typeof(DataGridColumnDropSeparator),
            new FrameworkPropertyMetadata(null, OnCoerceWidth));

        HeightProperty.OverrideMetadata(
            typeof(DataGridColumnDropSeparator),
            new FrameworkPropertyMetadata(null, OnCoerceHeight));
    }


    internal DataGridColumnHeader ReferenceHeader { get; set; }


    private static object OnCoerceWidth(DependencyObject d, object baseValue)
    {
        var width = (double)baseValue;
        if (double.IsNaN(width)) return 2.0;

        return baseValue;
    }

    private static object OnCoerceHeight(DependencyObject d, object baseValue)
    {
        var height = (double)baseValue;
        var separator = (DataGridColumnDropSeparator)d;
        if (separator.ReferenceHeader != null && double.IsNaN(height)) return separator.ReferenceHeader.ActualHeight;

        return baseValue;
    }
}