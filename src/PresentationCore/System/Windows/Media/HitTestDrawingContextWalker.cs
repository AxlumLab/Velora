// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: This file contains the implementation of HitTestDrawingContextWalker.
//              This DrawingContextWalker is used to perform hit tests on renderdata.
//
//

namespace System.Windows.Media;

internal abstract class HitTestDrawingContextWalker : DrawingContextWalker
{
    // Indicates if the Visual fully contains the hit-test point or geometry
    protected bool _contains;
    internal abstract bool IsHit { get; }

    internal abstract IntersectionDetail IntersectionDetail { get; }


    public override void DrawLine(
        Pen pen,
        Point point0,
        Point point1)
    {
        // PERF: Consider ways to reduce the allocation of Geometries during managed hit test and bounds passes.
        DrawGeometry(null, pen, new LineGeometry(point0, point1));
    }

    public override void DrawRectangle(
        Brush brush,
        Pen pen,
        Rect rectangle)
    {
        // PERF: Consider ways to reduce the allocation of Geometries during managed hit test and bounds passes.
        DrawGeometry(brush, pen, new RectangleGeometry(rectangle));
    }

    public override void DrawRoundedRectangle(
        Brush brush,
        Pen pen,
        Rect rectangle,
        double radiusX,
        double radiusY)
    {
        // PERF: Consider ways to reduce the allocation of Geometries during managed hit test and bounds passes.
        DrawGeometry(brush, pen, new RectangleGeometry(rectangle, radiusX, radiusY));
    }

    public override void DrawEllipse(
        Brush brush,
        Pen pen,
        Point center,
        double radiusX,
        double radiusY)
    {
        // PERF: Consider ways to reduce the allocation of Geometries during managed hit test and bounds passes.
        DrawGeometry(brush, pen, new EllipseGeometry(center, radiusX, radiusY));
    }


    public override void DrawImage(
        ImageSource imageSource,
        Rect rectangle)
    {
        // PERF: Consider ways to reduce the allocation of Geometries during managed hit test and bounds passes.
        ImageBrush imageBrush = new()
        {
            // The ImageSource provided will be shared between the original location and the new ImageBrush
            // we're creating - this will by default break property inheritance, dynamic resource references
            // and databinding.  To prevent this, we mark the new ImageBrush.CanBeInheritanceContext == false.
            CanBeInheritanceContext = false,

            ImageSource = imageSource
        };

        DrawGeometry(imageBrush, null, new RectangleGeometry(rectangle));
    }

    public override void DrawVideo(
        MediaPlayer video,
        Rect rectangle)
    {
        // Hit test a rect with a VideoBrush once it exists.
        // DrawGeometry(new VideoBrush(video), pen: null, new RectangleGeometry(rectangle));

        // PERF: Consider ways to reduce the allocation of Geometries during managed hit test and bounds passes.
        DrawGeometry(Brushes.Black, null, new RectangleGeometry(rectangle));
    }
}