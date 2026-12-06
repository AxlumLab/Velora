// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


namespace System.Windows.Media.Animation;

public class AnimationClock : Clock
{
    protected internal AnimationClock(AnimationTimeline animation)
        : base(animation)
    {
    }

    public new AnimationTimeline Timeline => (AnimationTimeline)base.Timeline;


    internal override bool NeedsTicksWhenActive => true;

    public object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue)
    {
        return ((AnimationTimeline)base.Timeline).GetCurrentValue(defaultOriginValue, defaultDestinationValue, this);
    }
}