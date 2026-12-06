// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Implements services for Drawings including walking, bounding,
//              and hit-testing.
//

namespace System.Windows.Media;

internal static class DrawingServices
{
    internal static bool HitTestPoint(Drawing drawing, Point point)
    {
        if (drawing != null)
        {
            HitTestDrawingContextWalker ctx = new HitTestWithPointDrawingContextWalker(point);

            drawing.WalkCurrentValue(ctx);

            return ctx.IsHit;
        }

        return false;
    }

    internal static IntersectionDetail HitTestGeometry(Drawing drawing, PathGeometry geometry)
    {
        if (drawing != null)
        {
            HitTestDrawingContextWalker ctx =
                new HitTestWithGeometryDrawingContextWalker(geometry);

            drawing.WalkCurrentValue(ctx);

            return ctx.IntersectionDetail;
        }

        return IntersectionDetail.Empty;
    }

    internal static DrawingGroup DrawingGroupFromRenderData(RenderData renderData)
    {
        //
        // Create & open a new DrawingGroup
        //

        DrawingGroup drawingGroup = new();

        var dc = drawingGroup.Open();

        //
        // Create a DrawingGroup from the RenderData by walking
        // the RenderData & having it forward it's base value's
        // and animations to DrawingGroup
        //

        //
        // The Drawing tree we're about to produce should not be an inheritance context,
        // since that would place all mutable Freezables in the render data into shared
        // state, which would in turn case them to lose their inheritance context entirely.
        // This is controlled by setting "CanBeInheritanceContext" to false on the
        // DrawingContext which will then be applied to all new objects it creates.
        //

        var ddc = dc as DrawingDrawingContext;

        ddc?.CanBeInheritanceContext = false;

        DrawingContextDrawingContextWalker walker =
            new(dc);

        renderData.BaseValueDrawingContextWalk(walker);

        //
        // Close the DrawingContext & return the new DrawingGroup
        //

        dc.Close();

        return drawingGroup;
    }
}