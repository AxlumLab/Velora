// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: GeometryDrawing represents a drawing operation that combines 
//              a geometry with and brush and/or pen to produce rendered
//              content.
//

namespace System.Windows.Media;

public sealed partial class GeometryDrawing : Drawing
{
    public GeometryDrawing()
    {
    }

    public GeometryDrawing(Brush brush, Pen pen, Geometry geometry)
    {
        Brush = brush;
        Pen = pen;
        Geometry = geometry;
    }


    internal override void WalkCurrentValue(DrawingContextWalker ctx)
    {
        // We avoid unneccessary ShouldStopWalking checks based on assumptions
        // about when ShouldStopWalking is set.  Guard that assumption with an
        // assertion.  See DrawingGroup.WalkCurrentValue comment for more details.
        Debug.Assert(!ctx.ShouldStopWalking);

        ctx.DrawGeometry(
            Brush,
            Pen,
            Geometry
        );
    }
}