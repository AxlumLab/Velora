// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using MS.Internal;

namespace System.Windows.Controls.Primitives;

public class ToolBarOverflowPanel : Panel
{
    public static readonly DependencyProperty WrapWidthProperty =
        DependencyProperty.Register(
            "WrapWidth",
            typeof(double),
            typeof(ToolBarOverflowPanel),
            new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsMeasure),
            IsWrapWidthValid);

    private Size _panelSize;


    private double _wrapWidth; // calculated in MeasureOverride and used in ArrangeOverride

    public double WrapWidth
    {
        get => (double)GetValue(WrapWidthProperty);

        set => SetValue(WrapWidthProperty, value);
    }


    private ToolBar ToolBar => TemplatedParent as ToolBar;

    private ToolBarPanel ToolBarPanel
    {
        get
        {
            var tb = ToolBar;
            return tb?.ToolBarPanel;
        }
    }

    private static bool IsWrapWidthValid(object value)
    {
        var v = (double)value;
        return double.IsNaN(v) || (DoubleUtil.GreaterThanOrClose(v, 0d) && !double.IsPositiveInfinity(v));
    }

    protected override Size MeasureOverride(Size constraint)
    {
        Size curLineSize = new();
        _panelSize = new Size();
        _wrapWidth = double.IsNaN(WrapWidth) ? constraint.Width : WrapWidth;
        var children = InternalChildren;
        var childrenCount = children.Count;

        // Add ToolBar items which have IsOverflowItem = true
        var toolBarPanel = ToolBarPanel;
        if (toolBarPanel != null)
        {
            // Go through the generated items collection and add to the children collection
            // any that are marked IsOverFlowItem but aren't already in the children collection.
            //
            // The order of both collections matters.
            //
            // It is assumed that any children that were removed from generated items will have
            // already been removed from the children collection.
            var generatedItemsCollection = toolBarPanel.GeneratedItemsCollection;
            var generatedItemsCount = generatedItemsCollection != null ? generatedItemsCollection.Count : 0;
            var childrenIndex = 0;
            for (var i = 0; i < generatedItemsCount; i++)
            {
                var child = generatedItemsCollection[i];
                if (child != null && ToolBar.GetIsOverflowItem(child) && child is not Separator)
                {
                    if (childrenIndex < childrenCount)
                    {
                        if (children[childrenIndex] != child)
                        {
                            children.Insert(childrenIndex, child);
                            childrenCount++;
                        }
                    }
                    else
                    {
                        children.Add(child);
                        childrenCount++;
                    }

                    childrenIndex++;
                }
            }

            Debug.Assert(childrenIndex == childrenCount,
                "ToolBarOverflowPanel.Children count mismatch after transferring children from GeneratedItemsCollection.");
        }

        // Measure all children to determine if we need to increase desired wrapWidth
        for (var i = 0; i < childrenCount; i++)
        {
            var child = children[i];

            child.Measure(constraint);

            var childDesiredSize = child.DesiredSize;
            if (DoubleUtil.GreaterThan(childDesiredSize.Width, _wrapWidth)) _wrapWidth = childDesiredSize.Width;
        }

        // wrapWidth should not be bigger than constraint.Width
        _wrapWidth = Math.Min(_wrapWidth, constraint.Width);

        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            var sz = child.DesiredSize;

            if (DoubleUtil.GreaterThan(curLineSize.Width + sz.Width, _wrapWidth)) //need to switch to another line
            {
                _panelSize.Width = Math.Max(curLineSize.Width, _panelSize.Width);
                _panelSize.Height += curLineSize.Height;
                curLineSize = sz;

                if (DoubleUtil.GreaterThan(sz.Width,
                        _wrapWidth)) //the element is wider then the constraint - give it a separate line
                {
                    _panelSize.Width = Math.Max(sz.Width, _panelSize.Width);
                    _panelSize.Height += sz.Height;
                    curLineSize = new Size();
                }
            }
            else //continue to accumulate a line
            {
                curLineSize.Width += sz.Width;
                curLineSize.Height = Math.Max(sz.Height, curLineSize.Height);
            }
        }

        //the last line size, if any should be added
        _panelSize.Width = Math.Max(curLineSize.Width, _panelSize.Width);
        _panelSize.Height += curLineSize.Height;

        return _panelSize;
    }

    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        var firstInLine = 0;
        Size curLineSize = new();
        var accumulatedHeight = 0d;
        _wrapWidth = Math.Min(_wrapWidth, arrangeBounds.Width);

        var children = Children;
        for (var i = 0; i < children.Count; i++)
        {
            var sz = children[i].DesiredSize;

            if (DoubleUtil.GreaterThan(curLineSize.Width + sz.Width, _wrapWidth)) //need to switch to another line
            {
                // Arrange the items in the current line not including the current
                arrangeLine(accumulatedHeight, curLineSize.Height, firstInLine, i);
                accumulatedHeight += curLineSize.Height;

                // Current item will be first on the next line
                firstInLine = i;
                curLineSize = sz;
            }
            else //continue to accumulate a line
            {
                curLineSize.Width += sz.Width;
                curLineSize.Height = Math.Max(sz.Height, curLineSize.Height);
            }
        }

        arrangeLine(accumulatedHeight, curLineSize.Height, firstInLine, children.Count);

        return _panelSize;
    }

    protected override UIElementCollection CreateUIElementCollection(FrameworkElement logicalParent)
    {
        // we ignore the Logical Parent (this) if we have ToolBar as our TemplatedParent
        return new UIElementCollection(this, TemplatedParent == null ? logicalParent : null);
    }

    private void arrangeLine(double y, double lineHeight, int start, int end)
    {
        double x = 0;
        var children = Children;
        for (var i = start; i < end; i++)
        {
            var child = children[i];
            child.Arrange(new Rect(x, y, child.DesiredSize.Width, lineHeight));
            x += child.DesiredSize.Width;
        }
    }
}