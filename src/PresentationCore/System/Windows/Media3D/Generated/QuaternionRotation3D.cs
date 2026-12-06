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

public sealed partial class QuaternionRotation3D : Rotation3D
{
    public static readonly DependencyProperty QuaternionProperty;

    internal static Quaternion s_Quaternion = Quaternion.Identity;


    private Quaternion _cachedQuaternionValue = Quaternion.Identity;

    internal DUCE.MultiChannelResource _duceResource;


    static QuaternionRotation3D()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(QuaternionRotation3D);
        QuaternionProperty =
            RegisterProperty("Quaternion",
                typeof(Quaternion),
                typeofThis,
                Quaternion.Identity,
                QuaternionPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
    }


    public Quaternion Quaternion
    {
        get
        {
            ReadPreamble();
            return _cachedQuaternionValue;
        }
        set => SetValueInternal(QuaternionProperty, value);
    }


    //
    //  This property finds the correct initial size for the _effectiveValues store on the
    //  current DependencyObject as a performance optimization
    //
    //  This includes:
    //    Quaternion
    //
    internal override int EffectiveValuesInitialSize => 1;


    public new QuaternionRotation3D Clone()
    {
        return (QuaternionRotation3D)base.Clone();
    }

    public new QuaternionRotation3D CloneCurrentValue()
    {
        return (QuaternionRotation3D)base.CloneCurrentValue();
    }


    private static void QuaternionPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (QuaternionRotation3D)d;

        target._cachedQuaternionValue = (Quaternion)e.NewValue;


        target.PropertyChanged(QuaternionProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new QuaternionRotation3D();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            base.UpdateResource(channel, skipOnChannelCheck);

            // Obtain handles for animated properties
            var hQuaternionAnimations = GetAnimationResourceHandle(QuaternionProperty, channel);

            // Pack & send command packet
            DUCE.MILCMD_QUATERNIONROTATION3D data;
            unsafe
            {
                data.Type = MILCMD.MilCmdQuaternionRotation3D;
                data.Handle = _duceResource.GetHandle(channel);
                if (hQuaternionAnimations.IsNull)
                    data.quaternion = CompositionResourceManager.QuaternionToMilQuaternionF(Quaternion);
                data.hQuaternionAnimations = hQuaternionAnimations;

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_QUATERNIONROTATION3D));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_QUATERNIONROTATION3D))
        {
            AddRefOnChannelAnimations(channel);


            UpdateResource(channel, true /* skip "on channel" check - we already know that we're on channel */);
        }

        return _duceResource.GetHandle(channel);
    }

    internal override void ReleaseOnChannelCore(DUCE.Channel channel)
    {
        Debug.Assert(_duceResource.IsOnChannel(channel));

        if (_duceResource.ReleaseOnChannel(channel)) ReleaseOnChannelAnimations(channel);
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