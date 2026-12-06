// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: Contains base class for DrawingContext iterators
//

namespace System.Windows.Media;

internal abstract partial class DrawingContextWalker : DrawingContext
{
    internal bool ShouldStopWalking { get; set; }

    public sealed override void Close()
    {
        Debug.Assert(false);
    }


    protected override void DisposeCore()
    {
        Debug.Assert(false);
    }

    protected void StopWalking()
    {
        ShouldStopWalking = true;
    }
}