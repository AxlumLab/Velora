// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: ImageDrawing represents a drawing operation that renders 
//              an image into a destination rectangle.
//

namespace System.Windows.Media;

public sealed partial class ImageDrawing : Drawing
{
    public ImageDrawing()
    {
    }

    public ImageDrawing(ImageSource imageSource, Rect rect)
    {
        ImageSource = imageSource;
        Rect = rect;
    }


    internal override void WalkCurrentValue(DrawingContextWalker ctx)
    {
        // We avoid unneccessary ShouldStopWalking checks based on assumptions
        // about when ShouldStopWalking is set.  Guard that assumption with an
        // assertion.  See DrawingGroup.WalkCurrentValue comment for more details.

        ctx.DrawImage(
            ImageSource,
            Rect
        );
    }
}