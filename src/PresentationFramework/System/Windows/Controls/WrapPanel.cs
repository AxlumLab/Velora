// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Contains the WrapPanel class.
//              Spec at WrapPanel.xml
//

using System.ComponentModel;
using MS.Internal;
using MS.Internal.Telemetry.PresentationFramework;

namespace System.Windows.Controls;

public class WrapPanel : Panel
{
    public static readonly DependencyProperty ItemWidthProperty =
        DependencyProperty.Register(
            "ItemWidth",
            typeof(double),
            typeof(WrapPanel),
            new FrameworkPropertyMetadata(
                double.NaN,
                FrameworkPropertyMetadataOptions.AffectsMeasure),
            IsWidthHeightValid);


    public static readonly DependencyProperty ItemHeightProperty =
        DependencyProperty.Register(
            "ItemHeight",
            typeof(double),
            typeof(WrapPanel),
            new FrameworkPropertyMetadata(
                double.NaN,
                FrameworkPropertyMetadataOptions.AffectsMeasure),
            IsWidthHeightValid);

    public static readonly DependencyProperty OrientationProperty =
        StackPanel.OrientationProperty.AddOwner(
            typeof(WrapPanel),
            new FrameworkPropertyMetadata(
                Orientation.Horizontal,
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnOrientationChanged));

    private Orientation _orientation;

    static WrapPanel()
    {
        ControlsTraceLogger.AddControl(TelemetryControls.WrapPanel);
    }

    public WrapPanel()
    {
        _orientation = (Orientation)OrientationProperty.GetDefaultValue(DependencyObjectType);
    }

    [TypeConverter(typeof(LengthConverter))]
    public double ItemWidth
    {
        get => (double)GetValue(ItemWidthProperty);
        set => SetValue(ItemWidthProperty, value);
    }


    [TypeConverter(typeof(LengthConverter))]
    public double ItemHeight
    {
        get => (double)GetValue(ItemHeightProperty);
        set => SetValue(ItemHeightProperty, value);
    }

    public Orientation Orientation
    {
        get => _orientation;
        set => SetValue(OrientationProperty, value);
    }


    private static bool IsWidthHeightValid(object value)
    {
        var v = (double)value;
        return double.IsNaN(v) || (v >= 0.0d && !double.IsPositiveInfinity(v));
    }

