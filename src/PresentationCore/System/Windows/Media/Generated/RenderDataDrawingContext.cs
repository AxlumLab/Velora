// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Animation;
using System.Windows.Media.Composition;
using System.Windows.Media.Effects;
using MS.Internal;
using MS.Internal.Media;

namespace System.Windows.Media;

internal partial class RenderDataDrawingContext : DrawingContext
{
    public override void DrawLine(
        Pen pen,
        Point point0,
        Point point1)
    {
        VerifyApiNonstructuralChange();

        if (pen == null) return;


#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawLine(const)");
#endif

        unsafe
        {
            EnsureRenderData();

            // Always assume visual and drawing brushes need realization updates

            MILCMD_DRAW_LINE record =
                new(
                    _renderData.AddDependentResource(pen),
                    point0,
                    point1
                );

            // Assert that the calculated packet size is the same as the size returned by sizeof().
            Debug.Assert(sizeof(MILCMD_DRAW_LINE) == 40);

            _renderData.WriteDataRecord(MILCMD.MilDrawLine,
                (byte*)&record,
                40 /* sizeof(MILCMD_DRAW_LINE) */);
        }
    }

    public override void DrawLine(
        Pen pen,
        Point point0,
        AnimationClock point0Animations,
        Point point1,
        AnimationClock point1Animations)
    {
        VerifyApiNonstructuralChange();

        if (pen == null) return;


#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawLine(animate)");
#endif

        unsafe
        {
            EnsureRenderData();

            // Always assume visual and drawing brushes need realization updates

            uint hPoint0Animations = CompositionResourceManager.InvalidResourceHandle;
            uint hPoint1Animations = CompositionResourceManager.InvalidResourceHandle;
            hPoint0Animations = UseAnimations(point0, point0Animations);
            hPoint1Animations = UseAnimations(point1, point1Animations);

            MILCMD_DRAW_LINE_ANIMATE record =
                new(
                    _renderData.AddDependentResource(pen),
                    point0,
                    hPoint0Animations,
                    point1,
                    hPoint1Animations
                );

            // Assert that the calculated packet size is the same as the size returned by sizeof().
            Debug.Assert(sizeof(MILCMD_DRAW_LINE_ANIMATE) == 48);

            _renderData.WriteDataRecord(MILCMD.MilDrawLineAnimate,
                (byte*)&record,
                48 /* sizeof(MILCMD_DRAW_LINE_ANIMATE) */);
        }
    }

    public override void DrawRectangle(
        Brush brush,
        Pen pen,
        Rect rectangle)
    {
        VerifyApiNonstructuralChange();

        if (brush == null && pen == null) return;


#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawRectangle(const)");
#endif

        unsafe
        {
            EnsureRenderData();

            // Always assume visual and drawing brushes need realization updates

            MILCMD_DRAW_RECTANGLE record =
                new(
                    _renderData.AddDependentResource(brush),
                    _renderData.AddDependentResource(pen),
                    rectangle
                );

            // Assert that the calculated packet size is the same as the size returned by sizeof().
            Debug.Assert(sizeof(MILCMD_DRAW_RECTANGLE) == 40);

            _renderData.WriteDataRecord(MILCMD.MilDrawRectangle,
                (byte*)&record,
                40 /* sizeof(MILCMD_DRAW_RECTANGLE) */);
        }
    }

