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

public sealed partial class RectangleGeometry : Geometry
{
    internal const double c_RadiusX = 0.0;
    internal const double c_RadiusY = 0.0;


    public static readonly DependencyProperty RadiusXProperty;
    public static readonly DependencyProperty RadiusYProperty;
    public static readonly DependencyProperty RectProperty;
    internal static Rect s_Rect = Rect.Empty;


    internal DUCE.MultiChannelResource _duceResource;


    static RectangleGeometry()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(RectangleGeometry);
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
        RectProperty =
            RegisterProperty("Rect",
                typeof(Rect),
                typeofThis,
                Rect.Empty,
                RectPropertyChanged,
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

    public Rect Rect
    {
        get => (Rect)GetValue(RectProperty);
        set => SetValueInternal(RectProperty, value);
    }


    //
    //  This property finds the correct initial size for the _effectiveValues store on the
    //  current DependencyObject as a performance optimization
    //
    //  This includes:
    //    Rect
    //
    internal override int EffectiveValuesInitialSize => 1;


    public new RectangleGeometry Clone()
    {
        return (RectangleGeometry)base.Clone();
    }

    public new RectangleGeometry CloneCurrentValue()
    {
        return (RectangleGeometry)base.CloneCurrentValue();
    }


    private static void RadiusXPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (RectangleGeometry)d;


        target.PropertyChanged(RadiusXProperty);
    }

    private static void RadiusYPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (RectangleGeometry)d;


        target.PropertyChanged(RadiusYProperty);
    }

    private static void RectPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (RectangleGeometry)d;


        target.PropertyChanged(RectProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new RectangleGeometry();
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
            var hRectAnimations = GetAnimationResourceHandle(RectProperty, channel);

            // Pack & send command packet
            DUCE.MILCMD_RECTANGLEGEOMETRY data;
            unsafe
            {
                data.Type = MILCMD.MilCmdRectangleGeometry;
                data.Handle = _duceResource.GetHandle(channel);
                data.hTransform = hTransform;
                if (hRadiusXAnimations.IsNull) data.RadiusX = RadiusX;
                data.hRadiusXAnimations = hRadiusXAnimations;
                if (hRadiusYAnimations.IsNull) data.RadiusY = RadiusY;
                data.hRadiusYAnimations = hRadiusYAnimations;
                if (hRectAnimations.IsNull) data.Rect = Rect;
                data.hRectAnimations = hRectAnimations;

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_RECTANGLEGEOMETRY));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_RECTANGLEGEOMETRY))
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