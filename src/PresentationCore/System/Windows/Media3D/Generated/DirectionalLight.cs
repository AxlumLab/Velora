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

public sealed partial class DirectionalLight : Light
{
    public static readonly DependencyProperty DirectionProperty;

    internal static Vector3D s_Direction = new(0, 0, -1);


    internal DUCE.MultiChannelResource _duceResource;


    static DirectionalLight()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(DirectionalLight);
        DirectionProperty =
            RegisterProperty("Direction",
                typeof(Vector3D),
                typeofThis,
                new Vector3D(0, 0, -1),
                DirectionPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
    }


    public Vector3D Direction
    {
        get => (Vector3D)GetValue(DirectionProperty);
        set => SetValueInternal(DirectionProperty, value);
    }


    public new DirectionalLight Clone()
    {
        return (DirectionalLight)base.Clone();
    }

    public new DirectionalLight CloneCurrentValue()
    {
        return (DirectionalLight)base.CloneCurrentValue();
    }


    private static void DirectionPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (DirectionalLight)d;


        target.PropertyChanged(DirectionProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DirectionalLight();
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
            var hDirectionAnimations = GetAnimationResourceHandle(DirectionProperty, channel);

            // Pack & send command packet
            DUCE.MILCMD_DIRECTIONALLIGHT data;
            unsafe
            {
                data.Type = MILCMD.MilCmdDirectionalLight;
                data.Handle = _duceResource.GetHandle(channel);
                data.htransform = hTransform;
                if (hColorAnimations.IsNull) data.color = CompositionResourceManager.ColorToMilColorF(Color);
                data.hColorAnimations = hColorAnimations;
                if (hDirectionAnimations.IsNull)
                    data.direction = CompositionResourceManager.Vector3DToMilPoint3F(Direction);
                data.hDirectionAnimations = hDirectionAnimations;

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_DIRECTIONALLIGHT));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_DIRECTIONALLIGHT))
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