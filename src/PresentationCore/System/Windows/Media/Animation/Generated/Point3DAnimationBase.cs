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

public abstract class Point3DAnimationBase : AnimationTimeline
{
    public sealed override Type TargetPropertyType
    {
        get
        {
            ReadPreamble();

            return typeof(Point3D);
        }
    }

    public new Point3DAnimationBase Clone()
    {
        return (Point3DAnimationBase)base.Clone();
    }


    public sealed override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue,
        AnimationClock animationClock)
    {
        // Verify that object arguments are non-null since we are a value type
        ArgumentNullException.ThrowIfNull(defaultOriginValue);
        ArgumentNullException.ThrowIfNull(defaultDestinationValue);
        return GetCurrentValue((Point3D)defaultOriginValue, (Point3D)defaultDestinationValue, animationClock);
    }


    public Point3D GetCurrentValue(Point3D defaultOriginValue, Point3D defaultDestinationValue,
        AnimationClock animationClock)
    {
        ReadPreamble();

        ArgumentNullException.ThrowIfNull(animationClock);

        if (animationClock.CurrentState == ClockState.Stopped) return defaultDestinationValue;

        /*
        if (!AnimatedTypeHelpers.IsValidAnimationValuePoint3D(defaultDestinationValue))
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


    protected abstract Point3D GetCurrentValueCore(Point3D defaultOriginValue, Point3D defaultDestinationValue,
        AnimationClock animationClock);
}