    public override void DrawRectangle(
        Brush brush,
        Pen pen,
        Rect rectangle,
        AnimationClock rectangleAnimations)
    {
        VerifyApiNonstructuralChange();

        if (brush == null && pen == null) return;


#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawRectangle(animate)");
#endif

        unsafe
        {
            EnsureRenderData();

            // Always assume visual and drawing brushes need realization updates

            uint hRectangleAnimations = CompositionResourceManager.InvalidResourceHandle;
            hRectangleAnimations = UseAnimations(rectangle, rectangleAnimations);

            MILCMD_DRAW_RECTANGLE_ANIMATE record =
                new(
                    _renderData.AddDependentResource(brush),
                    _renderData.AddDependentResource(pen),
                    rectangle,
                    hRectangleAnimations
                );

            // Assert that the calculated packet size is the same as the size returned by sizeof().
            Debug.Assert(sizeof(MILCMD_DRAW_RECTANGLE_ANIMATE) == 48);

            _renderData.WriteDataRecord(MILCMD.MilDrawRectangleAnimate,
                (byte*)&record,
                48 /* sizeof(MILCMD_DRAW_RECTANGLE_ANIMATE) */);
        }
    }

    public override void DrawRoundedRectangle(
        Brush brush,
        Pen pen,
        Rect rectangle,
        double radiusX,
        double radiusY)
    {
        VerifyApiNonstructuralChange();

        if (brush == null && pen == null) return;


#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawRoundedRectangle(const)");
#endif

        unsafe
        {
            EnsureRenderData();

            // Always assume visual and drawing brushes need realization updates

            MILCMD_DRAW_ROUNDED_RECTANGLE record =
                new(
                    _renderData.AddDependentResource(brush),
                    _renderData.AddDependentResource(pen),
                    rectangle,
                    radiusX,
                    radiusY
                );

            // Assert that the calculated packet size is the same as the size returned by sizeof().
            Debug.Assert(sizeof(MILCMD_DRAW_ROUNDED_RECTANGLE) == 56);

            _renderData.WriteDataRecord(MILCMD.MilDrawRoundedRectangle,
                (byte*)&record,
                56 /* sizeof(MILCMD_DRAW_ROUNDED_RECTANGLE) */);
        }
    }

    public override void DrawRoundedRectangle(
        Brush brush,
        Pen pen,
        Rect rectangle,
        AnimationClock rectangleAnimations,
        double radiusX,
        AnimationClock radiusXAnimations,
        double radiusY,
        AnimationClock radiusYAnimations)
    {
        VerifyApiNonstructuralChange();

        if (brush == null && pen == null) return;


#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawRoundedRectangle(animate)");
#endif

        unsafe
        {
            EnsureRenderData();

            // Always assume visual and drawing brushes need realization updates

            uint hRectangleAnimations = CompositionResourceManager.InvalidResourceHandle;
            uint hRadiusXAnimations = CompositionResourceManager.InvalidResourceHandle;
            uint hRadiusYAnimations = CompositionResourceManager.InvalidResourceHandle;
            hRectangleAnimations = UseAnimations(rectangle, rectangleAnimations);
            hRadiusXAnimations = UseAnimations(radiusX, radiusXAnimations);
            hRadiusYAnimations = UseAnimations(radiusY, radiusYAnimations);

            MILCMD_DRAW_ROUNDED_RECTANGLE_ANIMATE record =
                new(
                    _renderData.AddDependentResource(brush),
                    _renderData.AddDependentResource(pen),
                    rectangle,
                    hRectangleAnimations,
                    radiusX,
                    hRadiusXAnimations,
                    radiusY,
                    hRadiusYAnimations
                );

            // Assert that the calculated packet size is the same as the size returned by sizeof().
            Debug.Assert(sizeof(MILCMD_DRAW_ROUNDED_RECTANGLE_ANIMATE) == 72);

            _renderData.WriteDataRecord(MILCMD.MilDrawRoundedRectangleAnimate,
                (byte*)&record,
                72 /* sizeof(MILCMD_DRAW_ROUNDED_RECTANGLE_ANIMATE) */);
        }
    }

