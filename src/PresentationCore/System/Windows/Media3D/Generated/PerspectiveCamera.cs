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

public sealed partial class PerspectiveCamera : ProjectionCamera
{
    internal const double c_FieldOfView = 45.0;


    public static readonly DependencyProperty FieldOfViewProperty;


    internal DUCE.MultiChannelResource _duceResource;


    static PerspectiveCamera()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(PerspectiveCamera);
        FieldOfViewProperty =
            RegisterProperty("FieldOfView",
                typeof(double),
                typeofThis,
                45.0,
                FieldOfViewPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
    }


    public double FieldOfView
    {
        get => (double)GetValue(FieldOfViewProperty);
        set => SetValueInternal(FieldOfViewProperty, value);
    }


    public new PerspectiveCamera Clone()
    {
        return (PerspectiveCamera)base.Clone();
    }

    public new PerspectiveCamera CloneCurrentValue()
    {
        return (PerspectiveCamera)base.CloneCurrentValue();
    }


    private static void FieldOfViewPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (PerspectiveCamera)d;


        target.PropertyChanged(FieldOfViewProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new PerspectiveCamera();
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
            var hNearPlaneDistanceAnimations = GetAnimationResourceHandle(NearPlaneDistanceProperty, channel);
            var hFarPlaneDistanceAnimations = GetAnimationResourceHandle(FarPlaneDistanceProperty, channel);
            var hPositionAnimations = GetAnimationResourceHandle(PositionProperty, channel);
            var hLookDirectionAnimations = GetAnimationResourceHandle(LookDirectionProperty, channel);
            var hUpDirectionAnimations = GetAnimationResourceHandle(UpDirectionProperty, channel);
            var hFieldOfViewAnimations = GetAnimationResourceHandle(FieldOfViewProperty, channel);

            // Pack & send command packet
            DUCE.MILCMD_PERSPECTIVECAMERA data;
            unsafe
            {
                data.Type = MILCMD.MilCmdPerspectiveCamera;
                data.Handle = _duceResource.GetHandle(channel);
                data.htransform = hTransform;
                if (hNearPlaneDistanceAnimations.IsNull) data.nearPlaneDistance = NearPlaneDistance;
                data.hNearPlaneDistanceAnimations = hNearPlaneDistanceAnimations;
                if (hFarPlaneDistanceAnimations.IsNull) data.farPlaneDistance = FarPlaneDistance;
                data.hFarPlaneDistanceAnimations = hFarPlaneDistanceAnimations;
                if (hPositionAnimations.IsNull)
                    data.position = CompositionResourceManager.Point3DToMilPoint3F(Position);
                data.hPositionAnimations = hPositionAnimations;
                if (hLookDirectionAnimations.IsNull)
                    data.lookDirection = CompositionResourceManager.Vector3DToMilPoint3F(LookDirection);
                data.hLookDirectionAnimations = hLookDirectionAnimations;
                if (hUpDirectionAnimations.IsNull)
                    data.upDirection = CompositionResourceManager.Vector3DToMilPoint3F(UpDirection);
                data.hUpDirectionAnimations = hUpDirectionAnimations;
                if (hFieldOfViewAnimations.IsNull) data.fieldOfView = FieldOfView;
                data.hFieldOfViewAnimations = hFieldOfViewAnimations;

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_PERSPECTIVECAMERA));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_PERSPECTIVECAMERA))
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