// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Contains the Canvas class.
//              Spec at Canvas.xml
//

using System.ComponentModel;
using System.Windows.Media;
using System.Windows.Shapes;
using MS.Internal.Telemetry.PresentationFramework;
using MS.Internal.PresentationFramework;

namespace System.Windows.Controls;

public class Canvas : Panel
{
    public static readonly DependencyProperty LeftProperty
        = DependencyProperty.RegisterAttached("Left", typeof(double), typeof(Canvas),
            new FrameworkPropertyMetadata(double.NaN, OnPositioningChanged),
            Shape.IsDoubleFiniteOrNaN);

    public static readonly DependencyProperty TopProperty
        = DependencyProperty.RegisterAttached("Top", typeof(double), typeof(Canvas),
            new FrameworkPropertyMetadata(double.NaN, OnPositioningChanged),
            Shape.IsDoubleFiniteOrNaN);

    public static readonly DependencyProperty RightProperty
        = DependencyProperty.RegisterAttached("Right", typeof(double), typeof(Canvas),
            new FrameworkPropertyMetadata(double.NaN, OnPositioningChanged),
            Shape.IsDoubleFiniteOrNaN);

    public static readonly DependencyProperty BottomProperty
        = DependencyProperty.RegisterAttached("Bottom", typeof(double), typeof(Canvas),
            new FrameworkPropertyMetadata(double.NaN, OnPositioningChanged),
            Shape.IsDoubleFiniteOrNaN);


    static Canvas()
    {
        ControlsTraceLogger.AddControl(TelemetryControls.Canvas);
    }

    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 9;


    [TypeConverter(
        $"System.Windows.LengthConverter, PresentationFramework, Version={BuildInfo.WCP_VERSION}, Culture=neutral, PublicKeyToken={BuildInfo.WCP_PUBLIC_KEY_TOKEN}, Custom=null")]
    [AttachedPropertyBrowsableForChildren]
    public static double GetLeft(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(LeftProperty);
    }

    public static void SetLeft(UIElement element, double length)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(LeftProperty, length);
    }

    [TypeConverter(
        $"System.Windows.LengthConverter, PresentationFramework, Version={BuildInfo.WCP_VERSION}, Culture=neutral, PublicKeyToken={BuildInfo.WCP_PUBLIC_KEY_TOKEN}, Custom=null")]
    [AttachedPropertyBrowsableForChildren]
    public static double GetTop(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(TopProperty);
    }

    public static void SetTop(UIElement element, double length)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(TopProperty, length);
    }

    [TypeConverter(
        $"System.Windows.LengthConverter, PresentationFramework, Version={BuildInfo.WCP_VERSION}, Culture=neutral, PublicKeyToken={BuildInfo.WCP_PUBLIC_KEY_TOKEN}, Custom=null")]
    [AttachedPropertyBrowsableForChildren]
    public static double GetRight(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(RightProperty);
    }

    public static void SetRight(UIElement element, double length)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(RightProperty, length);
    }

    [TypeConverter(
        $"System.Windows.LengthConverter, PresentationFramework, Version={BuildInfo.WCP_VERSION}, Culture=neutral, PublicKeyToken={BuildInfo.WCP_PUBLIC_KEY_TOKEN}, Custom=null")]
    [AttachedPropertyBrowsableForChildren]
    public static double GetBottom(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(BottomProperty);
    }

    public static void SetBottom(UIElement element, double length)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(BottomProperty, length);
    }


    //having this invalidate callback allows to host UIElements in Canvas and still
    //receive invalidations when Left/Top/Bottom/Right properties change -
    //registering the attached properties with AffectsParentArrange flag would be a mistake
    //because those flags only work for FrameworkElements
    private static void OnPositioningChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is UIElement uie)
        {
            var p = VisualTreeHelper.GetParent(uie) as Canvas;
            p?.InvalidateArrange();
        }
    }


    protected override Size MeasureOverride(Size constraint)
    {
        Size childConstraint = new(double.PositiveInfinity, double.PositiveInfinity);

        foreach (UIElement child in InternalChildren)
        {
            if (child == null) continue;
            child.Measure(childConstraint);
        }

        return new Size();
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        //Canvas arranges children at their DesiredSize.
        //This means that Margin on children is actually respected and added
        //to the size of layout partition for a child.
        //Therefore, is Margin is 10 and Left is 20, the child's ink will start at 30.

        foreach (UIElement child in InternalChildren)
        {
            if (child == null) continue;

            double x = 0;
            double y = 0;


            //Compute offset of the child:
            //If Left is specified, then Right is ignored
            //If Left is not specified, then Right is used
            //If both are not there, then 0
            var left = GetLeft(child);
            if (!double.IsNaN(left))
            {
                x = left;
            }
            else
            {
                var right = GetRight(child);

                if (!double.IsNaN(right)) x = arrangeSize.Width - child.DesiredSize.Width - right;
            }

            var top = GetTop(child);
            if (!double.IsNaN(top))
            {
                y = top;
            }
            else
            {
                var bottom = GetBottom(child);

                if (!double.IsNaN(bottom)) y = arrangeSize.Height - child.DesiredSize.Height - bottom;
            }

            child.Arrange(new Rect(new Point(x, y), child.DesiredSize));
        }

        return arrangeSize;
    }

    protected override Geometry GetLayoutClip(Size layoutSlotSize)
    {
        //Canvas only clips to bounds if ClipToBounds is set,
        //  no automatic clipping
        if (ClipToBounds)
            return new RectangleGeometry(new Rect(RenderSize));
        return null;
    }
}