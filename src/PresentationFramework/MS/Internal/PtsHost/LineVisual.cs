// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: Visual representing line of text. 
//


using System.Windows.Media;

namespace MS.Internal.PtsHost;

internal sealed class LineVisual : DrawingVisual
{
    internal double WidthIncludingTrailingWhitespace;

    internal DrawingContext Open()
    {
        return RenderOpen();
    }
}