// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.KnownBoxes;


// For typeconverter

namespace System.Windows.Controls.Primitives;

public enum TickBarPlacement
{
    Left,

    Top,

    Right,

    Bottom

    // NOTE: if you add or remove any values in this enum, be sure to update TickBar.IsValidTickBarPlacement()
}

[Localizability(LocalizationCategory.None,
    Readability = Readability.Unreadable)] // cannot be read & localized as string    
public class TickBar : FrameworkElement
{
    public static readonly DependencyProperty FillProperty
        = DependencyProperty.Register(
            "Fill",
            typeof(Brush),
            typeof(TickBar),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.AffectsRender,
                null,
                null)
        );

    public static readonly DependencyProperty MinimumProperty =
        RangeBase.MinimumProperty.AddOwner(
            typeof(TickBar),
            new FrameworkPropertyMetadata(
                0.0,
                FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty MaximumProperty =
        RangeBase.MaximumProperty.AddOwner(
            typeof(TickBar),
            new FrameworkPropertyMetadata(
                100.0,
                FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty SelectionStartProperty =
        Slider.SelectionStartProperty.AddOwner(
            typeof(TickBar),
            new FrameworkPropertyMetadata(
                -1.0d,
                FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty SelectionEndProperty =
        Slider.SelectionEndProperty.AddOwner(
            typeof(TickBar),
            new FrameworkPropertyMetadata(
                -1.0d,
                FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty IsSelectionRangeEnabledProperty =
        Slider.IsSelectionRangeEnabledProperty.AddOwner(
            typeof(TickBar),
            new FrameworkPropertyMetadata(
                BooleanBoxes.FalseBox,
                FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty TickFrequencyProperty =
        Slider.TickFrequencyProperty.AddOwner(
            typeof(TickBar),
            new FrameworkPropertyMetadata(
                1.0,
                FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty TicksProperty =
        Slider.TicksProperty.AddOwner(
            typeof(TickBar),
            new FrameworkPropertyMetadata(
                new FreezableDefaultValueFactory(DoubleCollection.Empty),
                FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty IsDirectionReversedProperty =
        Slider.IsDirectionReversedProperty.AddOwner(
            typeof(TickBar),
            new FrameworkPropertyMetadata(
                BooleanBoxes.FalseBox,
                FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty PlacementProperty =
        DependencyProperty.Register(
            "Placement",
            typeof(TickBarPlacement),
            typeof(TickBar),
            new FrameworkPropertyMetadata(
                TickBarPlacement.Top,
                FrameworkPropertyMetadataOptions.AffectsRender),
            IsValidTickBarPlacement);

    public static readonly DependencyProperty ReservedSpaceProperty =
        DependencyProperty.Register(
            "ReservedSpace",
            typeof(double),
            typeof(TickBar),
            new FrameworkPropertyMetadata(
                0d,
                FrameworkPropertyMetadataOptions.AffectsRender));

    static TickBar()
    {
        SnapsToDevicePixelsProperty.OverrideMetadata(typeof(TickBar), new FrameworkPropertyMetadata(true));
    }

    public Brush Fill
    {
        get => (Brush)GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    public double SelectionStart
    {
        get => (double)GetValue(SelectionStartProperty);
        set => SetValue(SelectionStartProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    public double SelectionEnd
    {
        get => (double)GetValue(SelectionEndProperty);
        set => SetValue(SelectionEndProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    public bool IsSelectionRangeEnabled
    {
        get => (bool)GetValue(IsSelectionRangeEnabledProperty);
        set => SetValue(IsSelectionRangeEnabledProperty, BooleanBoxes.Box(value));
    }

    [Bindable(true)]
    [Category("Appearance")]
    public double TickFrequency
    {
        get => (double)GetValue(TickFrequencyProperty);
        set => SetValue(TickFrequencyProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    public DoubleCollection Ticks
    {
        get => (DoubleCollection)GetValue(TicksProperty);
        set => SetValue(TicksProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    public bool IsDirectionReversed
    {
        get => (bool)GetValue(IsDirectionReversedProperty);
        set => SetValue(IsDirectionReversedProperty, BooleanBoxes.Box(value));
    }

    [Bindable(true)]
    [Category("Appearance")]
    public TickBarPlacement Placement
    {
        get => (TickBarPlacement)GetValue(PlacementProperty);
        set => SetValue(PlacementProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    public double ReservedSpace
    {
        get => (double)GetValue(ReservedSpaceProperty);
        set => SetValue(ReservedSpaceProperty, value);
    }

    private static bool IsValidTickBarPlacement(object o)
    {
        var placement = (TickBarPlacement)o;
        return placement is TickBarPlacement.Left or
            TickBarPlacement.Top or
            TickBarPlacement.Right or
            TickBarPlacement.Bottom;
    }

    protected override void OnRender(DrawingContext dc)
    {
        Size size = new(ActualWidth, ActualHeight);
        var range = Maximum - Minimum;
        var tickLen = 0.0d; // Height for Primary Tick (for Mininum and Maximum value)
        double tickLen2; // Height for Secondary Tick
        var logicalToPhysical = 1.0;
        var progression = 1.0d;
        Point startPoint = new(0d, 0d);
        Point endPoint = new(0d, 0d);

        // Take Thumb size in to account
        var halfReservedSpace = ReservedSpace * 0.5;

        switch (Placement)
        {
            case TickBarPlacement.Top:
                if (DoubleUtil.GreaterThanOrClose(ReservedSpace, size.Width)) return;
                size.Width -= ReservedSpace;
                tickLen = -size.Height;
                startPoint = new Point(halfReservedSpace, size.Height);
                endPoint = new Point(halfReservedSpace + size.Width, size.Height);
                logicalToPhysical = size.Width / range;
                progression = 1;
                break;

            case TickBarPlacement.Bottom:
                if (DoubleUtil.GreaterThanOrClose(ReservedSpace, size.Width)) return;
                size.Width -= ReservedSpace;
                tickLen = size.Height;
                startPoint = new Point(halfReservedSpace, 0d);
                endPoint = new Point(halfReservedSpace + size.Width, 0d);
                logicalToPhysical = size.Width / range;
                progression = 1;
                break;

            case TickBarPlacement.Left:
                if (DoubleUtil.GreaterThanOrClose(ReservedSpace, size.Height)) return;
                size.Height -= ReservedSpace;
                tickLen = -size.Width;
                startPoint = new Point(size.Width, size.Height + halfReservedSpace);
                endPoint = new Point(size.Width, halfReservedSpace);
                logicalToPhysical = size.Height / range * -1;
                progression = -1;
                break;

            case TickBarPlacement.Right:
                if (DoubleUtil.GreaterThanOrClose(ReservedSpace, size.Height)) return;
                size.Height -= ReservedSpace;
                tickLen = size.Width;
                startPoint = new Point(0d, size.Height + halfReservedSpace);
                endPoint = new Point(0d, halfReservedSpace);
                logicalToPhysical = size.Height / range * -1;
                progression = -1;
                break;
        }

        ;

        tickLen2 = tickLen * 0.75;

        // Invert direciton of the ticks
        if (IsDirectionReversed)
        {
            progression = -progression;
            logicalToPhysical *= -1;

            // swap startPoint & endPoint
            var pt = startPoint;
            startPoint = endPoint;
            endPoint = pt;
        }

        Pen pen = new(Fill, 1.0d);

        var snapsToDevicePixels = SnapsToDevicePixels;
        var xLines = snapsToDevicePixels ? new DoubleCollection() : null;
        var yLines = snapsToDevicePixels ? new DoubleCollection() : null;

        // Is it Vertical?
        if (Placement is TickBarPlacement.Left or TickBarPlacement.Right)
        {
            // Reduce tick interval if it is more than would be visible on the screen
            var interval = TickFrequency;
            if (interval > 0.0)
            {
                var minInterval = (Maximum - Minimum) / size.Height;
                if (interval < minInterval) interval = minInterval;
            }

            // Draw Min & Max tick
            dc.DrawLine(pen, startPoint, new Point(startPoint.X + tickLen, startPoint.Y));
            dc.DrawLine(pen, new Point(startPoint.X, endPoint.Y),
                new Point(startPoint.X + tickLen, endPoint.Y));

            if (snapsToDevicePixels)
            {
                xLines.Add(startPoint.X);
                yLines.Add(startPoint.Y - 0.5);
                xLines.Add(startPoint.X + tickLen);
                yLines.Add(endPoint.Y - 0.5);
                xLines.Add(startPoint.X + tickLen2);
            }

            // This property is rarely set so let's try to avoid the GetValue
            // caching of the mutable default value
            DoubleCollection ticks = null;
            if (GetValueSource(TicksProperty, null, out var hasModifiers)
                != BaseValueSourceInternal.Default || hasModifiers)
                ticks = Ticks;

            // Draw ticks using specified Ticks collection
            if (ticks != null && ticks.Count > 0)
                for (var i = 0; i < ticks.Count; i++)
                {
                    if (DoubleUtil.LessThanOrClose(ticks[i], Minimum) ||
                        DoubleUtil.GreaterThanOrClose(ticks[i], Maximum)) continue;

                    var adjustedTick = ticks[i] - Minimum;

                    var y = adjustedTick * logicalToPhysical + startPoint.Y;
                    dc.DrawLine(pen,
                        new Point(startPoint.X, y),
                        new Point(startPoint.X + tickLen2, y));

                    if (snapsToDevicePixels) yLines.Add(y - 0.5);
                }
            // Draw ticks using specified TickFrequency
            else if (interval > 0.0)
                for (var i = interval; i < range; i += interval)
                {
                    var y = i * logicalToPhysical + startPoint.Y;

                    dc.DrawLine(pen,
                        new Point(startPoint.X, y),
                        new Point(startPoint.X + tickLen2, y));

                    if (snapsToDevicePixels) yLines.Add(y - 0.5);
                }

            // Draw Selection Ticks
            if (IsSelectionRangeEnabled)
            {
                var y0 = (SelectionStart - Minimum) * logicalToPhysical + startPoint.Y;
                Point pt0 = new(startPoint.X, y0);
                Point pt1 = new(startPoint.X + tickLen2, y0);
                Point pt2 = new(startPoint.X + tickLen2, y0 + Math.Abs(tickLen2) * progression);

                PathSegment[] segments =
                [
                    new LineSegment(pt2, true),
                    new LineSegment(pt0, true)
                ];
                PathGeometry geo = new(new PathFigure[] { new(pt1, segments, true) });

                dc.DrawGeometry(Fill, pen, geo);

                y0 = (SelectionEnd - Minimum) * logicalToPhysical + startPoint.Y;
                pt0 = new Point(startPoint.X, y0);
                pt1 = new Point(startPoint.X + tickLen2, y0);
                pt2 = new Point(startPoint.X + tickLen2, y0 - Math.Abs(tickLen2) * progression);

                segments =
                [
                    new LineSegment(pt2, true),
                    new LineSegment(pt0, true)
                ];
                geo = new PathGeometry(new PathFigure[] { new(pt1, segments, true) });
                dc.DrawGeometry(Fill, pen, geo);
            }
        }
        else // Placement == Top || Placement == Bottom
        {
            // Reduce tick interval if it is more than would be visible on the screen
            var interval = TickFrequency;
            if (interval > 0.0)
            {
                var minInterval = (Maximum - Minimum) / size.Width;
                if (interval < minInterval) interval = minInterval;
            }

            // Draw Min & Max tick
            dc.DrawLine(pen, startPoint, new Point(startPoint.X, startPoint.Y + tickLen));
            dc.DrawLine(pen, new Point(endPoint.X, startPoint.Y),
                new Point(endPoint.X, startPoint.Y + tickLen));

            if (snapsToDevicePixels)
            {
                xLines.Add(startPoint.X - 0.5);
                yLines.Add(startPoint.Y);
                xLines.Add(startPoint.X - 0.5);
                yLines.Add(endPoint.Y + tickLen);
                yLines.Add(endPoint.Y + tickLen2);
            }

            // This property is rarely set so let's try to avoid the GetValue
            // caching of the mutable default value
            DoubleCollection ticks = null;
            if (GetValueSource(TicksProperty, null, out var hasModifiers)
                != BaseValueSourceInternal.Default || hasModifiers)
                ticks = Ticks;

            // Draw ticks using specified Ticks collection
            if (ticks != null && ticks.Count > 0)
                for (var i = 0; i < ticks.Count; i++)
                {
                    if (DoubleUtil.LessThanOrClose(ticks[i], Minimum) ||
                        DoubleUtil.GreaterThanOrClose(ticks[i], Maximum)) continue;
                    var adjustedTick = ticks[i] - Minimum;

                    var x = adjustedTick * logicalToPhysical + startPoint.X;
                    dc.DrawLine(pen,
                        new Point(x, startPoint.Y),
                        new Point(x, startPoint.Y + tickLen2));

                    if (snapsToDevicePixels) xLines.Add(x - 0.5);
                }
            // Draw ticks using specified TickFrequency
            else if (interval > 0.0)
                for (var i = interval; i < range; i += interval)
                {
                    var x = i * logicalToPhysical + startPoint.X;
                    dc.DrawLine(pen,
                        new Point(x, startPoint.Y),
                        new Point(x, startPoint.Y + tickLen2));

                    if (snapsToDevicePixels) xLines.Add(x - 0.5);
                }

            // Draw Selection Ticks
            if (IsSelectionRangeEnabled)
            {
                var x0 = (SelectionStart - Minimum) * logicalToPhysical + startPoint.X;
                Point pt0 = new(x0, startPoint.Y);
                Point pt1 = new(x0, startPoint.Y + tickLen2);
                Point pt2 = new(x0 + Math.Abs(tickLen2) * progression, startPoint.Y + tickLen2);

                PathSegment[] segments =
                [
                    new LineSegment(pt2, true),
                    new LineSegment(pt0, true)
                ];
                PathGeometry geo = new(new PathFigure[] { new(pt1, segments, true) });

                dc.DrawGeometry(Fill, pen, geo);

                x0 = (SelectionEnd - Minimum) * logicalToPhysical + startPoint.X;
                pt0 = new Point(x0, startPoint.Y);
                pt1 = new Point(x0, startPoint.Y + tickLen2);
                pt2 = new Point(x0 - Math.Abs(tickLen2) * progression, startPoint.Y + tickLen2);

                segments =
                [
                    new LineSegment(pt2, true),
                    new LineSegment(pt0, true)
                ];
                geo = new PathGeometry(new PathFigure[] { new(pt1, segments, true) });
                dc.DrawGeometry(Fill, pen, geo);
            }
        }

        if (snapsToDevicePixels)
        {
            xLines.Add(ActualWidth);
            yLines.Add(ActualHeight);
            VisualXSnappingGuidelines = xLines;
            VisualYSnappingGuidelines = yLines;
        }
    }

    private void BindToTemplatedParent(DependencyProperty target, DependencyProperty source)
    {
        if (!HasNonDefaultValue(target))
        {
            Binding binding = new()
            {
                RelativeSource = RelativeSource.TemplatedParent,
                Path = new PropertyPath(source)
            };
            SetBinding(target, binding);
        }
    }

    internal override void OnPreApplyTemplate()
    {
        base.OnPreApplyTemplate();

        if (TemplatedParent is Slider parent)
        {
            BindToTemplatedParent(TicksProperty, Slider.TicksProperty);
            BindToTemplatedParent(TickFrequencyProperty, Slider.TickFrequencyProperty);
            BindToTemplatedParent(IsSelectionRangeEnabledProperty, Slider.IsSelectionRangeEnabledProperty);
            BindToTemplatedParent(SelectionStartProperty, Slider.SelectionStartProperty);
            BindToTemplatedParent(SelectionEndProperty, Slider.SelectionEndProperty);
            BindToTemplatedParent(MinimumProperty, Slider.MinimumProperty);
            BindToTemplatedParent(MaximumProperty, Slider.MaximumProperty);
            BindToTemplatedParent(IsDirectionReversedProperty, Slider.IsDirectionReversedProperty);

            if (!HasNonDefaultValue(ReservedSpaceProperty) && parent.Track != null)
            {
                Binding binding = new()
                {
                    Source = parent.Track.Thumb
                };

                if (parent.Orientation == Orientation.Horizontal)
                    binding.Path = new PropertyPath(ActualWidthProperty);
                else
                    binding.Path = new PropertyPath(ActualHeightProperty);

                SetBinding(ReservedSpaceProperty, binding);
            }
        }
    }
}