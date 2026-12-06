// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: Drawing is the base Drawing class that defines the standard
//              interface which Drawing's must implement.  

using System.Windows.Media.Animation;
using System.Windows.Media.Composition;

namespace System.Windows.Media;

[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public abstract partial class Drawing : Animatable, IDrawingContent, DUCE.IResource
{
    internal Drawing()
    {
    }


    public Rect Bounds
    {
        get
        {
            ReadPreamble();

            return GetBounds();
        }
    }


    Rect IDrawingContent.GetContentBounds(BoundsDrawingContextWalker ctx)
    {
        Debug.Assert(ctx != null);

        WalkCurrentValue(ctx);

        return ctx.Bounds;
    }

    void IDrawingContent.WalkContent(DrawingContextWalker ctx)
    {
        this.WalkCurrentValue(ctx);
    }

    bool IDrawingContent.HitTestPoint(Point point)
    {
        return DrawingServices.HitTestPoint(this, point);
    }

    IntersectionDetail IDrawingContent.HitTestGeometry(PathGeometry geometry)
    {
        return DrawingServices.HitTestGeometry(this, geometry);
    }

    void IDrawingContent.PropagateChangedHandler(EventHandler handler, bool adding)
    {
        if (!IsFrozen)
        {
            if (adding)
                this.Changed += handler;
            else
                this.Changed -= handler;
        }
    }


    internal abstract void WalkCurrentValue(DrawingContextWalker ctx);

    internal Rect GetBounds()
    {
        BoundsDrawingContextWalker ctx = new();

        WalkCurrentValue(ctx);

        return ctx.Bounds;
    }
}