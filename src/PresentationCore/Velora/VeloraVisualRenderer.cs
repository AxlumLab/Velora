// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if WPF_XPLAT
#nullable enable

using System.Runtime.InteropServices;
using System.Windows.Media.Effects;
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

    // Exclude the root's parent offset/transform when painting a VisualBrush.
    internal static void RenderBrushVisual(Visual visual, IDisplayListBuilder builder)
        => RenderVisual(visual, builder, null, true);

    internal static Rect GetContentBounds(Visual visual, int depth = 0)
    {
        if (depth >= 512) return Rect.Empty;
        var bounds = visual is UIElement element ? new Rect(element.RenderSize) : visual.GetContentBounds();
        for (var i = 0; i < visual.InternalVisualChildrenCount; i++)
        {
            var child = visual.InternalGetVisualChild(i);
            if (child == null) continue;
            var childBounds = GetContentBounds(child, depth + 1);
            if (childBounds.IsEmpty) continue;
            childBounds = EffectBounds(childBounds, child.VisualEffect);
            if (child.VisualTransform != null) childBounds.Transform(child.VisualTransform.Value);
            childBounds.Offset(child.VisualOffset.X, child.VisualOffset.Y);
            bounds.Union(childBounds);
        }
        if (visual.VisualClip != null) bounds.Intersect(visual.VisualClip.Bounds);
        return bounds;
    }

    private static Rect EffectBounds(Rect bounds, Effect? effect)
    {
        if (bounds.IsEmpty) return bounds;
        if (effect is BlurEffect blur) bounds.Inflate(blur.Radius, blur.Radius);
        else if (effect is DropShadowEffect shadow)
        {
            var shifted = bounds;
            var angle = shadow.Direction * Math.PI / 180;
            shifted.Offset(Math.Cos(angle) * shadow.ShadowDepth, -Math.Sin(angle) * shadow.ShadowDepth);
            shifted.Inflate(shadow.BlurRadius, shadow.BlurRadius);
            bounds.Union(shifted);
        }
        return bounds;
    }

    private static void RenderContents(Visual visual, IDisplayListBuilder builder, Rect? clipBounds, Rect bounds)
    {
        var mask = visual.VisualOpacityMask;
        var maskLayer = mask != null && !bounds.IsEmpty && bounds.Width > 0 && bounds.Height > 0;
        if (maskLayer) builder.SaveLayer(VeloraDrawingContext.ToRectF(bounds), 1);
        try
        {
            var drawingBounds = !bounds.IsEmpty ? bounds
                : visual is UIElement element ? new Rect(element.RenderSize) : visual.GetContentBounds();
            var walker = new VeloraDrawingContext(builder, drawingBounds);
            if (visual is DrawingVisual dv) dv.WalkContent(walker);
            else if (visual is UIElement uie) uie.VeloraWalkContent(walker);
            for (var i = 0; i < visual.InternalVisualChildrenCount; i++)
            {
                var child = visual.InternalGetVisualChild(i);
                if (child != null) RenderVisual(child, builder, clipBounds);
            }
            if (maskLayer) walker.DrawOpacityMask(mask!, bounds);
        }
        finally { if (maskLayer) builder.Restore(); }
    }

    private static void RenderVisual(Visual visual, IDisplayListBuilder builder, Rect? clipBounds, bool brushRoot = false)
    {
        ArgumentNullException.ThrowIfNull(visual);
        ArgumentNullException.ThrowIfNull(builder);

        var opacity = visual.VisualOpacity;
        if (opacity <= 0.0) return;

        builder.Save();
        try
        {
            var offset = brushRoot ? new Vector() : visual.VisualOffset;
            if (offset.X != 0.0 || offset.Y != 0.0) builder.Translate((float)offset.X, (float)offset.Y);

            var localClip = clipBounds;
            if (localClip.HasValue && (offset.X != 0.0 || offset.Y != 0.0))
            {
                var r = localClip.Value;
                localClip = new Rect(r.X - offset.X, r.Y - offset.Y, r.Width, r.Height);
            }

            var transform = brushRoot ? null : visual.VisualTransform;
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

            if (visual.VisualEffect == null && localClip.HasValue && visual is UIElement cullElement &&
                (cullElement.ClipToBounds || cullElement.InternalVisualChildrenCount == 0))
            {
                var rSize = cullElement.RenderSize;
                if (rSize.Width > 0 && rSize.Height > 0 && !new Rect(rSize).IntersectsWith(localClip.Value))
                    return;
            }

            var effect = visual.VisualEffect;
            var mask = visual.VisualOpacityMask;
            var needsBounds = opacity < 1 || effect != null || mask != null;
            var contentBounds = needsBounds ? GetContentBounds(visual) : Rect.Empty;
            var layerBounds = EffectBounds(contentBounds, effect);
            var pushedOpacityLayer = opacity < 1 && !layerBounds.IsEmpty;
            if (pushedOpacityLayer) builder.SaveLayer(VeloraDrawingContext.ToRectF(layerBounds), (float)opacity);
            try
            {
                // Effects sample the entire source; culling against the unexpanded
                // viewport would discard pixels needed by blur/shadow convolution.
                var contentClip = effect != null ? null : localClip;
                if (effect is DropShadowEffect shadow && !contentBounds.IsEmpty)
                {
                    var angle = shadow.Direction * Math.PI / 180;
                    builder.Save();
                    try
                    {
                        builder.Translate((float)(Math.Cos(angle) * shadow.ShadowDepth), (float)(-Math.Sin(angle) * shadow.ShadowDepth));
                        var shadowBounds = contentBounds; shadowBounds.Inflate(shadow.BlurRadius, shadow.BlurRadius);
                        builder.SaveLayer(VeloraDrawingContext.ToRectF(shadowBounds), (float)shadow.Opacity,
                            (float)shadow.BlurRadius, tint: VeloraDrawingContext.ToColorF(shadow.Color));
                        try { RenderContents(visual, builder, contentClip, contentBounds); }
                        finally { builder.Restore(); }
                    }
                    finally { builder.Restore(); }
                }
                var blurLayer = effect is BlurEffect && !layerBounds.IsEmpty;
                if (blurLayer) builder.SaveLayer(VeloraDrawingContext.ToRectF(layerBounds), 1, (float)((BlurEffect)effect!).Radius);
                try { RenderContents(visual, builder, contentClip, contentBounds); }
                finally { if (blurLayer) builder.Restore(); }
            }
            finally { if (pushedOpacityLayer) builder.Restore(); }
        }
        finally
        {
            builder.Restore();
        }
    }
}

#endif