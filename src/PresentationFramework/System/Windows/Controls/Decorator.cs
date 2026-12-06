// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Contains the Decorator class.
//              Spec at Decorator.xml
//

using System.Collections;
using System.ComponentModel;
using System.Windows.Markup;
using System.Windows.Media;
using MS.Internal.Controls;

// IAddChild, ContentPropertyAttribute

namespace System.Windows.Controls;

[Localizability(LocalizationCategory.Ignore, Readability = Readability.Unreadable)]
[ContentProperty("Child")]
public class Decorator : FrameworkElement, IAddChild
{
    [DefaultValue(null)]
    public virtual UIElement Child
    {
        get => IntChild;

        set
        {
            if (IntChild != value)
            {
                // notify the visual layer that the old child has been removed.
                RemoveVisualChild(IntChild);

                //need to remove old element from logical tree
                RemoveLogicalChild(IntChild);

                IntChild = value;

                AddLogicalChild(value);
                // notify the visual layer about the new child.
                AddVisualChild(value);

                InvalidateMeasure();
            }
        }
    }

    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            if (IntChild == null) return EmptyEnumerator.Instance;

            return new SingleChildEnumerator(IntChild);
        }
    }


    protected override int VisualChildrenCount => IntChild == null ? 0 : 1;


    internal UIElement IntChild { get; set; }

    void IAddChild.AddChild(object value)
    {
        if (value is not UIElement)
            throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, value.GetType(), typeof(UIElement)),
                nameof(value));

        if (Child != null) throw new ArgumentException(SR.Format(SR.CanOnlyHaveOneChild, GetType(), value.GetType()));

        Child = (UIElement)value;
    }

    void IAddChild.AddText(string text)
    {
        XamlSerializerUtil.ThrowIfNonWhiteSpaceInAddText(text, this);
    }

    protected override Visual GetVisualChild(int index)
    {
        if (IntChild == null
            || index != 0)
            throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange);

        return IntChild;
    }

    protected override Size MeasureOverride(Size constraint)
    {
        var child = Child;
        if (child != null)
        {
            child.Measure(constraint);
            return child.DesiredSize;
        }

        return new Size();
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        var child = Child;
        child?.Arrange(new Rect(arrangeSize));
        return arrangeSize;
    }
}