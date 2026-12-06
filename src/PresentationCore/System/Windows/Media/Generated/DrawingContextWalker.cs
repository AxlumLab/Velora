// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using MS.Internal.Media;

namespace System.Windows.Media;

internal abstract partial class DrawingContextWalker : DrawingContext
{
    public override void DrawLine(
        Pen pen,
        Point point0,
        Point point1)
    {
        Debug.Assert(false);
    }

    public override void DrawLine(
        Pen pen,
        Point point0,
        AnimationClock point0Animations,
        Point point1,
        AnimationClock point1Animations)
    {
        Debug.Assert(false);
    }

    public override void DrawRectangle(
        Brush brush,
        Pen pen,
        Rect rectangle)
    {
        Debug.Assert(false);
    }

    public override void DrawRectangle(
        Brush brush,
        Pen pen,
        Rect rectangle,
        AnimationClock rectangleAnimations)
    {
        Debug.Assert(false);
    }

    public override void DrawRoundedRectangle(
        Brush brush,
        Pen pen,
        Rect rectangle,
        double radiusX,
        double radiusY)
    {
        Debug.Assert(false);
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
        Debug.Assert(false);
    }

    public override void DrawEllipse(
        Brush brush,
        Pen pen,
        Point center,
        double radiusX,
        double radiusY)
    {
        Debug.Assert(false);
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
        Debug.Assert(false);
    }

    public override void DrawGeometry(
        Brush brush,
        Pen pen,
        Geometry geometry)
    {
        Debug.Assert(false);
    }

    public override void DrawImage(
        ImageSource imageSource,
        Rect rectangle)
    {
        Debug.Assert(false);
    }

    public override void DrawImage(
        ImageSource imageSource,
        Rect rectangle,
        AnimationClock rectangleAnimations)
    {
        Debug.Assert(false);
    }

    public override void DrawGlyphRun(
        Brush foregroundBrush,
        GlyphRun glyphRun)
    {
        Debug.Assert(false);
    }

    public override void DrawDrawing(
        Drawing drawing)
    {
        drawing?.WalkCurrentValue(this);
    }

    public override void DrawVideo(
        MediaPlayer player,
        Rect rectangle)
    {
        Debug.Assert(false);
    }

    public override void DrawVideo(
        MediaPlayer player,
        Rect rectangle,
        AnimationClock rectangleAnimations)
    {
        Debug.Assert(false);
    }

    public override void PushClip(
        Geometry clipGeometry)
    {
        Debug.Assert(false);
    }

    public override void PushOpacityMask(
        Brush opacityMask)
    {
        Debug.Assert(false);
    }

    public override void PushOpacity(
        double opacity)
    {
        Debug.Assert(false);
    }

    public override void PushOpacity(
        double opacity,
        AnimationClock opacityAnimations)
    {
        Debug.Assert(false);
    }

    public override void PushTransform(
        Transform transform)
    {
        Debug.Assert(false);
    }

    public override void PushGuidelineSet(
        GuidelineSet guidelines)
    {
        Debug.Assert(false);
    }

    internal override void PushGuidelineY1(
        double coordinate)
    {
        Debug.Assert(false);
    }

    internal override void PushGuidelineY2(
        double leadingCoordinate,
        double offsetToDrivenCoordinate)
    {
        Debug.Assert(false);
    }

    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    public override void PushEffect(
        BitmapEffect effect,
        BitmapEffectInput effectInput)
    {
        Debug.Assert(false);
    }

    public override void Pop(
    )
    {
        Debug.Assert(false);
    }
}