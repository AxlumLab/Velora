// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: Column properties group. 
//


using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace MS.Internal.PtsHost;

internal sealed class ColumnPropertiesGroup
{
    private readonly double _columnGap;
    private readonly double _columnWidth;

    internal ColumnPropertiesGroup(DependencyObject o)
    {
        _columnWidth = (double)o.GetValue(FlowDocument.ColumnWidthProperty);
        _columnGap = (double)o.GetValue(FlowDocument.ColumnGapProperty);
        ColumnRuleWidth = (double)o.GetValue(FlowDocument.ColumnRuleWidthProperty);
        ColumnRuleBrush = (Brush)o.GetValue(FlowDocument.ColumnRuleBrushProperty);
        IsColumnWidthFlexible = (bool)o.GetValue(FlowDocument.IsColumnWidthFlexibleProperty);
    }

    internal double ColumnWidth
    {
        get
        {
            Debug.Assert(!double.IsNaN(_columnWidth));
            return _columnWidth;
        }
    }

    internal bool IsColumnWidthFlexible { get; }

    internal ColumnSpaceDistribution ColumnSpaceDistribution => ColumnSpaceDistribution.Between;

    internal double ColumnGap
    {
        get
        {
            Invariant.Assert(!double.IsNaN(_columnGap));
            return _columnGap;
        }
    }

    internal Brush ColumnRuleBrush { get; }

    internal double ColumnRuleWidth { get; }

    internal bool ColumnWidthAuto => double.IsNaN(_columnWidth);

    internal bool ColumnGapAuto => double.IsNaN(_columnGap);
}