// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      AdornerPresentationContext knows that annotation components are wrapped 
//      in an AnnotationAdorner and hosted in the AdornerLayer. Note, implementation-wise 
//      a new PresentationContext is created for every annotation component. Executing 
//      operations on a presentation context for a different annotation component 
//      (located in the same adorner layer) works, but is slower than using the 
//      presentation context stored in the annotation component.
//

using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace MS.Internal.Annotations.Component;

internal sealed class AdornerPresentationContext : PresentationContext
{
    private static readonly Dictionary<Type, int> s_ZLevel = new();

    private static readonly Dictionary<int, ZRange> s_ZRanges = new();

    private readonly AdornerLayer _adornerLayer;


    private AnnotationAdorner _annotationAdorner;

    private AdornerPresentationContext(AdornerLayer adornerLayer, AnnotationAdorner adorner)
    {
        ArgumentNullException.ThrowIfNull(adornerLayer);

        _adornerLayer = adornerLayer;
        if (adorner != null)
        {
            if (adorner.AnnotationComponent == null)
                throw new ArgumentNullException("annotation component");
            if (adorner.AnnotationComponent.PresentationContext != null)
                throw new InvalidOperationException(SR.Format(SR.ComponentAlreadyInPresentationContext,
                    adorner.AnnotationComponent));
            _annotationAdorner = adorner;
        }
    }


    public override UIElement Host => _adornerLayer;

    public override PresentationContext EnclosingContext
    {
        get
        {
            if (VisualTreeHelper.GetParent(_adornerLayer) is not Visual parent) return null;

            var parentLayer = AdornerLayer.GetAdornerLayer((UIElement)parent);
            if (parentLayer == null) return null;

            PresentationContext p = new AdornerPresentationContext(parentLayer, null);

            return p;
        }
    }


    internal static void HostComponent(AdornerLayer adornerLayer, IAnnotationComponent component,
        UIElement annotatedElement, bool reorder)
    {
        AnnotationAdorner newAdorner = new(component, annotatedElement);
        // Create the context for the layer and adorner, make sure the adorner's component has its context.
        newAdorner.AnnotationComponent.PresentationContext = new AdornerPresentationContext(adornerLayer, newAdorner);

        var level = GetComponentLevel(component);

        if (reorder) component.ZOrder = GetNextZOrder(adornerLayer, level);

        adornerLayer.Add(newAdorner, ComponentToAdorner(component.ZOrder, level));
    }


    internal static void SetTypeZLevel(Type type, int level)
    {
        Invariant.Assert(level >= 0, "level is < 0");
        Invariant.Assert(type != null, "type is null");

        s_ZLevel[type] = level;
    }

    internal static void SetZLevelRange(int level, int min, int max)
    {
        if (!s_ZRanges.ContainsKey(level)) s_ZRanges.Add(level, new ZRange(min, max));
    }


    public override void AddToHost(IAnnotationComponent component)
    {
        ArgumentNullException.ThrowIfNull(component);

        HostComponent(_adornerLayer, component, component.AnnotatedElement, false);
    }

    public override void RemoveFromHost(IAnnotationComponent component, bool reorder)
    {
        ArgumentNullException.ThrowIfNull(component);

        if (IsInternalComponent(component))
        {
            _annotationAdorner.AnnotationComponent.PresentationContext = null;
            _adornerLayer.Remove(_annotationAdorner);
            _annotationAdorner.RemoveChildren();
            _annotationAdorner = null;
        }
        else
        {
            // need to find annotation adorner in layer, remove it and do house-keeping
            var foundAdorner = FindAnnotationAdorner(component);

            if (foundAdorner == null)
                throw new InvalidOperationException(SR.Format(SR.ComponentNotInPresentationContext, component));

            _adornerLayer.Remove(foundAdorner);
            foundAdorner.RemoveChildren();

            // now get rid of reference from presentation context of annotation component to annotation adorner
            var p = component.PresentationContext as AdornerPresentationContext;

            p?.ResetInternalAnnotationAdorner();

            // finally get rid of reference from annotation component to presentation context
            component.PresentationContext = null;
        }
    }

    public override void InvalidateTransform(IAnnotationComponent component)
    {
        var adorner = GetAnnotationAdorner(component);
        adorner.InvalidateTransform();
    }

    public override void BringToFront(IAnnotationComponent component)
    {
        var adorner = GetAnnotationAdorner(component);
        var level = GetComponentLevel(component);
        var nextLevel = GetNextZOrder(_adornerLayer, level);

        // Only change the ZOrder if its not already on the top
        if (nextLevel != component.ZOrder + 1)
        {
            component.ZOrder = nextLevel;
            _adornerLayer.SetAdornerZOrder(adorner, ComponentToAdorner(component.ZOrder, level));
        }
    }

    public override void SendToBack(IAnnotationComponent component)
    {
        var adorner = GetAnnotationAdorner(component);
        var level = GetComponentLevel(component);

        // Only change the ZOrder if its not already on the bottom
        if (0 != component.ZOrder)
        {
            component.ZOrder = 0;
            UpdateComponentZOrder(component);
        }
    }

