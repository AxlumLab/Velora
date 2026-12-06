// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: Provides paragraph level margin collapsing support. 
//

using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using MS.Internal.Text;
// DependencyObject
// Block
// TextDpi

// Brush

namespace MS.Internal.PtsHost;

internal sealed class MbpInfo
{
    private static readonly MbpInfo _empty;

    private Thickness _border;

    private Thickness _margin;

    private Thickness _padding;

    static MbpInfo()
    {
        _empty = new MbpInfo();
    }

    private MbpInfo()
    {
        _margin = new Thickness();
        _border = new Thickness();
        _padding = new Thickness();
        BorderBrush = new SolidColorBrush();
    }

    private MbpInfo(TextElement block)
    {
        _margin = (Thickness)block.GetValue(Block.MarginProperty);
        _border = (Thickness)block.GetValue(Block.BorderThicknessProperty);
        _padding = (Thickness)block.GetValue(Block.PaddingProperty);
        BorderBrush = (Brush)block.GetValue(Block.BorderBrushProperty);
    }

    internal int MBPLeft => TextDpi.ToTextDpi(_margin.Left) + TextDpi.ToTextDpi(_border.Left) +
                            TextDpi.ToTextDpi(_padding.Left);

    internal int MBPRight => TextDpi.ToTextDpi(_margin.Right) + TextDpi.ToTextDpi(_border.Right) +
                             TextDpi.ToTextDpi(_padding.Right);

    internal int MBPTop =>
        TextDpi.ToTextDpi(_margin.Top) + TextDpi.ToTextDpi(_border.Top) + TextDpi.ToTextDpi(_padding.Top);

    internal int MBPBottom => TextDpi.ToTextDpi(_margin.Bottom) + TextDpi.ToTextDpi(_border.Bottom) +
                              TextDpi.ToTextDpi(_padding.Bottom);

    internal int BPLeft => TextDpi.ToTextDpi(_border.Left) + TextDpi.ToTextDpi(_padding.Left);

    internal int BPRight => TextDpi.ToTextDpi(_border.Right) + TextDpi.ToTextDpi(_padding.Right);

    internal int BPTop => TextDpi.ToTextDpi(_border.Top) + TextDpi.ToTextDpi(_padding.Top);

    internal int BPBottom => TextDpi.ToTextDpi(_border.Bottom) + TextDpi.ToTextDpi(_padding.Bottom);

    internal int BorderLeft => TextDpi.ToTextDpi(_border.Left);

    internal int BorderRight => TextDpi.ToTextDpi(_border.Right);

    internal int BorderTop => TextDpi.ToTextDpi(_border.Top);

    internal int BorderBottom => TextDpi.ToTextDpi(_border.Bottom);

    internal int MarginLeft => TextDpi.ToTextDpi(_margin.Left);

    internal int MarginRight => TextDpi.ToTextDpi(_margin.Right);

    internal int MarginTop => TextDpi.ToTextDpi(_margin.Top);

    internal int MarginBottom => TextDpi.ToTextDpi(_margin.Bottom);

    internal Thickness Margin
    {
        get => _margin;
        set => _margin = value;
    }

    internal Thickness Border
    {
        get => _border;
        set => _border = value;
    }

    internal Thickness Padding
    {
        get => _padding;
        set => _padding = value;
    }

    internal Brush BorderBrush { get; }

    private bool IsPaddingAuto =>
        double.IsNaN(_padding.Left) ||
        double.IsNaN(_padding.Right) ||
        double.IsNaN(_padding.Top) ||
        double.IsNaN(_padding.Bottom);

    private bool IsMarginAuto =>
        double.IsNaN(_margin.Left) ||
        double.IsNaN(_margin.Right) ||
        double.IsNaN(_margin.Top) ||
        double.IsNaN(_margin.Bottom);

    internal static MbpInfo FromElement(DependencyObject o, double pixelsPerDip)
    {
        if (o is Block or AnchoredBlock or TableCell or ListItem)
        {
            MbpInfo mbp = new((TextElement)o);
            var lineHeight = DynamicPropertyReader.GetLineHeightValue(o);

            if (mbp.IsMarginAuto) ResolveAutoMargin(mbp, o, lineHeight);
            if (mbp.IsPaddingAuto) ResolveAutoPadding(mbp, o, lineHeight, pixelsPerDip);

            return mbp;
        }

        return _empty;
    }


    internal void MirrorMargin()
    {
        ReverseFlowDirection(ref _margin);
    }

    internal void MirrorBP()
    {
        ReverseFlowDirection(ref _border);
        ReverseFlowDirection(ref _padding);
    }

    private static void ReverseFlowDirection(ref Thickness thickness)
    {
        var temp = thickness.Left;
        thickness.Left = thickness.Right;
        thickness.Right = temp;
    }

    private static void ResolveAutoMargin(MbpInfo mbp, DependencyObject o, double lineHeight)
    {
        Thickness defaultMargin;
        if (o is Paragraph)
        {
            var parent = ((Paragraph)o).Parent;
            if (parent is ListItem or TableCell or AnchoredBlock)
                defaultMargin = new Thickness(0);
            else
                defaultMargin = new Thickness(0, lineHeight, 0, lineHeight);
        }
        else if (o is Table or List)
        {
            defaultMargin = new Thickness(0, lineHeight, 0, lineHeight);
        }
        else if (o is Figure or Floater)
        {
            defaultMargin = new Thickness(0.5 * lineHeight);
        }
        else
        {
            defaultMargin = new Thickness(0);
        }

        mbp.Margin = new Thickness(
            double.IsNaN(mbp.Margin.Left) ? defaultMargin.Left : mbp.Margin.Left,
            double.IsNaN(mbp.Margin.Top) ? defaultMargin.Top : mbp.Margin.Top,
            double.IsNaN(mbp.Margin.Right) ? defaultMargin.Right : mbp.Margin.Right,
            double.IsNaN(mbp.Margin.Bottom) ? defaultMargin.Bottom : mbp.Margin.Bottom);
    }

    private static void ResolveAutoPadding(MbpInfo mbp, DependencyObject o, double lineHeight, double pixelsPerDip)
    {
        Thickness defaultPadding;
        if (o is Figure or Floater)
            defaultPadding = new Thickness(0.5 * lineHeight);
        else if (o is List)
            defaultPadding = ListMarkerSourceInfo.CalculatePadding((List)o, lineHeight, pixelsPerDip);
        else
            defaultPadding = new Thickness(0);
        mbp.Padding = new Thickness(
            double.IsNaN(mbp.Padding.Left) ? defaultPadding.Left : mbp.Padding.Left,
            double.IsNaN(mbp.Padding.Top) ? defaultPadding.Top : mbp.Padding.Top,
            double.IsNaN(mbp.Padding.Right) ? defaultPadding.Right : mbp.Padding.Right,
            double.IsNaN(mbp.Padding.Bottom) ? defaultPadding.Bottom : mbp.Padding.Bottom);
    }
}