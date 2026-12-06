// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Composition;

namespace System.Windows.Media;

public sealed partial class EllipseGeometry : Geometry
{
    internal const double c_RadiusX = 0.0;
    internal const double c_RadiusY = 0.0;


    public static readonly DependencyProperty RadiusXProperty;
    public static readonly DependencyProperty RadiusYProperty;
    public static readonly DependencyProperty CenterProperty;
    internal static Point s_Center = new();


    internal DUCE.MultiChannelResource _duceResource;


    static EllipseGeometry()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(EllipseGeometry);
        RadiusXProperty =
            RegisterProperty("RadiusX",
                typeof(double),
                typeofThis,
                0.0,
                RadiusXPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        RadiusYProperty =
            RegisterProperty("RadiusY",
                typeof(double),
                typeofThis,
                0.0,
                RadiusYPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        CenterProperty =
            RegisterProperty("Center",
                typeof(Point),
                typeofThis,
                new Point(),
                CenterPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
    }


    public double RadiusX
    {
        get => (double)GetValue(RadiusXProperty);
        set => SetValueInternal(RadiusXProperty, value);
    }

    public double RadiusY
    {
        get => (double)GetValue(RadiusYProperty);
        set => SetValueInternal(RadiusYProperty, value);
    }

    public Point Center
    {
        get => (Point)GetValue(CenterProperty);
        set => SetValueInternal(CenterProperty, value);
    }


    //
    //  This property finds the correct initial size for the _effectiveValues store on the
    //  current DependencyObject as a performance optimization
    //
    //  This includes:
    //    RadiusX
    //    RadiusY
    //    Center
    //
    internal override int EffectiveValuesInitialSize => 3;


    public new EllipseGeometry Clone()
    {
        return (EllipseGeometry)base.Clone();
    }

    public new EllipseGeometry CloneCurrentValue()
    {
        return (EllipseGeometry)base.CloneCurrentValue();
    }


    private static void RadiusXPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (EllipseGeometry)d;


        target.PropertyChanged(RadiusXProperty);
    }

    private static void RadiusYPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (EllipseGeometry)d;


        target.PropertyChanged(RadiusYProperty);
    }

    private static void CenterPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (EllipseGeometry)d;


        target.PropertyChanged(CenterProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new EllipseGeometry();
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
                ReferenceEquals(vTransform, Transform.Identity)
               )
                hTransform = DUCE.ResourceHandle.Null;
            else
                hTransform = ((DUCE.IResource)vTransform).GetHandle(channel);

            // Obtain handles for animated properties
            var hRadiusXAnimations = GetAnimationResourceHandle(RadiusXProperty, channel);
            var hRadiusYAnimations = GetAnimationResourceHandle(RadiusYProperty, channel);
            var hCenterAnimations = GetAnimationResourceHandle(CenterProperty, channel);

            // Pack & send command packet
            DUCE.MILCMD_ELLIPSEGEOMETRY data;
            unsafe
            {
                data.Type = MILCMD.MilCmdEllipseGeometry;
                data.Handle = _duceResource.GetHandle(channel);
                data.hTransform = hTransform;
                if (hRadiusXAnimations.IsNull) data.RadiusX = RadiusX;
                data.hRadiusXAnimations = hRadiusXAnimations;
                if (hRadiusYAnimations.IsNull) data.RadiusY = RadiusY;
                data.hRadiusYAnimations = hRadiusYAnimations;
                if (hCenterAnimations.IsNull) data.Center = Center;
                data.hCenterAnimations = hCenterAnimations;

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_ELLIPSEGEOMETRY));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_ELLIPSEGEOMETRY))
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