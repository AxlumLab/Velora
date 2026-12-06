// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

namespace System.Windows.Media;

public class GeometryHitTestResult : HitTestResult
{
    public GeometryHitTestResult(
        Visual visualHit,
        IntersectionDetail intersectionDetail) : base(visualHit)
    {
        IntersectionDetail = intersectionDetail;
    }

    public IntersectionDetail IntersectionDetail { get; }

    public new Visual VisualHit => (Visual)base.VisualHit;
}