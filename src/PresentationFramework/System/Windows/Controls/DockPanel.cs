// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Contains the DockPanel class.
//              Spec at DockPanel.xml
//

using System.Windows.Media;
using MS.Internal.Telemetry.PresentationFramework;
using MS.Internal.PresentationFramework;

namespace System.Windows.Controls;

public enum Dock
{
    Left,

    Top,

    Right,

    Bottom
}

public class DockPanel : Panel
{
    [CommonDependencyProperty] public static readonly DependencyProperty LastChildFillProperty =
        DependencyProperty.Register(
            "LastChildFill",
            typeof(bool),
            typeof(DockPanel),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsArrange));


    [CommonDependencyProperty] public static readonly DependencyProperty DockProperty =
        DependencyProperty.RegisterAttached(
            "Dock",
            typeof(Dock),
            typeof(DockPanel),
            new FrameworkPropertyMetadata(
                Dock.Left,
                OnDockChanged),
            IsValidDock);


    static DockPanel()
    {
        ControlsTraceLogger.AddControl(TelemetryControls.DockPanel);
    }


    public bool LastChildFill
    {
        get => (bool)GetValue(LastChildFillProperty);
        set => SetValue(LastChildFillProperty, value);
    }

    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 9;


    [AttachedPropertyBrowsableForChildren]
    public static Dock GetDock(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (Dock)element.GetValue(DockProperty);
    }

    public static void SetDock(UIElement element, Dock dock)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(DockProperty, dock);
    }

    private static void OnDockChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        //it may be anyting, like FlowDocument... bug 1237275
        if (d is UIElement uie)
        {
            var p = VisualTreeHelper.GetParent(uie) as DockPanel;
            p?.InvalidateMeasure();
        }
    }


    protected override Size MeasureOverride(Size constraint)
    {
        var children = InternalChildren;

        double parentWidth = 0; // Our current required width due to children thus far.
        double parentHeight = 0; // Our current required height due to children thus far.
        double accumulatedWidth = 0; // Total width consumed by children.
        double accumulatedHeight = 0; // Total height consumed by children.

        for (int i = 0, count = children.Count; i < count; ++i)
        {
            var child = children[i];
            Size childConstraint; // Contains the suggested input constraint for this child.
            Size childDesiredSize; // Contains the return size from child measure.

            if (child == null) continue;

            // Child constraint is the remaining size; this is total size minus size consumed by previous children.
            childConstraint = new Size(Math.Max(0.0, constraint.Width - accumulatedWidth),
                Math.Max(0.0, constraint.Height - accumulatedHeight));

            // Measure child.
            child.Measure(childConstraint);
            childDesiredSize = child.DesiredSize;

            // Now, we adjust:
            // 1. Size consumed by children (accumulatedSize).  This will be used when computing subsequent
            //    children to determine how much space is remaining for them.
            // 2. Parent size implied by this child (parentSize) when added to the current children (accumulatedSize).
            //    This is different from the size above in one respect: A Dock.Left child implies a height, but does
            //    not actually consume any height for subsequent children.
            // If we accumulate size in a given dimension, the next child (or the end conditions after the child loop)
            // will deal with computing our minimum size (parentSize) due to that accumulation.
            // Therefore, we only need to compute our minimum size (parentSize) in dimensions that this child does
            //   not accumulate: Width for Top/Bottom, Height for Left/Right.
            switch (GetDock(child))
            {
                case Dock.Left:
                case Dock.Right:
                    parentHeight = Math.Max(parentHeight, accumulatedHeight + childDesiredSize.Height);
                    accumulatedWidth += childDesiredSize.Width;
                    break;

                case Dock.Top:
                case Dock.Bottom:
                    parentWidth = Math.Max(parentWidth, accumulatedWidth + childDesiredSize.Width);
                    accumulatedHeight += childDesiredSize.Height;
                    break;
            }
        }

        // Make sure the final accumulated size is reflected in parentSize.
        parentWidth = Math.Max(parentWidth, accumulatedWidth);
        parentHeight = Math.Max(parentHeight, accumulatedHeight);

        return new Size(parentWidth, parentHeight);
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        var children = InternalChildren;
        var totalChildrenCount = children.Count;
        var nonFillChildrenCount = totalChildrenCount - (LastChildFill ? 1 : 0);

        double accumulatedLeft = 0;
        double accumulatedTop = 0;
        double accumulatedRight = 0;
        double accumulatedBottom = 0;

        for (var i = 0; i < totalChildrenCount; ++i)
        {
            var child = children[i];
            if (child == null) continue;

            var childDesiredSize = child.DesiredSize;
            Rect rcChild = new(
                accumulatedLeft,
                accumulatedTop,
                Math.Max(0.0, arrangeSize.Width - (accumulatedLeft + accumulatedRight)),
                Math.Max(0.0, arrangeSize.Height - (accumulatedTop + accumulatedBottom)));

            if (i < nonFillChildrenCount)
                switch (GetDock(child))
                {
                    case Dock.Left:
                        accumulatedLeft += childDesiredSize.Width;
                        rcChild.Width = childDesiredSize.Width;
                        break;

                    case Dock.Right:
                        accumulatedRight += childDesiredSize.Width;
                        rcChild.X = Math.Max(0.0, arrangeSize.Width - accumulatedRight);
                        rcChild.Width = childDesiredSize.Width;
                        break;

                    case Dock.Top:
                        accumulatedTop += childDesiredSize.Height;
                        rcChild.Height = childDesiredSize.Height;
                        break;

                    case Dock.Bottom:
                        accumulatedBottom += childDesiredSize.Height;
                        rcChild.Y = Math.Max(0.0, arrangeSize.Height - accumulatedBottom);
                        rcChild.Height = childDesiredSize.Height;
                        break;
                }

            child.Arrange(rcChild);
        }

        return arrangeSize;
    }


    internal static bool IsValidDock(object o)
    {
        var dock = (Dock)o;

        return dock is Dock.Left
            or Dock.Top
            or Dock.Right
            or Dock.Bottom;
    }
}