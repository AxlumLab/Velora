// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: GlyphRunDrawing represents a drawing operation that renders 
//              a GlyphRun.
//

namespace System.Windows.Media;

public sealed partial class GlyphRunDrawing : Drawing
{
    public GlyphRunDrawing()
    {
    }

    public GlyphRunDrawing(Brush foregroundBrush, GlyphRun glyphRun)
    {
        GlyphRun = glyphRun;
        ForegroundBrush = foregroundBrush;
    }


    internal override void WalkCurrentValue(DrawingContextWalker ctx)
    {
        // We avoid unneccessary ShouldStopWalking checks based on assumptions
        // about when ShouldStopWalking is set.  Guard that assumption with an
        // assertion.  See DrawingGroup.WalkCurrentValue comment for more details.
        Debug.Assert(!ctx.ShouldStopWalking);

        ctx.DrawGlyphRun(
            ForegroundBrush,
            GlyphRun
        );
    }
}