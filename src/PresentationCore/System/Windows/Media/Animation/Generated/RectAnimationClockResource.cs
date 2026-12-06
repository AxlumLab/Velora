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

internal class RectAnimationClockResource : AnimationClockResource, DUCE.IResource
{
    public RectAnimationClockResource(
        Rect baseValue,
        AnimationClock animationClock
    ) : base(animationClock)
    {
        BaseValue = baseValue;
    }


    public Rect BaseValue { get; }

    public Rect CurrentValue
    {
        get
        {
            if (_animationClock != null)
                // No handoff for DrawingContext animations so we use the
                // BaseValue as the defaultOriginValue and the
                // defaultDestinationValue.  We call the Timeline's GetCurrentValue
                // directly to avoid boxing
                return ((RectAnimationBase)_animationClock.Timeline).GetCurrentValue(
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
    protected override DUCE.ResourceType ResourceType => DUCE.ResourceType.TYPE_RECTRESOURCE;

    protected override void UpdateResource(
        DUCE.ResourceHandle handle,
        DUCE.Channel channel)
    {
        DUCE.MILCMD_RECTRESOURCE cmd = new()
        {
            Type = MILCMD.MilCmdRectResource,
            Handle = handle,
            Value = CurrentValue
        };

        unsafe
        {
            channel.SendCommand(
                (byte*)&cmd,
                sizeof(DUCE.MILCMD_RECTRESOURCE));
        }

        // Validate this resource
        IsResourceInvalid = false;
    }
}