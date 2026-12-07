// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if WPF_XPLAT
#nullable enable

using System.Runtime.InteropServices;
using Wpf.Platform.Rendering;

namespace System.Windows.Media.Velora;

public static class VeloraVisualRenderer
{
    public static void RenderRoot(
        Visual? rootVisual,
        IRenderBackend renderBackend,
        SurfaceId surfaceId,
        ColorF? clearColor = null,
        float dpiScaleX = 1.0f,
        float dpiScaleY = 1.0f,
        Rect? viewportRect = null)
    {
        ArgumentNullException.ThrowIfNull(renderBackend);

        var displayList = RenderToDisplayList(rootVisual, renderBackend, clearColor, dpiScaleX, dpiScaleY, viewportRect);
        try
        {
            renderBackend.Present(surfaceId, displayList);
        }
        finally
        {
            renderBackend.DestroyDisplayList(displayList);
        }
    }

    public static DisplayListId RenderToDisplayList(
        Visual? rootVisual,
        IRenderBackend renderBackend,
        ColorF? clearColor = null,
        float dpiScaleX = 1.0f,
        float dpiScaleY = 1.0f,
        Rect? viewportRect = null)
    {
        ArgumentNullException.ThrowIfNull(renderBackend);

        using var builder = renderBackend.CreateDisplayListBuilder();
        if (clearColor.HasValue) builder.Clear(clearColor.Value);

        if (rootVisual is not null)
        {
            var hasDpiScale = dpiScaleX > 0f && dpiScaleY > 0f && (dpiScaleX != 1f || dpiScaleY != 1f);
            if (hasDpiScale)
            {
                builder.Save();
                builder.Scale(dpiScaleX, dpiScaleY);
            }
            try
            {
                RenderVisual(rootVisual, builder, viewportRect);
            }
            finally
            {
                if (hasDpiScale) builder.Restore();
            }
        }

        return builder.Build();
    }

    public static void RenderVisual(Visual visual, IDisplayListBuilder builder)
    {
        RenderVisual(visual, builder, null);
    }

    private static void RenderVisual(Visual visual, IDisplayListBuilder builder, Rect? clipBounds)
    {
        ArgumentNullException.ThrowIfNull(visual);
        ArgumentNullException.ThrowIfNull(builder);

        var opacity = visual.VisualOpacity;
        if (opacity <= 0.0) return;

        builder.Save();
        try
        {
            var offset = visual.VisualOffset;
            if (offset.X != 0.0 || offset.Y != 0.0) builder.Translate((float)offset.X, (float)offset.Y);

            var localClip = clipBounds;
            if (localClip.HasValue && (offset.X != 0.0 || offset.Y != 0.0))
            {
                var r = localClip.Value;
                localClip = new Rect(r.X - offset.X, r.Y - offset.Y, r.Width, r.Height);
            }

            var transform = visual.VisualTransform;
            if (transform != null && !transform.Value.IsIdentity)
            {
                builder.Transform(VeloraDrawingContext.ToMatrix3x2F(transform.Value));
                localClip = null;
            }

            var clip = visual.VisualClip;
            if (clip != null)
            {
                var cBounds = clip.Bounds;
                if (!cBounds.IsEmpty)
                    localClip = localClip.HasValue ? Rect.Intersect(localClip.Value, cBounds) : cBounds;

                if (clip is RectangleGeometry rg)
                {
                    if (rg.RadiusX > 0 || rg.RadiusY > 0)
                        builder.ClipRoundedRect(
                            VeloraDrawingContext.ToRoundedRectF(rg.Rect, rg.RadiusX, rg.RadiusY));
                    else
                        builder.ClipRect(VeloraDrawingContext.ToRectF(rg.Rect));
                }
                else
                {
                    var path = clip as PathGeometry ?? PathGeometry.CreateFromGeometry(clip);
                    if (path is not null)
                    {
                        var verbs = new List<PathVerb>();
                        if (VeloraDrawingContext.TryBuildPathVerbs(path, verbs))
                        {
                            var fillRule = path.FillRule == FillRule.EvenOdd
                                ? FillRuleKind.EvenOdd
                                : FillRuleKind.NonZero;
                            builder.ClipPath(CollectionsMarshal.AsSpan(verbs), fillRule);
                        }
                    }
                }
            }

            if (localClip.HasValue && (localClip.Value.IsEmpty || localClip.Value.Width <= 0 || localClip.Value.Height <= 0))
                return;

            if (localClip.HasValue && visual is UIElement cullElement &&
                (cullElement.ClipToBounds || cullElement.InternalVisualChildrenCount == 0))
            {
                var rSize = cullElement.RenderSize;
                if (rSize.Width > 0 && rSize.Height > 0 && !new Rect(rSize).IntersectsWith(localClip.Value))
                    return;
            }

            var pushedOpacityLayer = opacity < 1.0;
            if (pushedOpacityLayer)
            {
                var layerBounds = clip != null && !clip.Bounds.IsEmpty
                    ? clip.Bounds
                    : visual is UIElement uie && uie.RenderSize.Width > 0 && uie.RenderSize.Height > 0
                        ? new Rect(uie.RenderSize)
                        : localClip ?? Rect.Empty;

                if (localClip.HasValue && !layerBounds.IsEmpty)
                    layerBounds = Rect.Intersect(layerBounds, localClip.Value);

                if (layerBounds.IsEmpty || layerBounds.Width <= 0 || layerBounds.Height <= 0)
                    return;

                builder.SaveLayer(VeloraDrawingContext.ToRectF(layerBounds), (float)opacity);
            }

            try
            {
                var walker = new VeloraDrawingContext(builder);
                if (visual is DrawingVisual dv)
                    dv.WalkContent(walker);
                else if (visual is UIElement uie) uie.VeloraWalkContent(walker);

                var childCount = visual.InternalVisualChildrenCount;
                for (var i = 0; i < childCount; i++)
                {
                    var child = visual.InternalGetVisualChild(i);
                    if (child != null) RenderVisual(child, builder, localClip);
                }
            }
            finally
            {
                if (pushedOpacityLayer) builder.Restore();
            }
        }
        finally
        {
            builder.Restore();
        }
    }
}

#endif