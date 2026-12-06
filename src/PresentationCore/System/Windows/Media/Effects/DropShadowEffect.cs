// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

namespace System.Windows.Media.Effects;

public partial class DropShadowEffect
{
    internal override Rect GetRenderBounds(Rect contentBounds)
    {
        Point topLeft = new();
        Point bottomRight = new();

        var radius = BlurRadius;
        topLeft.X = contentBounds.TopLeft.X - radius;
        topLeft.Y = contentBounds.TopLeft.Y - radius;
        bottomRight.X = contentBounds.BottomRight.X + radius;
        bottomRight.Y = contentBounds.BottomRight.Y + radius;

        var depth = ShadowDepth;
        var direction = Math.PI / 180 * Direction;
        var offsetX = depth * Math.Cos(direction);
        var offsetY = depth * Math.Sin(direction);

        // If the shadow is horizontally aligned or to the right of the original element...
        if (offsetX >= 0.0f)
            bottomRight.X += offsetX;
        // If the shadow is to the left of the original element...
        else
            topLeft.X += offsetX;

        // If the shadow is above the original element...
        if (offsetY >= 0.0f)
            topLeft.Y -= offsetY;
        // If the shadow is below the original element...
        else
            bottomRight.Y -= offsetY;

        return new Rect(topLeft, bottomRight);
    }
}