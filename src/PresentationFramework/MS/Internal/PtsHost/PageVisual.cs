// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Visual representing a PTS page.
//

using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;

namespace MS.Internal.PtsHost;

internal class PageVisual : DrawingVisual, IContentHost
{
    private readonly WeakReference _owner;


    private Brush _backgroundBrush;

    private Rect _renderBounds;

    internal PageVisual(FlowDocumentPage owner)
    {
        _owner = new WeakReference(owner);
    }

    internal Visual Child
    {
        get
        {
            var vc = Children;
            Debug.Assert(vc.Count <= 1);
            return vc.Count == 0 ? null : vc[0];
        }
        set
        {
            var vc = Children;
            Debug.Assert(vc.Count <= 1);
            if (vc.Count == 0)
                vc.Add(value);
            else if (vc[0] != value) vc[0] = value;
            // else Visual child is the same as already stored; do nothing.
        }
    }


    IInputElement IContentHost.InputHitTest(Point point)
    {
        if (_owner.Target is IContentHost host) return host.InputHitTest(point);
        return null;
    }

    ReadOnlyCollection<Rect> IContentHost.GetRectangles(ContentElement child)
    {
        if (_owner.Target is IContentHost host) return host.GetRectangles(child);
        return [];
    }

    IEnumerator<IInputElement> IContentHost.HostedElements
    {
        get
        {
            if (_owner.Target is IContentHost host) return host.HostedElements;
            return null;
        }
    }

    void IContentHost.OnChildDesiredSizeChanged(UIElement child)
    {
        var host = _owner.Target as IContentHost;
        host?.OnChildDesiredSizeChanged(child);
    }

    internal void DrawBackground(Brush backgroundBrush, Rect renderBounds)
    {
        if (_backgroundBrush != backgroundBrush || _renderBounds != renderBounds)
        {
            _backgroundBrush = backgroundBrush;
            _renderBounds = renderBounds;

            // Open DrawingContext and draw background.
            // If background is not set, Open will clean the render data, but it
            // will preserve visual children.
            using var dc = RenderOpen();
            if (_backgroundBrush != null)
                dc.DrawRectangle(_backgroundBrush, null, _renderBounds);
            else
                dc.DrawRectangle(Brushes.Transparent, null, _renderBounds);
        }
    }

    internal void ClearDrawingContext()
    {
        var ctx = RenderOpen();
        ctx?.Close();
    }
}