    private static void OnOrientationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var p = (WrapPanel)d;
        p._orientation = (Orientation)e.NewValue;
    }


    protected override Size MeasureOverride(Size constraint)
    {
        UVSize curLineSize = new(Orientation);
        UVSize panelSize = new(Orientation);
        UVSize uvConstraint = new(Orientation, constraint.Width, constraint.Height);
        var itemWidth = ItemWidth;
        var itemHeight = ItemHeight;
        var itemWidthSet = !double.IsNaN(itemWidth);
        var itemHeightSet = !double.IsNaN(itemHeight);

        Size childConstraint = new(
            itemWidthSet ? itemWidth : constraint.Width,
            itemHeightSet ? itemHeight : constraint.Height);

        var children = InternalChildren;

        for (int i = 0, count = children.Count; i < count; i++)
        {
            if (children[i] is not UIElement child) continue;

            //Flow passes its own constrint to children
            child.Measure(childConstraint);

            //this is the size of the child in UV space
            UVSize sz = new(
                Orientation,
                itemWidthSet ? itemWidth : child.DesiredSize.Width,
                itemHeightSet ? itemHeight : child.DesiredSize.Height);

            if (DoubleUtil.GreaterThan(curLineSize.U + sz.U, uvConstraint.U)) //need to switch to another line
            {
                panelSize.U = Math.Max(curLineSize.U, panelSize.U);
                panelSize.V += curLineSize.V;
                curLineSize = sz;

                if (DoubleUtil.GreaterThan(sz.U,
                        uvConstraint
                            .U)) //the element is wider then the constrint - give it a separate line                    
                {
                    panelSize.U = Math.Max(sz.U, panelSize.U);
                    panelSize.V += sz.V;
                    curLineSize = new UVSize(Orientation);
                }
            }
            else //continue to accumulate a line
            {
                curLineSize.U += sz.U;
                curLineSize.V = Math.Max(sz.V, curLineSize.V);
            }
        }

        //the last line size, if any should be added
        panelSize.U = Math.Max(curLineSize.U, panelSize.U);
        panelSize.V += curLineSize.V;

        //go from UV space to W/H space
        return new Size(panelSize.Width, panelSize.Height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var firstInLine = 0;
        var itemWidth = ItemWidth;
        var itemHeight = ItemHeight;
        double accumulatedV = 0;
        var itemU = Orientation == Orientation.Horizontal ? itemWidth : itemHeight;
        UVSize curLineSize = new(Orientation);
        UVSize uvFinalSize = new(Orientation, finalSize.Width, finalSize.Height);
        var itemWidthSet = !double.IsNaN(itemWidth);
        var itemHeightSet = !double.IsNaN(itemHeight);
        var useItemU = Orientation == Orientation.Horizontal ? itemWidthSet : itemHeightSet;

        var children = InternalChildren;

        for (int i = 0, count = children.Count; i < count; i++)
        {
            if (children[i] is not UIElement child) continue;

            UVSize sz = new(
                Orientation,
                itemWidthSet ? itemWidth : child.DesiredSize.Width,
                itemHeightSet ? itemHeight : child.DesiredSize.Height);

            if (DoubleUtil.GreaterThan(curLineSize.U + sz.U, uvFinalSize.U)) //need to switch to another line
            {
                arrangeLine(accumulatedV, curLineSize.V, firstInLine, i, useItemU, itemU);

                accumulatedV += curLineSize.V;
                curLineSize = sz;

                if (DoubleUtil.GreaterThan(sz.U,
                        uvFinalSize
                            .U)) //the element is wider then the constraint - give it a separate line                    
                {
                    //switch to next line which only contain one element
                    arrangeLine(accumulatedV, sz.V, i, ++i, useItemU, itemU);

                    accumulatedV += sz.V;
                    curLineSize = new UVSize(Orientation);
                }

                firstInLine = i;
            }
            else //continue to accumulate a line
            {
                curLineSize.U += sz.U;
                curLineSize.V = Math.Max(sz.V, curLineSize.V);
            }
        }

        //arrange the last line, if any
        if (firstInLine < children.Count)
            arrangeLine(accumulatedV, curLineSize.V, firstInLine, children.Count, useItemU, itemU);

        return finalSize;
    }

    private void arrangeLine(double v, double lineV, int start, int end, bool useItemU, double itemU)
    {
        double u = 0;
        var isHorizontal = Orientation == Orientation.Horizontal;

        var children = InternalChildren;
        for (var i = start; i < end; i++)
            if (children[i] is UIElement child)
            {
                UVSize childSize = new(Orientation, child.DesiredSize.Width, child.DesiredSize.Height);
                var layoutSlotU = useItemU ? itemU : childSize.U;
                child.Arrange(new Rect(
                    isHorizontal ? u : v,
                    isHorizontal ? v : u,
                    isHorizontal ? layoutSlotU : lineV,
                    isHorizontal ? lineV : layoutSlotU));
                u += layoutSlotU;
            }
    }


    private struct UVSize
    {
        internal UVSize(Orientation orientation, double width, double height)
        {
            U = V = 0d;
            _orientation = orientation;
            Width = width;
            Height = height;
        }

        internal UVSize(Orientation orientation)
        {
            U = V = 0d;
            _orientation = orientation;
        }

        internal double U;
        internal double V;
        private readonly Orientation _orientation;

        internal double Width
        {
            get => _orientation == Orientation.Horizontal ? U : V;
            set
            {
                if (_orientation == Orientation.Horizontal) U = value;
                else V = value;
            }
        }

        internal double Height
        {
            get => _orientation == Orientation.Horizontal ? V : U;
            set
            {
                if (_orientation == Orientation.Horizontal) V = value;
                else U = value;
            }
        }
    }
}