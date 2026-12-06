// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Composition;

namespace System.Windows.Media.Media3D;

public sealed partial class PointLight : PointLightBase
{
    internal DUCE.MultiChannelResource _duceResource;


    public new PointLight Clone()
    {
        return (PointLight)base.Clone();
    }

    public new PointLight CloneCurrentValue()
    {
        return (PointLight)base.CloneCurrentValue();
    }


    protected override Freezable CreateInstanceCore()
    {
        return new PointLight();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            base.UpdateResource(channel, skipOnChannelCheck);

            // Read values of properties into local variables
            var vTransform = Transform;

            // Obtain handles for properties that implement DUCE.IResource
            DUCE.ResourceHandle hTransform;
            if (vTransform == null ||
                ReferenceEquals(vTransform, Transform3D.Identity)
               )
                hTransform = DUCE.ResourceHandle.Null;
            else
                hTransform = ((DUCE.IResource)vTransform).GetHandle(channel);

            // Obtain handles for animated properties
            var hColorAnimations = GetAnimationResourceHandle(ColorProperty, channel);
            var hPositionAnimations = GetAnimationResourceHandle(PositionProperty, channel);
            var hRangeAnimations = GetAnimationResourceHandle(RangeProperty, channel);
            var hConstantAttenuationAnimations = GetAnimationResourceHandle(ConstantAttenuationProperty, channel);
            var hLinearAttenuationAnimations = GetAnimationResourceHandle(LinearAttenuationProperty, channel);
            var hQuadraticAttenuationAnimations = GetAnimationResourceHandle(QuadraticAttenuationProperty, channel);

            // Pack & send command packet
            DUCE.MILCMD_POINTLIGHT data;
            unsafe
            {
                data.Type = MILCMD.MilCmdPointLight;
                data.Handle = _duceResource.GetHandle(channel);
                data.htransform = hTransform;
                if (hColorAnimations.IsNull) data.color = CompositionResourceManager.ColorToMilColorF(Color);
                data.hColorAnimations = hColorAnimations;
                if (hPositionAnimations.IsNull)
                    data.position = CompositionResourceManager.Point3DToMilPoint3F(Position);
                data.hPositionAnimations = hPositionAnimations;
                if (hRangeAnimations.IsNull) data.range = Range;
                data.hRangeAnimations = hRangeAnimations;
                if (hConstantAttenuationAnimations.IsNull) data.constantAttenuation = ConstantAttenuation;
                data.hConstantAttenuationAnimations = hConstantAttenuationAnimations;
                if (hLinearAttenuationAnimations.IsNull) data.linearAttenuation = LinearAttenuation;
                data.hLinearAttenuationAnimations = hLinearAttenuationAnimations;
                if (hQuadraticAttenuationAnimations.IsNull) data.quadraticAttenuation = QuadraticAttenuation;
                data.hQuadraticAttenuationAnimations = hQuadraticAttenuationAnimations;

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_POINTLIGHT));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_POINTLIGHT))
        {
            var vTransform = Transform;
            if (vTransform != null) ((DUCE.IResource)vTransform).AddRefOnChannel(channel);

            AddRefOnChannelAnimations(channel);


            UpdateResource(channel, true /* skip "on channel" check - we already know that we're on channel */);
        }

        return _duceResource.GetHandle(channel);
    }

    internal override void ReleaseOnChannelCore(DUCE.Channel channel)
    {
        Debug.Assert(_duceResource.IsOnChannel(channel));

        if (_duceResource.ReleaseOnChannel(channel))
        {
            var vTransform = Transform;
            if (vTransform != null) ((DUCE.IResource)vTransform).ReleaseOnChannel(channel);

            ReleaseOnChannelAnimations(channel);
        }
    }

    internal override DUCE.ResourceHandle GetHandleCore(DUCE.Channel channel)
    {
        // Note that we are in a lock here already.
        return _duceResource.GetHandle(channel);
    }

    internal override int GetChannelCountCore()
    {
        // must already be in composition lock here
        return _duceResource.GetChannelCount();
    }

    internal override DUCE.Channel GetChannelCore(int index)
    {
        // Note that we are in a lock here already.
        return _duceResource.GetChannel(index);
    }
}