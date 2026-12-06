// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      Defines a Canvas-like class which is used by InkCanvas for the layout.
//

using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace MS.Internal.Controls;

internal class InkCanvasInnerCanvas : Panel
{
    // The host InkCanvas


    internal InkCanvasInnerCanvas(InkCanvas inkCanvas)
    {
        Debug.Assert(inkCanvas != null);
        InkCanvas = inkCanvas;
    }

    // No default constructor
    private InkCanvasInnerCanvas()
    {
    }

    protected internal override IEnumerator LogicalChildren =>
        // InnerCanvas won't have any logical children publicly.
        EmptyEnumerator.Instance;

    internal IEnumerator PrivateLogicalChildren =>
        // Return the logical children of the base - Canvas
        base.LogicalChildren;

    internal InkCanvas InkCanvas { get; }


    protected internal override void OnVisualChildrenChanged(DependencyObject visualAdded,
        DependencyObject visualRemoved)
    {
        base.OnVisualChildrenChanged(visualAdded, visualRemoved);


        // If there is an element being removed, we should make sure to update our selected elements list..
        if (visualRemoved is UIElement removedElement) InkCanvas.InkCanvasSelection.RemoveElement(removedElement);

        //resurface this on the containing InkCanvas
        InkCanvas.RaiseOnVisualChildrenChanged(visualAdded, visualRemoved);
    }

    protected override Size MeasureOverride(Size constraint)
    {
        Size childConstraint = new(double.PositiveInfinity, double.PositiveInfinity);

        Size newSize = new();
        foreach (UIElement child in InternalChildren)
        {
            if (child == null) continue;
            child.Measure(childConstraint);

            // NOTICE-2006/02/03-WAYNEZEN,
            // We only honor Left and/or Top property for the measure. 
            // For Right/Bottom, only the child.Width/Height will be used. Those properties will be used by the arrange 
            // but not the measure.
            var left = InkCanvas.GetLeft(child);
            if (!double.IsNaN(left))
                newSize.Width = Math.Max(newSize.Width, left + child.DesiredSize.Width);
            else
                newSize.Width = Math.Max(newSize.Width, child.DesiredSize.Width);

            var top = InkCanvas.GetTop(child);
            if (!double.IsNaN(top))
                newSize.Height = Math.Max(newSize.Height, top + child.DesiredSize.Height);
            else
                newSize.Height = Math.Max(newSize.Height, child.DesiredSize.Height);
        }

        return newSize;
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
            var left = InkCanvas.GetLeft(child);
            if (!double.IsNaN(left))
            {
                x = left;
            }
            else
            {
                var right = InkCanvas.GetRight(child);

                if (!double.IsNaN(right)) x = arrangeSize.Width - child.DesiredSize.Width - right;
            }

            var top = InkCanvas.GetTop(child);
            if (!double.IsNaN(top))
            {
                y = top;
            }
            else
            {
                var bottom = InkCanvas.GetBottom(child);

                if (!double.IsNaN(bottom)) y = arrangeSize.Height - child.DesiredSize.Height - bottom;
            }

            child.Arrange(new Rect(new Point(x, y), child.DesiredSize));
        }

        return arrangeSize;
    }

    protected override void OnChildDesiredSizeChanged(UIElement child)
    {
        base.OnChildDesiredSizeChanged(child);

        // Invalid InkCanvasInnerCanvas' measure.
        InvalidateMeasure();
    }

    protected override UIElementCollection CreateUIElementCollection(FrameworkElement logicalParent)
    {
        // Replace the logical parent of the InnerCanvas children with our InkCanvas.
        return base.CreateUIElementCollection(InkCanvas);
    }

    protected override Geometry GetLayoutClip(Size layoutSlotSize)
    {
        // 
        // By default an FE will clip its content if the ink size exceeds the layout size (the final arrange size).
        // Since we are auto growing, the ink size is same as the desired size. So it ends up the strokes will be clipped
        // regardless ClipToBounds is set or not. 
        // We override the GetLayoutClip method so that we can bypass the default layout clip if ClipToBounds is set to false.
        if (ClipToBounds) return base.GetLayoutClip(layoutSlotSize);

        return null;
    }


    internal UIElement HitTestOnElements(Point point)
    {
        UIElement hitElement = null;

        // Do hittest.
        var hitTestResult = VisualTreeHelper.HitTest(this, point);

        // Now find out which element is hit if there is a result.
        if (hitTestResult != null)
        {
            DependencyObject currentObject = null;
            if (hitTestResult.VisualHit is Visual visual)
                currentObject = visual;
            else if (hitTestResult.VisualHit is Visual3D visual3D) currentObject = visual3D;

            while (currentObject != null)
            {
                var parent = VisualTreeHelper.GetParent(currentObject);
                if (parent == InkCanvas.InnerCanvas)
                {
                    // Break when we hit the inner canvas in the visual tree.
                    hitElement = currentObject as UIElement;
                    Debug.Assert(Children.Contains(hitElement), "The hit element should be a child of InnerCanvas.");
                    break;
                }

                currentObject = parent;
            }
        }

        return hitElement;
    }
}