    public override void DrawEllipse(
        Brush brush,
        Pen pen,
        Point center,
        double radiusX,
        double radiusY)
    {
        VerifyApiNonstructuralChange();

        if (brush == null && pen == null) return;


#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawEllipse(const)");
#endif

        unsafe
        {
            EnsureRenderData();

            // Always assume visual and drawing brushes need realization updates

            MILCMD_DRAW_ELLIPSE record =
                new(
                    _renderData.AddDependentResource(brush),
                    _renderData.AddDependentResource(pen),
                    center,
                    radiusX,
                    radiusY
                );

            // Assert that the calculated packet size is the same as the size returned by sizeof().
            Debug.Assert(sizeof(MILCMD_DRAW_ELLIPSE) == 40);

            _renderData.WriteDataRecord(MILCMD.MilDrawEllipse,
                (byte*)&record,
                40 /* sizeof(MILCMD_DRAW_ELLIPSE) */);
        }
    }

    public override void DrawEllipse(
        Brush brush,
        Pen pen,
        Point center,
        AnimationClock centerAnimations,
        double radiusX,
        AnimationClock radiusXAnimations,
        double radiusY,
        AnimationClock radiusYAnimations)
    {
        VerifyApiNonstructuralChange();

        if (brush == null && pen == null) return;


#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawEllipse(animate)");
#endif

        unsafe
        {
            EnsureRenderData();

            // Always assume visual and drawing brushes need realization updates

            uint hCenterAnimations = CompositionResourceManager.InvalidResourceHandle;
            uint hRadiusXAnimations = CompositionResourceManager.InvalidResourceHandle;
            uint hRadiusYAnimations = CompositionResourceManager.InvalidResourceHandle;
            hCenterAnimations = UseAnimations(center, centerAnimations);
            hRadiusXAnimations = UseAnimations(radiusX, radiusXAnimations);
            hRadiusYAnimations = UseAnimations(radiusY, radiusYAnimations);

            MILCMD_DRAW_ELLIPSE_ANIMATE record =
                new(
                    _renderData.AddDependentResource(brush),
                    _renderData.AddDependentResource(pen),
                    center,
                    hCenterAnimations,
                    radiusX,
                    hRadiusXAnimations,
                    radiusY,
                    hRadiusYAnimations
                );

            // Assert that the calculated packet size is the same as the size returned by sizeof().
            Debug.Assert(sizeof(MILCMD_DRAW_ELLIPSE_ANIMATE) == 56);

            _renderData.WriteDataRecord(MILCMD.MilDrawEllipseAnimate,
                (byte*)&record,
                56 /* sizeof(MILCMD_DRAW_ELLIPSE_ANIMATE) */);
        }
    }

    public override void DrawGeometry(
        Brush brush,
        Pen pen,
        Geometry geometry)
    {
        VerifyApiNonstructuralChange();

        if ((brush == null && pen == null) || geometry == null) return;


#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawGeometry(const)");
#endif

        unsafe
        {
            EnsureRenderData();

            // Always assume visual and drawing brushes need realization updates

            MILCMD_DRAW_GEOMETRY record =
                new(
                    _renderData.AddDependentResource(brush),
                    _renderData.AddDependentResource(pen),
                    _renderData.AddDependentResource(geometry)
                );

            // Assert that the calculated packet size is the same as the size returned by sizeof().
            Debug.Assert(sizeof(MILCMD_DRAW_GEOMETRY) == 16);

            _renderData.WriteDataRecord(MILCMD.MilDrawGeometry,
                (byte*)&record,
                16 /* sizeof(MILCMD_DRAW_GEOMETRY) */);
        }
    }

    public override void DrawImage(
        ImageSource imageSource,
        Rect rectangle)
    {
        VerifyApiNonstructuralChange();

        if (imageSource == null) return;


#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawImage(const)");
#endif

        unsafe
        {
            EnsureRenderData();


            MILCMD_DRAW_IMAGE record =
                new(
                    _renderData.AddDependentResource(imageSource),
                    rectangle
                );

            // Assert that the calculated packet size is the same as the size returned by sizeof().
            Debug.Assert(sizeof(MILCMD_DRAW_IMAGE) == 40);

            _renderData.WriteDataRecord(MILCMD.MilDrawImage,
                (byte*)&record,
                40 /* sizeof(MILCMD_DRAW_IMAGE) */);
        }
    }

