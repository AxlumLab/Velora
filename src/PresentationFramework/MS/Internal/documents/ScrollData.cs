// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: IScrollInfo implementation helper for FlowDocumentView, TextBoxView.
//

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

// for doc comments

namespace MS.Internal.Documents;

// IScrollInfo implementation helper for FlowDocumentView, TextBoxView.
internal class ScrollData
{
    private bool _disableHorizonalScroll;
    private bool _disableVerticalScroll;
    private Size _extent;
    private Vector _offset;
    private Size _viewport;


    internal bool CanVerticallyScroll
    {
        get => !_disableVerticalScroll;
        set => _disableVerticalScroll = !value;
    }

    internal bool CanHorizontallyScroll
    {
        get => !_disableHorizonalScroll;
        set => _disableHorizonalScroll = !value;
    }

    internal double ExtentWidth
    {
        get => _extent.Width;

        set => _extent.Width = value;
    }

    internal double ExtentHeight
    {
        get => _extent.Height;

        set => _extent.Height = value;
    }

    internal double ViewportWidth => _viewport.Width;

    internal double ViewportHeight => _viewport.Height;

    internal double HorizontalOffset => _offset.X;

    internal double VerticalOffset => _offset.Y;

    internal ScrollViewer ScrollOwner { get; private set; }

    // HorizontalOffset/VerticalOffset as a Vector.
    internal Vector Offset
    {
        get => _offset;

        set => _offset = value;
    }

    // ExtenttWidth/ExtentHeight as a Size.
    internal Size Extent
    {
        get => _extent;

        set => _extent = value;
    }

    // ViewportWidth/ViewportHeight as a Size.
    internal Size Viewport
    {
        get => _viewport;

        set => _viewport = value;
    }


    internal void LineUp(UIElement owner)
    {
        SetVerticalOffset(owner, _offset.Y - ScrollViewer._scrollLineDelta);
    }

    internal void LineDown(UIElement owner)
    {
        SetVerticalOffset(owner, _offset.Y + ScrollViewer._scrollLineDelta);
    }

    internal void LineLeft(UIElement owner)
    {
        SetHorizontalOffset(owner, _offset.X - ScrollViewer._scrollLineDelta);
    }

    internal void LineRight(UIElement owner)
    {
        SetHorizontalOffset(owner, _offset.X + ScrollViewer._scrollLineDelta);
    }

    internal void PageUp(UIElement owner)
    {
        SetVerticalOffset(owner, _offset.Y - _viewport.Height);
    }

    internal void PageDown(UIElement owner)
    {
        SetVerticalOffset(owner, _offset.Y + _viewport.Height);
    }

    internal void PageLeft(UIElement owner)
    {
        SetHorizontalOffset(owner, _offset.X - _viewport.Width);
    }

    internal void PageRight(UIElement owner)
    {
        SetHorizontalOffset(owner, _offset.X + _viewport.Width);
    }

    internal void MouseWheelUp(UIElement owner)
    {
        SetVerticalOffset(owner, _offset.Y - ScrollViewer._mouseWheelDelta);
    }

    internal void MouseWheelDown(UIElement owner)
    {
        SetVerticalOffset(owner, _offset.Y + ScrollViewer._mouseWheelDelta);
    }

    internal void MouseWheelLeft(UIElement owner)
    {
        SetHorizontalOffset(owner, _offset.X - ScrollViewer._mouseWheelDelta);
    }

    internal void MouseWheelRight(UIElement owner)
    {
        SetHorizontalOffset(owner, _offset.X + ScrollViewer._mouseWheelDelta);
    }

    internal void SetHorizontalOffset(UIElement owner, double offset)
    {
        if (!CanHorizontallyScroll) return;

        offset = Math.Max(0, Math.Min(_extent.Width - _viewport.Width, offset));
        if (!DoubleUtil.AreClose(offset, _offset.X))
        {
            _offset.X = offset;
            owner.InvalidateArrange();
            ScrollOwner?.InvalidateScrollInfo();
        }
    }

    internal void SetVerticalOffset(UIElement owner, double offset)
    {
        if (!CanVerticallyScroll) return;

        offset = Math.Max(0, Math.Min(_extent.Height - _viewport.Height, offset));
        if (!DoubleUtil.AreClose(offset, _offset.Y))
        {
            _offset.Y = offset;
            owner.InvalidateArrange();
            ScrollOwner?.InvalidateScrollInfo();
        }
    }

    internal Rect MakeVisible(UIElement owner, Visual visual, Rect rectangle)
    {
        // We can only work on visuals that are us or children.
        // An empty rect has no size or position.  We can't meaningfully use it.
        if (rectangle.IsEmpty ||
            visual == null ||
            (visual != owner && !owner.IsAncestorOf(visual)))
            return Rect.Empty;

        // Compute the child's rect relative to (0,0) in our coordinate space.
        var childTransform = visual.TransformToAncestor(owner);
        rectangle = childTransform.TransformBounds(rectangle);

        // Initialize the viewport
        Rect viewport = new(_offset.X, _offset.Y, _viewport.Width, _viewport.Height);
        rectangle.X += viewport.X;
        rectangle.Y += viewport.Y;

        // Compute the offsets required to minimally scroll the child maximally into view.
        var minX = ComputeScrollOffset(viewport.Left, viewport.Right, rectangle.Left, rectangle.Right);
        var minY = ComputeScrollOffset(viewport.Top, viewport.Bottom, rectangle.Top, rectangle.Bottom);

        // We have computed the scrolling offsets; scroll to them.
        SetHorizontalOffset(owner, minX);
        SetVerticalOffset(owner, minY);

        // Compute the visible rectangle of the child relative to the viewport.
        if (CanHorizontallyScroll)
            viewport.X = minX;
        else
            // munge the intersection
            rectangle.X = viewport.X;
        if (CanVerticallyScroll)
            viewport.Y = minY;
        else
            // munge the intersection
            rectangle.Y = viewport.Y;
        rectangle.Intersect(viewport);
        if (!rectangle.IsEmpty)
        {
            rectangle.X -= viewport.X;
            rectangle.Y -= viewport.Y;
        }

        // Return the rectangle
        return rectangle;
    }

    internal void SetScrollOwner(UIElement owner, ScrollViewer value)
    {
        if (value != ScrollOwner)
        {
            // Reset cached scroll info.
            _disableHorizonalScroll = false;
            _disableVerticalScroll = false;
            _offset = new Vector();
            _viewport = new Size();
            _extent = new Size();

            ScrollOwner = value;
            owner.InvalidateArrange();
        }
    }


    private double ComputeScrollOffset(double topView, double bottomView, double topChild, double bottomChild)
    {
        // # CHILD POSITION             REMEDY
        // 1 Above viewport             Align top edge of child & viewport
        // 2 Below viewport             Align top edge of child & viewport
        // 3 Entirely within viewport   No scroll
        // 4 Spanning viewport          Align top edge of child & viewport
        //
        // Note: "Above viewport" = childTop above viewportTop, childBottom above viewportBottom
        //       "Below viewport" = childTop below viewportTop, childBottom below viewportBottom
        // These child thus may overlap with the viewport, but will scroll the same direction/

        var topInView = DoubleUtil.GreaterThanOrClose(topChild, topView) && DoubleUtil.LessThan(topChild, bottomView);
        var bottomInView = DoubleUtil.LessThanOrClose(bottomChild, bottomView) &&
                           DoubleUtil.GreaterThan(bottomChild, topView);

        double position;
        if (topInView && bottomInView)
            position = topView;
        else
            position = topChild;
        return position;
    }
}