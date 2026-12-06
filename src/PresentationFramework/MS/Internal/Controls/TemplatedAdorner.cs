// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      TemplatedAdorner applies the style provided in the ctor to a
//      control and provides a transform via GetDesiredTransform that
//      will cause the AdornedElementPlaceholder to be positioned directly
//      over the AdornedElement.
//
// See specs at Specs/Validation.mht
//

using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace MS.Internal.Controls;

internal sealed class TemplatedAdorner : Adorner
{
    private Control _child;

    public TemplatedAdorner(UIElement adornedElement, ControlTemplate adornerTemplate) : base(adornedElement)
    {
        Debug.Assert(adornedElement != null, "adornedElement should not be null");
        Debug.Assert(adornerTemplate != null, "adornerTemplate should not be null");

        Control control = new()
        {
            DataContext = Validation.GetErrors(adornedElement),
            //control.IsEnabled = false; // Hittest should not work on visual subtree
            IsTabStop = false, // Tab should not get into adorner layer
            Template = adornerTemplate
        };
        _child = control;
        AddVisualChild(_child);
    }

    public FrameworkElement ReferenceElement { get; set; }

    protected override int VisualChildrenCount => _child != null ? 1 : 0;

    public void ClearChild()
    {
        RemoveVisualChild(_child);
        _child = null;
    }

    public override GeneralTransform GetDesiredTransform(GeneralTransform transform)
    {
        if (ReferenceElement == null)
            return transform;

        GeneralTransformGroup group = new();
        if (transform != null) group.Children.Add(transform);

        var t = TransformToDescendant(ReferenceElement);
        if (t != null) group.Children.Add(t);
        return group;
    }

    protected override Visual GetVisualChild(int index)
    {
        if (_child == null || index != 0)
            throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange);

        return _child;
    }

    protected override Size MeasureOverride(Size constraint)
    {
        Debug.Assert(_child != null, "_child should not be null");

        if (ReferenceElement != null && AdornedElement != null &&
            AdornedElement.IsMeasureValid &&
            !DoubleUtil.AreClose(ReferenceElement.DesiredSize, AdornedElement.DesiredSize)
           )
            ReferenceElement.InvalidateMeasure();

        _child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

        return _child.DesiredSize;
    }


    protected override Size ArrangeOverride(Size size)
    {
        Size finalSize;

        finalSize = base.ArrangeOverride(size);

        _child?.Arrange(new Rect(new Point(), finalSize));
        return finalSize;
    }


    internal override bool NeedsUpdate(Size oldSize)
    {
        var result = base.NeedsUpdate(oldSize);
        var desired = AdornedElement.IsVisible ? Visibility.Visible : Visibility.Collapsed;
        if (desired != Visibility)
        {
            Visibility = desired;
            result = true;
        }

        return result;
    }
}