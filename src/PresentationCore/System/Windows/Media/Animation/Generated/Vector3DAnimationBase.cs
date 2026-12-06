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

public abstract class Vector3DAnimationBase : AnimationTimeline
{
    public sealed override Type TargetPropertyType
    {
        get
        {
            ReadPreamble();

            return typeof(Vector3D);
        }
    }

    public new Vector3DAnimationBase Clone()
    {
        return (Vector3DAnimationBase)base.Clone();
    }


    public sealed override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue,
        AnimationClock animationClock)
    {
        // Verify that object arguments are non-null since we are a value type
        ArgumentNullException.ThrowIfNull(defaultOriginValue);
        ArgumentNullException.ThrowIfNull(defaultDestinationValue);
        return GetCurrentValue((Vector3D)defaultOriginValue, (Vector3D)defaultDestinationValue, animationClock);
    }


    public Vector3D GetCurrentValue(Vector3D defaultOriginValue, Vector3D defaultDestinationValue,
        AnimationClock animationClock)
    {
        ReadPreamble();

        ArgumentNullException.ThrowIfNull(animationClock);

        if (animationClock.CurrentState == ClockState.Stopped) return defaultDestinationValue;

        /*
        if (!AnimatedTypeHelpers.IsValidAnimationValueVector3D(defaultDestinationValue))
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


    protected abstract Vector3D GetCurrentValueCore(Vector3D defaultOriginValue, Vector3D defaultDestinationValue,
        AnimationClock animationClock);
}