// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Data;
using System.Windows.Media;

namespace System.Windows.Controls.Primitives;

public class SelectiveScrollingGrid : Grid
{
    public static readonly DependencyProperty SelectiveScrollingOrientationProperty =
        DependencyProperty.RegisterAttached(
            "SelectiveScrollingOrientation",
            typeof(SelectiveScrollingOrientation),
            typeof(SelectiveScrollingGrid),
            new FrameworkPropertyMetadata(SelectiveScrollingOrientation.Both, OnSelectiveScrollingOrientationChanged));

    public static SelectiveScrollingOrientation GetSelectiveScrollingOrientation(DependencyObject obj)
    {
        return (SelectiveScrollingOrientation)obj.GetValue(SelectiveScrollingOrientationProperty);
    }

    public static void SetSelectiveScrollingOrientation(DependencyObject obj, SelectiveScrollingOrientation value)
    {
        obj.SetValue(SelectiveScrollingOrientationProperty, value);
    }

    private static void OnSelectiveScrollingOrientationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var element = d as UIElement;
        var orientation = (SelectiveScrollingOrientation)e.NewValue;
        var scrollViewer = DataGridHelper.FindVisualParent<ScrollViewer>(element);
        if (scrollViewer != null && element != null)
        {
            var transform = element.RenderTransform;

            if (transform != null)
            {
                BindingOperations.ClearBinding(transform, TranslateTransform.XProperty);
                BindingOperations.ClearBinding(transform, TranslateTransform.YProperty);
            }

            if (orientation == SelectiveScrollingOrientation.Both)
            {
                element.RenderTransform = null;
            }
            else
            {
                TranslateTransform translateTransform = new();

                // Add binding to XProperty of transform if orientation is not horizontal
                if (orientation != SelectiveScrollingOrientation.Horizontal)
                {
                    Binding horizontalBinding = new("ContentHorizontalOffset")
                    {
                        Source = scrollViewer
                    };
                    BindingOperations.SetBinding(translateTransform, TranslateTransform.XProperty, horizontalBinding);
                }

                // Add binding to YProperty of transfrom if orientation is not vertical
                if (orientation != SelectiveScrollingOrientation.Vertical)
                {
                    Binding verticalBinding = new("ContentVerticalOffset")
                    {
                        Source = scrollViewer
                    };
                    BindingOperations.SetBinding(translateTransform, TranslateTransform.YProperty, verticalBinding);
                }

                element.RenderTransform = translateTransform;
            }
        }
    }
}