    public override void DrawImage(
        ImageSource imageSource,
        Rect rectangle,
        AnimationClock rectangleAnimations)
    {
        VerifyApiNonstructuralChange();

        if (imageSource == null) return;


#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawImage(animate)");
#endif

        unsafe
        {
            EnsureRenderData();


            uint hRectangleAnimations = CompositionResourceManager.InvalidResourceHandle;
            hRectangleAnimations = UseAnimations(rectangle, rectangleAnimations);

            MILCMD_DRAW_IMAGE_ANIMATE record =
                new(
                    _renderData.AddDependentResource(imageSource),
                    rectangle,
                    hRectangleAnimations
                );

            // Assert that the calculated packet size is the same as the size returned by sizeof().
            Debug.Assert(sizeof(MILCMD_DRAW_IMAGE_ANIMATE) == 40);

            _renderData.WriteDataRecord(MILCMD.MilDrawImageAnimate,
                (byte*)&record,
                40 /* sizeof(MILCMD_DRAW_IMAGE_ANIMATE) */);
        }
    }

    public override void DrawGlyphRun(
        Brush foregroundBrush,
        GlyphRun glyphRun)
    {
        VerifyApiNonstructuralChange();

        if (foregroundBrush == null || glyphRun == null) return;


#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawGlyphRun(const)");
#endif

        unsafe
        {
            EnsureRenderData();

            // Always assume visual and drawing brushes need realization updates

            MILCMD_DRAW_GLYPH_RUN record =
                new(
                    _renderData.AddDependentResource(foregroundBrush),
                    _renderData.AddDependentResource(glyphRun)
                );

            // Assert that the calculated packet size is the same as the size returned by sizeof().
            Debug.Assert(sizeof(MILCMD_DRAW_GLYPH_RUN) == 8);

            _renderData.WriteDataRecord(MILCMD.MilDrawGlyphRun,
                (byte*)&record,
                8 /* sizeof(MILCMD_DRAW_GLYPH_RUN) */);
        }
    }

    public override void DrawDrawing(
        Drawing drawing)
    {
        VerifyApiNonstructuralChange();

        if (drawing == null) return;


#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawDrawing(const)");
#endif

        unsafe
        {
            EnsureRenderData();


            MILCMD_DRAW_DRAWING record =
                new(
                    _renderData.AddDependentResource(drawing)
                );

            // Assert that the calculated packet size is the same as the size returned by sizeof().
            Debug.Assert(sizeof(MILCMD_DRAW_DRAWING) == 8);

            _renderData.WriteDataRecord(MILCMD.MilDrawDrawing,
                (byte*)&record,
                8 /* sizeof(MILCMD_DRAW_DRAWING) */);
        }
    }

    public override void DrawVideo(
        MediaPlayer player,
        Rect rectangle)
    {
        VerifyApiNonstructuralChange();

        if (player == null) return;


#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawVideo(const)");
#endif

        unsafe
        {
            EnsureRenderData();


            MILCMD_DRAW_VIDEO record =
                new(
                    _renderData.AddDependentResource(player),
                    rectangle
                );

            // Assert that the calculated packet size is the same as the size returned by sizeof().
            Debug.Assert(sizeof(MILCMD_DRAW_VIDEO) == 40);

            _renderData.WriteDataRecord(MILCMD.MilDrawVideo,
                (byte*)&record,
                40 /* sizeof(MILCMD_DRAW_VIDEO) */);
        }
    }

