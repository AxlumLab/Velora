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

public sealed partial class AxisAngleRotation3D : Rotation3D
{
    internal const double c_Angle = 0.0;


    public static readonly DependencyProperty AxisProperty;
    public static readonly DependencyProperty AngleProperty;

    internal static Vector3D s_Axis = new(0, 1, 0);


    internal DUCE.MultiChannelResource _duceResource;


    static AxisAngleRotation3D()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(AxisAngleRotation3D);
        AxisProperty =
            RegisterProperty("Axis",
                typeof(Vector3D),
                typeofThis,
                new Vector3D(0, 1, 0),
                AxisPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        AngleProperty =
            RegisterProperty("Angle",
                typeof(double),
                typeofThis,
                0.0,
                AnglePropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
    }


    public Vector3D Axis
    {
        get => (Vector3D)GetValue(AxisProperty);
        set => SetValueInternal(AxisProperty, value);
    }

    public double Angle
    {
        get => (double)GetValue(AngleProperty);
        set => SetValueInternal(AngleProperty, value);
    }


    public new AxisAngleRotation3D Clone()
    {
        return (AxisAngleRotation3D)base.Clone();
    }

    public new AxisAngleRotation3D CloneCurrentValue()
    {
        return (AxisAngleRotation3D)base.CloneCurrentValue();
    }


    private static void AxisPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (AxisAngleRotation3D)d;


        target.AxisPropertyChangedHook(e);

        target.PropertyChanged(AxisProperty);
    }

    private static void AnglePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (AxisAngleRotation3D)d;


        target.AnglePropertyChangedHook(e);

        target.PropertyChanged(AngleProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new AxisAngleRotation3D();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            base.UpdateResource(channel, skipOnChannelCheck);

            // Obtain handles for animated properties
            var hAxisAnimations = GetAnimationResourceHandle(AxisProperty, channel);
            var hAngleAnimations = GetAnimationResourceHandle(AngleProperty, channel);

            // Pack & send command packet
            DUCE.MILCMD_AXISANGLEROTATION3D data;
            unsafe
            {
                data.Type = MILCMD.MilCmdAxisAngleRotation3D;
                data.Handle = _duceResource.GetHandle(channel);
                if (hAxisAnimations.IsNull) data.axis = CompositionResourceManager.Vector3DToMilPoint3F(Axis);
                data.hAxisAnimations = hAxisAnimations;
                if (hAngleAnimations.IsNull) data.angle = Angle;
                data.hAngleAnimations = hAngleAnimations;

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_AXISANGLEROTATION3D));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_AXISANGLEROTATION3D))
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