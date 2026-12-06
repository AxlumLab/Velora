// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: DrawingImage class
//                  An ImageSource with a Drawing for content
//
//
//

namespace System.Windows.Media;

public sealed partial class DrawingImage : ImageSource
{
    public DrawingImage()
    {
    }

    public DrawingImage(Drawing drawing)
    {
        Drawing = drawing;
    }

    public override double Width
    {
        get
        {
            ReadPreamble();

            return Size.Width;
        }
    }

    public override double Height
    {
        get
        {
            ReadPreamble();

            return Size.Height;
        }
    }

    public override ImageMetadata Metadata
    {
        get
        {
            ReadPreamble();

            // DrawingImage does not have any metadata currently defined.
            return null;
        }
    }

    internal override Size Size
    {
        get
        {
            var drawing = Drawing;

            if (drawing != null)
            {
                var size = drawing.GetBounds().Size;

                if (!size.IsEmpty) return size;

                return new Size();
            }

            return new Size();
        }
    }
}