// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Media.Animation;

public abstract class AnimationTimeline : Timeline
{
    public static readonly DependencyProperty IsAdditiveProperty =
        DependencyProperty.Register(
            "IsAdditive", // Property Name
            typeof(bool), // Property Type
            typeof(AnimationTimeline), // Owner Class
            new PropertyMetadata(false,
                AnimationTimeline_PropertyChangedFunction));

    public static readonly DependencyProperty IsCumulativeProperty =
        DependencyProperty.Register(
            "IsCumulative", // Property Name
            typeof(bool), // Property Type
            typeof(AnimationTimeline), // Owner Class
            new PropertyMetadata(false,
                AnimationTimeline_PropertyChangedFunction));

    public abstract Type TargetPropertyType { get; }

    public virtual bool IsDestinationDefault
    {
        get
        {
            ReadPreamble();

            return false;
        }
    }

    private static void AnimationTimeline_PropertyChangedFunction(DependencyObject d,
        DependencyPropertyChangedEventArgs e)
    {
        ((AnimationTimeline)d).PropertyChanged(e.Property);
    }


    public new AnimationTimeline Clone()
    {
        return (AnimationTimeline)base.Clone();
    }


    protected internal override Clock AllocateClock()
    {
        return new AnimationClock(this);
    }

    public new AnimationClock CreateClock()
    {
        return (AnimationClock)base.CreateClock();
    }


    public virtual object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue,
        AnimationClock animationClock)
    {
        ReadPreamble();

        return defaultDestinationValue;
    }

    protected override Duration GetNaturalDurationCore(Clock clock)
    {
        return new TimeSpan(0, 0, 1);
    }
}