// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Media3D;

namespace System.Windows.Media.Animation;

public abstract class QuaternionAnimationBase : AnimationTimeline
{
    public sealed override Type TargetPropertyType
    {
        get
        {
            ReadPreamble();

            return typeof(Quaternion);
        }
    }

    public new QuaternionAnimationBase Clone()
    {
        return (QuaternionAnimationBase)base.Clone();
    }


    public sealed override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue,
        AnimationClock animationClock)
    {
        // Verify that object arguments are non-null since we are a value type
        ArgumentNullException.ThrowIfNull(defaultOriginValue);
        ArgumentNullException.ThrowIfNull(defaultDestinationValue);
        return GetCurrentValue((Quaternion)defaultOriginValue, (Quaternion)defaultDestinationValue, animationClock);
    }


    public Quaternion GetCurrentValue(Quaternion defaultOriginValue, Quaternion defaultDestinationValue,
        AnimationClock animationClock)
    {
        ReadPreamble();

        ArgumentNullException.ThrowIfNull(animationClock);

        if (animationClock.CurrentState == ClockState.Stopped) return defaultDestinationValue;

        /*
        if (!AnimatedTypeHelpers.IsValidAnimationValueQuaternion(defaultDestinationValue))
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


    protected abstract Quaternion GetCurrentValueCore(Quaternion defaultOriginValue, Quaternion defaultDestinationValue,
        AnimationClock animationClock);
}