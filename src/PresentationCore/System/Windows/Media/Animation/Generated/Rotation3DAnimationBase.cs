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

public abstract class Rotation3DAnimationBase : AnimationTimeline
{
    public sealed override Type TargetPropertyType
    {
        get
        {
            ReadPreamble();

            return typeof(Rotation3D);
        }
    }

    public new Rotation3DAnimationBase Clone()
    {
        return (Rotation3DAnimationBase)base.Clone();
    }


    public sealed override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue,
        AnimationClock animationClock)
    {
        return GetCurrentValue((Rotation3D)defaultOriginValue, (Rotation3D)defaultDestinationValue, animationClock);
    }


    public Rotation3D GetCurrentValue(Rotation3D defaultOriginValue, Rotation3D defaultDestinationValue,
        AnimationClock animationClock)
    {
        ReadPreamble();

        ArgumentNullException.ThrowIfNull(animationClock);

        if (animationClock.CurrentState == ClockState.Stopped) return defaultDestinationValue;

        /*
        if (!AnimatedTypeHelpers.IsValidAnimationValueRotation3D(defaultDestinationValue))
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


    protected abstract Rotation3D GetCurrentValueCore(Rotation3D defaultOriginValue, Rotation3D defaultDestinationValue,
        AnimationClock animationClock);
}