    public override void DrawVideo(
        MediaPlayer player,
        Rect rectangle,
        AnimationClock rectangleAnimations)
    {
        VerifyApiNonstructuralChange();

        if (player == null) return;


#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawVideo(animate)");
#endif

        unsafe
        {
            EnsureRenderData();


            uint hRectangleAnimations = CompositionResourceManager.InvalidResourceHandle;
            hRectangleAnimations = UseAnimations(rectangle, rectangleAnimations);

            MILCMD_DRAW_VIDEO_ANIMATE record =
                new(
                    _renderData.AddDependentResource(player),
                    rectangle,
                    hRectangleAnimations
                );

            // Assert that the calculated packet size is the same as the size returned by sizeof().
            Debug.Assert(sizeof(MILCMD_DRAW_VIDEO_ANIMATE) == 40);

            _renderData.WriteDataRecord(MILCMD.MilDrawVideoAnimate,
                (byte*)&record,
                40 /* sizeof(MILCMD_DRAW_VIDEO_ANIMATE) */);
        }
    }

    public override void PushClip(
        Geometry clipGeometry)
    {
        VerifyApiNonstructuralChange();


#if DEBUG
        MediaTrace.DrawingContextOp.Trace("PushClip(const)");
#endif

        unsafe
        {
            EnsureRenderData();


            MILCMD_PUSH_CLIP record =
                new(
                    _renderData.AddDependentResource(clipGeometry)
                );

            // Assert that the calculated packet size is the same as the size returned by sizeof().
            Debug.Assert(sizeof(MILCMD_PUSH_CLIP) == 8);

            _renderData.WriteDataRecord(MILCMD.MilPushClip,
                (byte*)&record,
                8 /* sizeof(MILCMD_PUSH_CLIP) */);
        }

        _stackDepth++;
    }

    public override void PushOpacityMask(
        Brush opacityMask)
    {
        VerifyApiNonstructuralChange();


#if DEBUG
        MediaTrace.DrawingContextOp.Trace("PushOpacityMask(const)");
#endif

        unsafe
        {
            EnsureRenderData();

            // Always assume visual and drawing brushes need realization updates

            MILCMD_PUSH_OPACITY_MASK record =
                new(
                    _renderData.AddDependentResource(opacityMask)
                );

            // Assert that the calculated packet size is the same as the size returned by sizeof().
            Debug.Assert(sizeof(MILCMD_PUSH_OPACITY_MASK) == 24);

            _renderData.WriteDataRecord(MILCMD.MilPushOpacityMask,
                (byte*)&record,
                24 /* sizeof(MILCMD_PUSH_OPACITY_MASK) */);
        }

        _stackDepth++;
    }

    public override void PushOpacity(
        double opacity)
    {
        VerifyApiNonstructuralChange();


#if DEBUG
        MediaTrace.DrawingContextOp.Trace("PushOpacity(const)");
#endif

        unsafe
        {
            EnsureRenderData();


            MILCMD_PUSH_OPACITY record =
                new(
                    opacity
                );

            // Assert that the calculated packet size is the same as the size returned by sizeof().
            Debug.Assert(sizeof(MILCMD_PUSH_OPACITY) == 8);

            _renderData.WriteDataRecord(MILCMD.MilPushOpacity,
                (byte*)&record,
                8 /* sizeof(MILCMD_PUSH_OPACITY) */);
        }

        _stackDepth++;
    }

    public override void PushOpacity(
        double opacity,
        AnimationClock opacityAnimations)
    {
        VerifyApiNonstructuralChange();


#if DEBUG
        MediaTrace.DrawingContextOp.Trace("PushOpacity(animate)");
#endif

        unsafe
        {
            EnsureRenderData();


            uint hOpacityAnimations = CompositionResourceManager.InvalidResourceHandle;
            hOpacityAnimations = UseAnimations(opacity, opacityAnimations);

            MILCMD_PUSH_OPACITY_ANIMATE record =
                new(
                    opacity,
                    hOpacityAnimations
                );

            // Assert that the calculated packet size is the same as the size returned by sizeof().
            Debug.Assert(sizeof(MILCMD_PUSH_OPACITY_ANIMATE) == 16);

            _renderData.WriteDataRecord(MILCMD.MilPushOpacityAnimate,
                (byte*)&record,
                16 /* sizeof(MILCMD_PUSH_OPACITY_ANIMATE) */);
        }

        _stackDepth++;
    }

