// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//

namespace System.Windows.Media;

public class PointHitTestParameters : HitTestParameters
{
    public PointHitTestParameters(Point point)
    {
        HitPoint = point;
    }

    public Point HitPoint { get; private set; }

    internal void SetHitPoint(Point hitPoint)
    {
        HitPoint = hitPoint;
    }
}