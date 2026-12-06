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
using System.Windows.Threading;
using MS.Internal.Media;

namespace System.Windows.Media;

public abstract partial class DrawingContext : DispatcherObject, IDisposable
{
    public abstract void DrawLine(
        Pen pen,
        Point point0,
        Point point1);

    public abstract void DrawLine(
        Pen pen,
        Point point0,
        AnimationClock point0Animations,
        Point point1,
        AnimationClock point1Animations);

    public abstract void DrawRectangle(
        Brush brush,
        Pen pen,
        Rect rectangle);

    public abstract void DrawRectangle(
        Brush brush,
        Pen pen,
        Rect rectangle,
        AnimationClock rectangleAnimations);

    public abstract void DrawRoundedRectangle(
        Brush brush,
        Pen pen,
        Rect rectangle,
        double radiusX,
        double radiusY);

    public abstract void DrawRoundedRectangle(
        Brush brush,
        Pen pen,
        Rect rectangle,
        AnimationClock rectangleAnimations,
        double radiusX,
        AnimationClock radiusXAnimations,
        double radiusY,
        AnimationClock radiusYAnimations);

    public abstract void DrawEllipse(
        Brush brush,
        Pen pen,
        Point center,
        double radiusX,
        double radiusY);

    public abstract void DrawEllipse(
        Brush brush,
        Pen pen,
        Point center,
        AnimationClock centerAnimations,
        double radiusX,
        AnimationClock radiusXAnimations,
        double radiusY,
        AnimationClock radiusYAnimations);

    public abstract void DrawGeometry(
        Brush brush,
        Pen pen,
        Geometry geometry);

    public abstract void DrawImage(
        ImageSource imageSource,
        Rect rectangle);

    public abstract void DrawImage(
        ImageSource imageSource,
        Rect rectangle,
        AnimationClock rectangleAnimations);

    public abstract void DrawGlyphRun(
        Brush foregroundBrush,
        GlyphRun glyphRun);

    public abstract void DrawDrawing(
        Drawing drawing);

    public abstract void DrawVideo(
        MediaPlayer player,
        Rect rectangle);

    public abstract void DrawVideo(
        MediaPlayer player,
        Rect rectangle,
        AnimationClock rectangleAnimations);

    public abstract void PushClip(
        Geometry clipGeometry);

    public abstract void PushOpacityMask(
        Brush opacityMask);

    public abstract void PushOpacity(
        double opacity);

    public abstract void PushOpacity(
        double opacity,
        AnimationClock opacityAnimations);

    public abstract void PushTransform(
        Transform transform);

    public abstract void PushGuidelineSet(
        GuidelineSet guidelines);

    internal abstract void PushGuidelineY1(
        double coordinate);

    internal abstract void PushGuidelineY2(
        double leadingCoordinate,
        double offsetToDrivenCoordinate);

    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    public abstract void PushEffect(
        BitmapEffect effect,
        BitmapEffectInput effectInput);

    public abstract void Pop(
    );
}