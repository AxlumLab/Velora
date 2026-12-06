// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      AdornedElementPlaceholder is an element used in a Binding.ErrorTemplate.
//      Its purpose is to mimic the height and width of the AdornedElement so that
//      other elements in Template can be arranged around or within it.
//
// See specs at Validation.mht
//

using System.Collections;
using System.ComponentModel;
using System.Windows.Markup;
using System.Windows.Media;
using MS.Internal.Controls;

namespace System.Windows.Controls;

[ContentProperty("Child")]
public class AdornedElementPlaceholder : FrameworkElement, IAddChild
{
    private UIElement _child;
    private TemplatedAdorner _templatedAdorner;


    public UIElement AdornedElement
    {
        get
        {
            var adorner = TemplatedAdorner;
            return adorner == null ? null : TemplatedAdorner.AdornedElement;
        }
    }


    [DefaultValue(null)]
    public virtual UIElement Child
    {
        get => _child;

        set
        {
            var old = _child;

            if (old != value)
            {
                RemoveVisualChild(old);
                //need to remove old element from logical tree
                RemoveLogicalChild(old);
                _child = value;

                AddVisualChild(_child);
                AddLogicalChild(value);

                InvalidateMeasure();
            }
        }
    }

    protected override int VisualChildrenCount => _child == null ? 0 : 1;

    protected internal override IEnumerator LogicalChildren =>
        // Could optimize this code by returning EmptyEnumerator.Instance if _child == null.
        new SingleChildEnumerator(_child);


    private TemplatedAdorner TemplatedAdorner
    {
        get
        {
            if (_templatedAdorner == null)
                // find the TemplatedAdorner
                if (TemplatedParent is FrameworkElement templateParent)
                {
                    _templatedAdorner = VisualTreeHelper.GetParent(templateParent) as TemplatedAdorner;

                    if (_templatedAdorner != null && _templatedAdorner.ReferenceElement == null)
                        _templatedAdorner.ReferenceElement = this;
                }

            return _templatedAdorner;
        }
    }

    void IAddChild.AddChild(object value)
    {
        // keeping consistent with other elements:  adding null is a no-op.
        if (value == null)
            return;

        if (value is not UIElement)
            throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, value.GetType(), typeof(UIElement)),
                nameof(value));

        if (Child != null)
            throw new ArgumentException(SR.Format(SR.CanOnlyHaveOneChild, GetType(), value.GetType()));

        Child = (UIElement)value;
    }

    void IAddChild.AddText(string text)
    {
        XamlSerializerUtil.ThrowIfNonWhiteSpaceInAddText(text, this);
    }

    protected override Visual GetVisualChild(int index)
    {
        if (_child == null || index != 0)
            throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange);
        return _child;
    }

    protected override void OnInitialized(EventArgs e)
    {
        if (TemplatedParent == null)
            throw new InvalidOperationException(SR.AdornedElementPlaceholderMustBeInTemplate);

        base.OnInitialized(e);
    }


    protected override Size MeasureOverride(Size constraint)
    {
        if (TemplatedParent == null)
            throw new InvalidOperationException(SR.AdornedElementPlaceholderMustBeInTemplate);

        if (AdornedElement == null)
            return new Size(0, 0);

        var desiredSize = AdornedElement.RenderSize;
        var child = Child;

        child?.Measure(desiredSize);

        return desiredSize;
    }

    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        var child = Child;

        child?.Arrange(new Rect(arrangeBounds));

        return arrangeBounds;
    }
}