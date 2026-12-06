// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Composition;

namespace System.Windows.Media.Animation;

internal class DoubleAnimationClockResource : AnimationClockResource, DUCE.IResource
{
    public DoubleAnimationClockResource(
        double baseValue,
        AnimationClock animationClock
    ) : base(animationClock)
    {
        BaseValue = baseValue;
    }


    public double BaseValue { get; }

    public double CurrentValue
    {
        get
        {
            if (_animationClock != null)
                // No handoff for DrawingContext animations so we use the
                // BaseValue as the defaultOriginValue and the
                // defaultDestinationValue.  We call the Timeline's GetCurrentValue
                // directly to avoid boxing
                return ((DoubleAnimationBase)_animationClock.Timeline).GetCurrentValue(
                    BaseValue, // defaultOriginValue
                    BaseValue, // defaultDesinationValue
                    _animationClock); // clock

            return BaseValue;
        }
    }


    //
    // Method which returns the DUCE type of this class.
    // The base class needs this type when calling CreateOrAddRefOnChannel.
    // By providing this via a virtual, we avoid a per-instance storage cost.
    //
    protected override DUCE.ResourceType ResourceType => DUCE.ResourceType.TYPE_DOUBLERESOURCE;

    protected override void UpdateResource(
        DUCE.ResourceHandle handle,
        DUCE.Channel channel)
    {
        DUCE.MILCMD_DOUBLERESOURCE cmd = new()
        {
            Type = MILCMD.MilCmdDoubleResource,
            Handle = handle,
            Value = CurrentValue
        };

        unsafe
        {
            channel.SendCommand(
                (byte*)&cmd,
                sizeof(DUCE.MILCMD_DOUBLERESOURCE));
        }

        // Validate this resource
        IsResourceInvalid = false;
    }
}