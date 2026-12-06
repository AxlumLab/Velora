// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: VideoDrawing represents a drawing operation that renders 
//              video into a destination rectangle.
//

namespace System.Windows.Media;

public sealed partial class VideoDrawing : Drawing
{
    internal override void WalkCurrentValue(DrawingContextWalker ctx)
    {
        // We avoid unneccessary ShouldStopWalking checks based on assumptions
        // about when ShouldStopWalking is set.  Guard that assumption with an
        // assertion.  See DrawingGroup.WalkCurrentValue comment for more details.
        Debug.Assert(!ctx.ShouldStopWalking);

        ctx.DrawVideo(
            Player,
            Rect
        );
    }
}