// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Implementation of a UniformGrid that evenly distributes
//              space among its children
//
//              NewsClient is defining this Panel because it wants a 
//              multi-row, multi-column display of news items in the Pod;
//              Grid can be databound, but it does not do auto-indexing,
//              meaning that all of the generated items would be laid out 
//              on top of each other.  Rather than subclassing Grid to 
//              introduce this auto-indexing behavior, it seemed more
//              straightforward to construct this straightforward panel.
//

namespace System.Windows.Controls.Primitives;

public class UniformGrid : Panel
{
    public static readonly DependencyProperty FirstColumnProperty =
        DependencyProperty.Register(
            "FirstColumn",
            typeof(int),
            typeof(UniformGrid),
            new FrameworkPropertyMetadata(
                0,
                FrameworkPropertyMetadataOptions.AffectsMeasure),
            ValidateFirstColumn);

    public static readonly DependencyProperty ColumnsProperty =
        DependencyProperty.Register(
            "Columns",
            typeof(int),
            typeof(UniformGrid),
            new FrameworkPropertyMetadata(
                0,
                FrameworkPropertyMetadataOptions.AffectsMeasure),
            ValidateColumns);

    public static readonly DependencyProperty RowsProperty =
        DependencyProperty.Register(
            "Rows",
            typeof(int),
            typeof(UniformGrid),
            new FrameworkPropertyMetadata(
                0,
                FrameworkPropertyMetadataOptions.AffectsMeasure),
            ValidateRows);

    private int _columns;


    private int _rows;

    public int FirstColumn
    {
        get => (int)GetValue(FirstColumnProperty);
        set => SetValue(FirstColumnProperty, value);
    }

    public int Columns
    {
        get => (int)GetValue(ColumnsProperty);
        set => SetValue(ColumnsProperty, value);
    }

    public int Rows
    {
        get => (int)GetValue(RowsProperty);
        set => SetValue(RowsProperty, value);
    }

    private static bool ValidateFirstColumn(object o)
    {
        return (int)o >= 0;
    }

    private static bool ValidateColumns(object o)
    {
        return (int)o >= 0;
    }

    private static bool ValidateRows(object o)
    {
        return (int)o >= 0;
    }


    protected override Size MeasureOverride(Size constraint)
    {
        UpdateComputedValues();

        Size childConstraint = new(constraint.Width / _columns, constraint.Height / _rows);
        var maxChildDesiredWidth = 0.0;
        var maxChildDesiredHeight = 0.0;

        //  Measure each child, keeping track of maximum desired width and height.
        for (int i = 0, count = InternalChildren.Count; i < count; ++i)
        {
            var child = InternalChildren[i];

            // Measure the child.
            child.Measure(childConstraint);
            var childDesiredSize = child.DesiredSize;

            if (maxChildDesiredWidth < childDesiredSize.Width) maxChildDesiredWidth = childDesiredSize.Width;

            if (maxChildDesiredHeight < childDesiredSize.Height) maxChildDesiredHeight = childDesiredSize.Height;
        }

        return new Size(maxChildDesiredWidth * _columns, maxChildDesiredHeight * _rows);
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        Rect childBounds = new(0, 0, arrangeSize.Width / _columns, arrangeSize.Height / _rows);
        var xStep = childBounds.Width;
        var xBound = arrangeSize.Width - 1.0;

        childBounds.X += childBounds.Width * FirstColumn;

        // Arrange and Position each child to the same cell size
        foreach (UIElement child in InternalChildren)
        {
            child.Arrange(childBounds);

            // only advance to the next grid cell if the child was not collapsed
            if (child.Visibility != Visibility.Collapsed)
            {
                childBounds.X += xStep;
                if (childBounds.X >= xBound)
                {
                    childBounds.Y += childBounds.Height;
                    childBounds.X = 0;
                }
            }
        }

        return arrangeSize;
    }


    private void UpdateComputedValues()
    {
        _columns = Columns;
        _rows = Rows;

        //parameter checking. 
        if (FirstColumn >= _columns)
            //NOTE: maybe we shall throw here. But this is somewhat out of 
            //the MCC itself. We need a whole new panel spec.
            FirstColumn = 0;

        if (_rows == 0 || _columns == 0)
        {
            var nonCollapsedCount = 0;

            // First compute the actual # of non-collapsed children to be laid out
            for (int i = 0, count = InternalChildren.Count; i < count; ++i)
            {
                var child = InternalChildren[i];
                if (child.Visibility != Visibility.Collapsed) nonCollapsedCount++;
            }

            // to ensure that we have at leat one row & column, make sure
            // that nonCollapsedCount is at least 1
            if (nonCollapsedCount == 0) nonCollapsedCount = 1;

            if (_rows == 0)
            {
                if (_columns > 0)
                {
                    // take FirstColumn into account, because it should really affect the result
                    _rows = (nonCollapsedCount + FirstColumn + (_columns - 1)) / _columns;
                }
                else
                {
                    // both rows and columns are unset -- lay out in a square
                    _rows = (int)Math.Sqrt(nonCollapsedCount);
                    if (_rows * _rows < nonCollapsedCount) _rows++;
                    _columns = _rows;
                }
            }
            else if (_columns == 0)
            {
                // guaranteed that _rows is not 0, because we're in the else clause of the check for _rows == 0
                _columns = (nonCollapsedCount + (_rows - 1)) / _rows;
            }
        }
    }
}