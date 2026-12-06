// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      AnnotationAdorner wraps an IAnnotationComponent.  Its the bridge
//      between the component and the adorner layer.
//

using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace MS.Internal.Annotations.Component;

internal sealed class AnnotationAdorner : Adorner
{
    private UIElement _annotatedElement;


    public AnnotationAdorner(IAnnotationComponent component, UIElement annotatedElement) : base(annotatedElement)
    {
        //The summary on top of the file says:-
        //The wrapped component must be at least a UIElement
        if (component is UIElement)
        {
            AnnotationComponent = component;
            // wrapped annotation component is added as visual child
            AddVisualChild((UIElement)AnnotationComponent);
        }
        else
        {
            throw new ArgumentException(SR.AnnotationAdorner_NotUIElement, nameof(component));
        }
    }

    protected override int VisualChildrenCount => AnnotationComponent != null ? 1 : 0;


    internal IAnnotationComponent AnnotationComponent { get; private set; }


    public override GeneralTransform GetDesiredTransform(GeneralTransform transform)
    {
        //if the component is not visual we do not need this
        if (AnnotationComponent is not UIElement)
            return null;

        // Give the superclass a chance to modify the transform
        transform = base.GetDesiredTransform(transform);

        var compTransform = AnnotationComponent.GetDesiredTransform(transform);

        // if the annotated element is null this component must be unloaded.
        //Temporary return null until the PageViewer Load/Unload bug is fixed
        //Convert it to an exception after that.
        if (AnnotationComponent.AnnotatedElement == null)
            return null;

        if (compTransform == null)
        {
            // We need to store the element we are registering on.  It may not
            // be available from the annotation component later.
            _annotatedElement = AnnotationComponent.AnnotatedElement;

            // Wait for valid text view
            _annotatedElement.LayoutUpdated += OnLayoutUpdated;
            return transform;
        }

        return compTransform;
    }


    protected override Visual GetVisualChild(int index)
    {
        if (index != 0 || AnnotationComponent == null)
            throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange);

        return (UIElement)AnnotationComponent;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        Size childConstraint = new(double.PositiveInfinity, double.PositiveInfinity);

        Invariant.Assert(AnnotationComponent != null,
            "AnnotationAdorner should only have one child - the annotation component.");

        ((UIElement)AnnotationComponent).Measure(childConstraint);

        return new Size(0, 0);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        Invariant.Assert(AnnotationComponent != null,
            "AnnotationAdorner should only have one child - the annotation component.");

        ((UIElement)AnnotationComponent).Arrange(new Rect(((UIElement)AnnotationComponent).DesiredSize));

        return finalSize;
    }


    internal void RemoveChildren()
    {
        RemoveVisualChild((UIElement)AnnotationComponent);
        AnnotationComponent = null;
    }

    internal void InvalidateTransform()
    {
        var adornerLayer = (AdornerLayer)VisualTreeHelper.GetParent(this);

        InvalidateMeasure();
        adornerLayer.InvalidateVisual();
    }


    private void OnLayoutUpdated(object sender, EventArgs args)
    {
        // Unregister for the event
        _annotatedElement.LayoutUpdated -= OnLayoutUpdated;
        _annotatedElement = null;

        // If there are still annotations to display, update the UI
        if (AnnotationComponent.AttachedAnnotations.Count > 0)
        {
            AnnotationComponent.PresentationContext.Host.InvalidateMeasure();
            InvalidateMeasure();
        }
    }
}