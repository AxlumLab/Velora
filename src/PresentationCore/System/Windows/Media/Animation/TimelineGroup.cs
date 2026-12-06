// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows.Media.Animation;

[ContentProperty("Children")]
public abstract partial class TimelineGroup : Timeline, IAddChild
{
    protected TimelineGroup()
    {
    }

    protected TimelineGroup(TimeSpan? beginTime)
        : base(beginTime)
    {
    }

    protected TimelineGroup(TimeSpan? beginTime, Duration duration)
        : base(beginTime, duration)
    {
    }

    protected TimelineGroup(TimeSpan? beginTime, Duration duration, RepeatBehavior repeatBehavior)
        : base(beginTime, duration, repeatBehavior)
    {
    }


    void IAddChild.AddChild(object child)
    {
        WritePreamble();

        ArgumentNullException.ThrowIfNull(child);

        AddChild(child);

        WritePostscript();
    }

    void IAddChild.AddText(string childText)
    {
        WritePreamble();

        ArgumentNullException.ThrowIfNull(childText);

        AddText(childText);

        WritePostscript();
    }


    protected internal override Clock AllocateClock()
    {
        return new ClockGroup(this);
    }

    public new ClockGroup CreateClock()
    {
        return (ClockGroup)base.CreateClock();
    }

    [EditorBrowsable(EditorBrowsableState.Advanced)]
    protected virtual void AddChild(object child)
    {
        if (child is not Timeline timelineChild)
            throw new ArgumentException(SR.Timing_ChildMustBeTimeline, nameof(child));

        Children.Add(timelineChild);
    }

    [EditorBrowsable(EditorBrowsableState.Advanced)]
    protected virtual void AddText(string childText)
    {
        throw new InvalidOperationException(SR.Timing_NoTextChildren);
    }
}