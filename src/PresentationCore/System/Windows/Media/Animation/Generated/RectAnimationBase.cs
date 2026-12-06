// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

namespace System.Windows.Media.Animation;

public abstract class RectAnimationBase : AnimationTimeline
{
    public sealed override Type TargetPropertyType
    {
        get
        {
            ReadPreamble();

            return typeof(Rect);
        }
    }

    public new RectAnimationBase Clone()
    {
        return (RectAnimationBase)base.Clone();
    }


    public sealed override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue,
        AnimationClock animationClock)
    {
        // Verify that object arguments are non-null since we are a value type
        ArgumentNullException.ThrowIfNull(defaultOriginValue);
        ArgumentNullException.ThrowIfNull(defaultDestinationValue);
        return GetCurrentValue((Rect)defaultOriginValue, (Rect)defaultDestinationValue, animationClock);
    }


    public Rect GetCurrentValue(Rect defaultOriginValue, Rect defaultDestinationValue, AnimationClock animationClock)
    {
        ReadPreamble();

        ArgumentNullException.ThrowIfNull(animationClock);

        if (animationClock.CurrentState == ClockState.Stopped) return defaultDestinationValue;

        /*
        if (!AnimatedTypeHelpers.IsValidAnimationValueRect(defaultDestinationValue))
        {
            throw new ArgumentException(
                SR.Format(
                    SR.Animation_InvalidBaseValue,
                    defaultDestinationValue,
                    defaultDestinationValue.GetType(),
                    GetType()),
                    "defaultDestinationValue");
        }
        */

        return GetCurrentValueCore(defaultOriginValue, defaultDestinationValue, animationClock);
    }


    protected abstract Rect GetCurrentValueCore(Rect defaultOriginValue, Rect defaultDestinationValue,
        AnimationClock animationClock);
}