    public override void PushTransform(
        Transform transform)
    {
        VerifyApiNonstructuralChange();


#if DEBUG
        MediaTrace.DrawingContextOp.Trace("PushTransform(const)");
#endif

        unsafe
        {
            EnsureRenderData();


            MILCMD_PUSH_TRANSFORM record =
                new(
                    _renderData.AddDependentResource(transform)
                );

            // Assert that the calculated packet size is the same as the size returned by sizeof().
            Debug.Assert(sizeof(MILCMD_PUSH_TRANSFORM) == 8);

            _renderData.WriteDataRecord(MILCMD.MilPushTransform,
                (byte*)&record,
                8 /* sizeof(MILCMD_PUSH_TRANSFORM) */);
        }

        _stackDepth++;
    }

    public override void PushGuidelineSet(
        GuidelineSet guidelines)
    {
        VerifyApiNonstructuralChange();


#if DEBUG
        MediaTrace.DrawingContextOp.Trace("PushGuidelineSet(const)");
#endif

        unsafe
        {
            EnsureRenderData();

            if (guidelines != null && guidelines.IsFrozen && guidelines.IsDynamic)
            {
                var guidelinesX = guidelines.GuidelinesX;
                var guidelinesY = guidelines.GuidelinesY;
                var countX = guidelinesX == null ? 0 : guidelinesX.Count;
                var countY = guidelinesY == null ? 0 : guidelinesY.Count;

                if (countX == 0 && (countY == 1 || countY == 2)
                   )
                {
                    if (countY == 1)
                    {
                        MILCMD_PUSH_GUIDELINE_Y1 record =
                            new(
                                guidelinesY[0]
                            );

                        _renderData.WriteDataRecord(
                            MILCMD.MilPushGuidelineY1,
                            (byte*)&record,
                            sizeof(MILCMD_PUSH_GUIDELINE_Y1)
                        );
                    }
                    else
                    {
                        MILCMD_PUSH_GUIDELINE_Y2 record =
                            new(
                                guidelinesY[0],
                                guidelinesY[1] - guidelinesY[0]
                            );

                        _renderData.WriteDataRecord(
                            MILCMD.MilPushGuidelineY2,
                            (byte*)&record,
                            sizeof(MILCMD_PUSH_GUIDELINE_Y2)
                        );
                    }
                }
            }
            else
            {
                MILCMD_PUSH_GUIDELINE_SET record =
                    new(
                        _renderData.AddDependentResource(guidelines)
                    );

                // Assert that the calculated packet size is the same as the size returned by sizeof().
                Debug.Assert(sizeof(MILCMD_PUSH_GUIDELINE_SET) == 8);

                _renderData.WriteDataRecord(MILCMD.MilPushGuidelineSet,
                    (byte*)&record,
                    8 /* sizeof(MILCMD_PUSH_GUIDELINE_SET) */);
            }
        }

        _stackDepth++;
    }

    internal override void PushGuidelineY1(
        double coordinate)
    {
        VerifyApiNonstructuralChange();


#if DEBUG
        MediaTrace.DrawingContextOp.Trace("PushGuidelineY1(const)");
#endif

        unsafe
        {
            EnsureRenderData();


            MILCMD_PUSH_GUIDELINE_Y1 record =
                new(
                    coordinate
                );

            // Assert that the calculated packet size is the same as the size returned by sizeof().
            Debug.Assert(sizeof(MILCMD_PUSH_GUIDELINE_Y1) == 8);

            _renderData.WriteDataRecord(MILCMD.MilPushGuidelineY1,
                (byte*)&record,
                8 /* sizeof(MILCMD_PUSH_GUIDELINE_Y1) */);
        }

        _stackDepth++;
    }

