// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: This file contains the implementation of DrawingBrush.
//              The DrawingBrush is a TileBrush which defines its tile content
//              by use of a Drawing.

namespace System.Windows.Media;

public sealed partial class DrawingBrush : TileBrush
{
    public DrawingBrush()
    {
    }

    public DrawingBrush(Drawing drawing)
    {
        Drawing = drawing;
    }


    protected override void GetContentBounds(out Rect contentBounds)
    {
        contentBounds = Drawing.GetBounds();
    }
}