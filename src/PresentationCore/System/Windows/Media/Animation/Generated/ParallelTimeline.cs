// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

namespace System.Windows.Media.Animation;

public partial class ParallelTimeline : TimelineGroup
{
    public new ParallelTimeline Clone()
    {
        return (ParallelTimeline)base.Clone();
    }

    public new ParallelTimeline CloneCurrentValue()
    {
        return (ParallelTimeline)base.CloneCurrentValue();
    }


    protected override Freezable CreateInstanceCore()
    {
        return new ParallelTimeline();
    }
}