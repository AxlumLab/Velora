// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Info needed to draw decorations on objects
//
//              See spec at AdornerLayer Spec.htm
// 

using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Internal;

// DoubleUtil

namespace System.Windows.Documents;

public abstract class Adorner : FrameworkElement
{
    private bool _isClipEnabled;


    protected Adorner(UIElement adornedElement)
    {
        ArgumentNullException.ThrowIfNull(adornedElement);

        AdornedElement = adornedElement;
        _isClipEnabled = false;

        // Bug 1383424: We need to make sure our FlowDirection is always that of our adorned element.
        // Need to allow derived class constructor to execute first
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Normal,
            new DispatcherOperationCallback(CreateFlowDirectionBinding), this);
    }


    internal Geometry AdornerClip
    {
        get => Clip;
        set => Clip = value;
    }


    internal Transform AdornerTransform
    {
        get => RenderTransform;
        set => RenderTransform = value;
    }

    public UIElement AdornedElement { get; }

    public bool IsClipEnabled
    {
        get => _isClipEnabled;

        set
        {
            _isClipEnabled = value;
            InvalidateArrange();
            AdornerLayer.GetAdornerLayer(AdornedElement).InvalidateArrange();
        }
    }


    protected override Size MeasureOverride(Size constraint)
    {
        Size desiredSize;

        desiredSize = new Size(AdornedElement.RenderSize.Width, AdornedElement.RenderSize.Height);

        var count = VisualChildrenCount;
        for (var i = 0; i < count; i++)
        {
            var ch = GetVisualChild(i) as UIElement;
            ch?.Measure(desiredSize);
        }

        return desiredSize;
    }

    protected override Geometry GetLayoutClip(Size layoutSlotSize)
    {
        return null;
    }


    public virtual GeneralTransform GetDesiredTransform(GeneralTransform transform)
    {
        return transform;
    }


    // Callback for binding the FlowDirection property.
    private static object CreateFlowDirectionBinding(object o)
    {
        var adorner = (Adorner)o;
        Binding binding = new("FlowDirection")
        {
            Mode = BindingMode.OneWay,
            Source = adorner.AdornedElement
        };
        adorner.SetBinding(FlowDirectionProperty, binding);

        return null;
    }

    internal virtual bool NeedsUpdate(Size oldSize)
    {
        return !DoubleUtil.AreClose(AdornedElement.RenderSize, oldSize);
    }
}