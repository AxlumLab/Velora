// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using MS.Internal;

namespace System.Windows.Media.Animation;

public partial class ParallelTimeline : TimelineGroup
{
    public static readonly DependencyProperty SlipBehaviorProperty =
        DependencyProperty.Register(
            "SlipBehavior",
            typeof(SlipBehavior),
            typeof(ParallelTimeline),
            new PropertyMetadata(
                SlipBehavior.Grow,
                ParallelTimeline_PropertyChangedFunction),
            ValidateSlipBehavior);

    public ParallelTimeline()
    {
    }

    public ParallelTimeline(TimeSpan? beginTime)
        : base(beginTime)
    {
    }

    public ParallelTimeline(TimeSpan? beginTime, Duration duration)
        : base(beginTime, duration)
    {
    }

    public ParallelTimeline(TimeSpan? beginTime, Duration duration, RepeatBehavior repeatBehavior)
        : base(beginTime, duration, repeatBehavior)
    {
    }

    [DefaultValue(SlipBehavior.Grow)]
    public SlipBehavior SlipBehavior
    {
        get => (SlipBehavior)GetValue(SlipBehaviorProperty);
        set => SetValue(SlipBehaviorProperty, value);
    }


    protected override Duration GetNaturalDurationCore(Clock clock)
    {
        Duration simpleDuration = TimeSpan.Zero;


        if (clock is ClockGroup clockGroup)
        {
            var children = clockGroup.InternalChildren;

            // The container ends when all of its children have ended at least
            // one of their active periods.
            if (children != null)
            {
                var hasChildWithUnresolvedDuration = false;

                for (var childIndex = 0; childIndex < children.Count; childIndex++)
                {
                    var childEndOfActivePeriod = children[childIndex].EndOfActivePeriod;

                    if (childEndOfActivePeriod == Duration.Forever)
                        // If we have even one child with a duration of forever
                        // our resolved duration will also be forever. It doesn't
                        // matter if other children have unresolved durations.
                        return Duration.Forever;

                    if (childEndOfActivePeriod == Duration.Automatic)
                        hasChildWithUnresolvedDuration = true;
                    else if (childEndOfActivePeriod > simpleDuration) simpleDuration = childEndOfActivePeriod;
                }

                // We've iterated through all our children. We know that at this
                // point none of them have a duration of Forever or we would have
                // returned already. If any of them still have unresolved 
                // durations then our duration is also still unresolved and we
                // will return automatic. Otherwise, we'll fall out of the 'if'
                // block and return the simpleDuration as our final resolved 
                // duration.
                if (hasChildWithUnresolvedDuration) return Duration.Automatic;
            }
        }

        return simpleDuration;
    }


    private static bool ValidateSlipBehavior(object value)
    {
        return TimeEnumHelper.IsValidSlipBehavior((SlipBehavior)value);
    }

    internal static void ParallelTimeline_PropertyChangedFunction(DependencyObject d,
        DependencyPropertyChangedEventArgs e)
    {
        ((ParallelTimeline)d).PropertyChanged(e.Property);
    }
}