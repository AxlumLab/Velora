// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

namespace System.Windows.Media;

public class PointHitTestResult : HitTestResult
{
    public PointHitTestResult(Visual visualHit, Point pointHit) : base(visualHit)
    {
        PointHit = pointHit;
    }

    public Point PointHit { get; }

    public new Visual VisualHit => (Visual)base.VisualHit;
}