    public override bool Equals(object o)
    {
        var p = o as AdornerPresentationContext;

        if (p != null) return p._adornerLayer == _adornerLayer;

        return false;
    }

    public static bool operator ==(AdornerPresentationContext left, AdornerPresentationContext right)
    {
        if ((object)left == null)
            return (object)right == null;

        return left.Equals(right);
    }

    public static bool operator !=(AdornerPresentationContext c1, AdornerPresentationContext c2)
    {
        return !(c1 == c2);
    }

    public override int GetHashCode()
    {
        return _adornerLayer.GetHashCode();
    }


    public void UpdateComponentZOrder(IAnnotationComponent component)
    {
        Invariant.Assert(component != null, "null component");

        //check Z-order range for this level
        var level = GetComponentLevel(component);
        //get the component's adorner
        var adorner = FindAnnotationAdorner(component);
        if (adorner == null)
            return;

        //set the adorner z-order
        _adornerLayer.SetAdornerZOrder(adorner, ComponentToAdorner(component.ZOrder, level));

        var adorners = GetTopAnnotationAdorners(level, component);
        if (adorners == null)
            return;

        var lastZOrder = component.ZOrder + 1;
        foreach (var topAdorner in adorners)
        {
            topAdorner.AnnotationComponent.ZOrder = lastZOrder;
            _adornerLayer.SetAdornerZOrder(topAdorner, ComponentToAdorner(lastZOrder, level));
            lastZOrder++;
        }
    }


    private void ResetInternalAnnotationAdorner()
    {
        _annotationAdorner = null;
    }

    private bool IsInternalComponent(IAnnotationComponent component)
    {
        return _annotationAdorner != null && component == _annotationAdorner.AnnotationComponent;
    }

    private AnnotationAdorner FindAnnotationAdorner(IAnnotationComponent component)
    {
        if (_adornerLayer == null) return null;

        foreach (var adorner in _adornerLayer.GetAdorners(component.AnnotatedElement))
            if (adorner is AnnotationAdorner annotationAdorner && annotationAdorner.AnnotationComponent == component)
                return annotationAdorner;

        return null;
    }

    private List<AnnotationAdorner> GetTopAnnotationAdorners(int level, IAnnotationComponent component)
    {
        List<AnnotationAdorner> res = new();

        var count = VisualTreeHelper.GetChildrenCount(_adornerLayer);
        if (count == 0)
            return res;

        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(_adornerLayer, i);
            if (child is AnnotationAdorner adorner)
            {
                var childComponent = adorner.AnnotationComponent;
                if (childComponent != component &&
                    GetComponentLevel(childComponent) == level &&
                    childComponent.ZOrder >= component.ZOrder)
                    AddAdorner(res, adorner);
            }
        }

        return res;
    }

    private void AddAdorner(List<AnnotationAdorner> adorners, AnnotationAdorner adorner)
    {
        Debug.Assert(adorners != null && adorner != null, "null adorners list or adorner");

        var index = 0;
        if (adorners.Count > 0)
            for (index = adorners.Count; index > 0; index--)
                if (adorners[index - 1].AnnotationComponent.ZOrder <= adorner.AnnotationComponent.ZOrder)
                    break;

        adorners.Insert(index, adorner);
    }

    private static int GetNextZOrder(AdornerLayer adornerLayer, int level)
    {
        Invariant.Assert(adornerLayer != null, "null adornerLayer");

        var res = 0;

        var count = VisualTreeHelper.GetChildrenCount(adornerLayer);
        if (count == 0)
            return res;

        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(adornerLayer, i);
            if (child is AnnotationAdorner adorner)
                if (GetComponentLevel(adorner.AnnotationComponent) == level &&
                    adorner.AnnotationComponent.ZOrder >= res)
                    res = adorner.AnnotationComponent.ZOrder + 1;
        }

        return res;
    }

    private AnnotationAdorner GetAnnotationAdorner(IAnnotationComponent component)
    {
        ArgumentNullException.ThrowIfNull(component);

        //find the adornerLayer
        var adorner = _annotationAdorner;
        if (!IsInternalComponent(component))
        {
            adorner = FindAnnotationAdorner(component);

            if (adorner == null)
                throw new InvalidOperationException(SR.Format(SR.ComponentNotInPresentationContext, component));
        }

        return adorner;
    }

    private static int GetComponentLevel(IAnnotationComponent component)
    {
        var type = component.GetType();

        return s_ZLevel.TryGetValue(type, out var value) ? value : 0;
    }

    private static int ComponentToAdorner(int zOrder, int level)
    {
        var res = zOrder;

        if (s_ZRanges.TryGetValue(level, out var range))
        {
            //adjust the Z-order (shift it with the minimal value for this range)
            //that way the component does need to know the range for its type that is 
            // set by the application. It always sets the z-order as it starts from 0
            res += range.Min;

            if (res < range.Min)
                res = range.Min;

            if (res > range.Max)
                res = range.Max;
        }

        return res;
    }


    private readonly struct ZRange
    {
        public ZRange(int min, int max)
        {
            // Swap values if needed
            if (min > max)
            {
                var num = min;
                min = max;
                max = num;
            }

            Min = min;
            Max = max;
        }

        public int Min { get; }
        public int Max { get; }
    }
}