    internal override void PushGuidelineY2(
        double leadingCoordinate,
        double offsetToDrivenCoordinate)
    {
        VerifyApiNonstructuralChange();


#if DEBUG
        MediaTrace.DrawingContextOp.Trace("PushGuidelineY2(const)");
#endif

        unsafe
        {
            EnsureRenderData();


            MILCMD_PUSH_GUIDELINE_Y2 record =
                new(
                    leadingCoordinate,
                    offsetToDrivenCoordinate
                );

            // Assert that the calculated packet size is the same as the size returned by sizeof().
            Debug.Assert(sizeof(MILCMD_PUSH_GUIDELINE_Y2) == 16);

            _renderData.WriteDataRecord(MILCMD.MilPushGuidelineY2,
                (byte*)&record,
                16 /* sizeof(MILCMD_PUSH_GUIDELINE_Y2) */);
        }

        _stackDepth++;
    }

    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    public override void PushEffect(
        BitmapEffect effect,
        BitmapEffectInput effectInput)
    {
        VerifyApiNonstructuralChange();


#if DEBUG
        MediaTrace.DrawingContextOp.Trace("PushEffect(const)");
#endif

        unsafe
        {
            EnsureRenderData();


            MILCMD_PUSH_EFFECT record =
                new(
                    _renderData.AddDependentResource(effect),
                    _renderData.AddDependentResource(effectInput)
                );

            // Assert that the calculated packet size is the same as the size returned by sizeof().
            Debug.Assert(sizeof(MILCMD_PUSH_EFFECT) == 8);

            _renderData.WriteDataRecord(MILCMD.MilPushEffect,
                (byte*)&record,
                8 /* sizeof(MILCMD_PUSH_EFFECT) */);
        }

        _stackDepth++;
        if (_renderData.BitmapEffectStackDepth == 0) _renderData.BeginTopLevelBitmapEffect(_stackDepth);
    }

    public override void Pop(
    )
    {
        VerifyApiNonstructuralChange();

        if (_stackDepth <= 0) throw new InvalidOperationException(SR.DrawingContext_TooManyPops);

#if DEBUG
        MediaTrace.DrawingContextOp.Trace("Pop(const)");
#endif

        unsafe
        {
            EnsureRenderData();


            MILCMD_POP record =
                new(
                );

            // Assert that the calculated packet size is the same as the size returned by sizeof().
            // Note that since sizeof(emptyStruct) returns 1, we compare against 1 for empty structs.
            Debug.Assert(sizeof(MILCMD_POP) == 1);

            _renderData.WriteDataRecord(MILCMD.MilPop,
                (byte*)&record,
                0 /* sizeof(MILCMD_POP) */);
        }

        _stackDepth--;
        // end the top level effect, if we are popping the top
        // level push effect instruction
        if (_renderData.BitmapEffectStackDepth == _stackDepth + 1) _renderData.EndTopLevelBitmapEffect();
    }

    private uint UseAnimations(
        double baseValue,
        AnimationClock animations)
    {
        if (animations == null) return 0;

        return _renderData.AddDependentResource(
            new DoubleAnimationClockResource(
                baseValue,
                animations));
    }

    private uint UseAnimations(
        Point baseValue,
        AnimationClock animations)
    {
        if (animations == null) return 0;

        return _renderData.AddDependentResource(
            new PointAnimationClockResource(
                baseValue,
                animations));
    }

    private uint UseAnimations(
        Size baseValue,
        AnimationClock animations)
    {
        if (animations == null) return 0;

        return _renderData.AddDependentResource(
            new SizeAnimationClockResource(
                baseValue,
                animations));
    }

    private uint UseAnimations(
        Rect baseValue,
        AnimationClock animations)
    {
        if (animations == null) return 0;

        return _renderData.AddDependentResource(
            new RectAnimationClockResource(
                baseValue,
                animations));
    }
}