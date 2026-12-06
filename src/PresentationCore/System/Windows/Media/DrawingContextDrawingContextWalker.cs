// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: DrawingContextDrawingContextWalker is a DrawingContextWalker
//              that forwards all of it's calls to a DrawingContext.
//

namespace System.Windows.Media;

internal partial class DrawingContextDrawingContextWalker : DrawingContextWalker
{
    // DrawingContext to forward calls to
    private readonly DrawingContext _drawingContext;

    public DrawingContextDrawingContextWalker(DrawingContext drawingContext)
    {
        Debug.Assert(drawingContext != null);

        _drawingContext = drawingContext;
    }
}