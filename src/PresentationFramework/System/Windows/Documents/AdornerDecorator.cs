// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
//
// Description: 
//              AdornerDecorator class.
//              See spec at: AdornerLayer Spec.htm
// 

using System.Windows.Controls;
using System.Windows.Media;

namespace System.Windows.Documents;

internal class NonLogicalAdornerDecorator : AdornerDecorator
{
    public override UIElement Child
    {
        get => IntChild;
        set
        {
            if (IntChild != value)
            {
                RemoveVisualChild(IntChild);
                RemoveVisualChild(AdornerLayer);
                IntChild = value;
                if (value != null)
                {
                    AddVisualChild(value);
                    AddVisualChild(AdornerLayer);
                }

                InvalidateMeasure();
            }
        }
    }
}

public class AdornerDecorator : Decorator
{
    public AdornerDecorator()
    {
        AdornerLayer = new AdornerLayer();
    }


    public AdornerLayer AdornerLayer { get; }


    public override UIElement Child
    {
        get => base.Child;
        set
        {
            Visual old = base.Child;

            if (old == value) return;

            if (value == null)
            {
                base.Child = null;
                RemoveVisualChild(AdornerLayer);
            }
            else
            {
                base.Child = value;
                if (null == old) AddVisualChild(AdornerLayer);
            }
        }
    }

    protected override int VisualChildrenCount
    {
        get
        {
            if (base.Child != null) return 2; // One for the child and one for the adorner layer.

            return 0;
        }
    }


    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 6;


    protected override Size MeasureOverride(Size constraint)
    {
        var desiredSize = base.MeasureOverride(constraint);
        if (VisualTreeHelper.GetParent(AdornerLayer) != null)
            // We don't really care about the size of the AdornerLayer-- we'll
            // always just make the AdornerDecorator the full desiredSize.  But
            // we need to measure it anyway, to make sure Adorners render.
            AdornerLayer.Measure(constraint);
        return desiredSize;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var inkSize = base.ArrangeOverride(finalSize);

        if (VisualTreeHelper.GetParent(AdornerLayer) != null) AdornerLayer.Arrange(new Rect(finalSize));

        return inkSize;
    }

    protected override Visual GetVisualChild(int index)
    {
        if (base.Child == null)
            throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange);

        return index switch
        {
            0 => base.Child,
            1 => AdornerLayer,
            _ => throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange)
        };
    }
}