// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

namespace System.Windows.Media.Effects;

public partial class BlurEffect
{
    internal override Rect GetRenderBounds(Rect contentBounds)
    {
        Point topLeft = new();
        Point bottomRight = new();

        var radius = Radius;
        topLeft.X = contentBounds.TopLeft.X - radius;
        topLeft.Y = contentBounds.TopLeft.Y - radius;
        bottomRight.X = contentBounds.BottomRight.X + radius;
        bottomRight.Y = contentBounds.BottomRight.Y + radius;

        return new Rect(topLeft, bottomRight);
    }
}