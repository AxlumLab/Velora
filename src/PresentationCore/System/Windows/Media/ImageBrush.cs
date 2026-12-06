// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: This file contains the implementation of ImageBrush.
//              The ImageBrush is a TileBrush which defines its tile content
//              by use of an ImageSource.
//

namespace System.Windows.Media;

public sealed partial class ImageBrush : TileBrush
{
    public ImageBrush()
    {
        // We do this so that the property, when read, is consistent - not that
        // this will every actually affect drawing.
    }

    public ImageBrush(ImageSource image)
    {
        ImageSource = image;
    }


    protected override void GetContentBounds(out Rect contentBounds)
    {
        // Note, only implemented for DrawingImages.

        contentBounds = Rect.Empty;
        if (ImageSource is DrawingImage di)
        {
            var drawing = di.Drawing;
            if (drawing != null) contentBounds = drawing.Bounds;
        }
    }
}