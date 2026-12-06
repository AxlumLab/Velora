// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

namespace System.Windows.Media;

public abstract class HitTestResult
{
    internal HitTestResult(DependencyObject visualHit)
    {
        VisualHit = visualHit;
    }

    public DependencyObject VisualHit { get; }
}