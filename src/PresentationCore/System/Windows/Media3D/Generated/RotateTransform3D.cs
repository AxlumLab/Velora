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

public sealed partial class RotateTransform3D : AffineTransform3D
{
    internal const double c_CenterX = 0.0;
    internal const double c_CenterY = 0.0;
    internal const double c_CenterZ = 0.0;


    public static readonly DependencyProperty CenterXProperty;
    public static readonly DependencyProperty CenterYProperty;
    public static readonly DependencyProperty CenterZProperty;
    public static readonly DependencyProperty RotationProperty;
    internal static Rotation3D s_Rotation = Rotation3D.Identity;


    private double _cachedCenterXValue;
    private double _cachedCenterYValue;
    private double _cachedCenterZValue;
    private Rotation3D _cachedRotationValue = Rotation3D.Identity;

    internal DUCE.MultiChannelResource _duceResource;


    static RotateTransform3D()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.
        Debug.Assert(s_Rotation == null || s_Rotation.IsFrozen,
            "Detected context bound default value RotateTransform3D.s_Rotation (See OS Bug #947272).");


        // Initializations
        var typeofThis = typeof(RotateTransform3D);
        CenterXProperty =
            RegisterProperty("CenterX",
                typeof(double),
                typeofThis,
                0.0,
                CenterXPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        CenterYProperty =
            RegisterProperty("CenterY",
                typeof(double),
                typeofThis,
                0.0,
                CenterYPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        CenterZProperty =
            RegisterProperty("CenterZ",
                typeof(double),
                typeofThis,
                0.0,
                CenterZPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        RotationProperty =
            RegisterProperty("Rotation",
                typeof(Rotation3D),
                typeofThis,
                Rotation3D.Identity,
                RotationPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public double CenterX
    {
        get
        {
            ReadPreamble();
            return _cachedCenterXValue;
        }
        set => SetValueInternal(CenterXProperty, value);
    }

    public double CenterY
    {
        get
        {
            ReadPreamble();
            return _cachedCenterYValue;
        }
        set => SetValueInternal(CenterYProperty, value);
    }

    public double CenterZ
    {
        get
        {
            ReadPreamble();
            return _cachedCenterZValue;
        }
        set => SetValueInternal(CenterZProperty, value);
    }

    public Rotation3D Rotation
    {
        get
        {
            ReadPreamble();
            return _cachedRotationValue;
        }
        set => SetValueInternal(RotationProperty, value);
    }


    public new RotateTransform3D Clone()
    {
        return (RotateTransform3D)base.Clone();
    }

    public new RotateTransform3D CloneCurrentValue()
    {
        return (RotateTransform3D)base.CloneCurrentValue();
    }


    private static void CenterXPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (RotateTransform3D)d;

        target._cachedCenterXValue = (double)e.NewValue;


        target.PropertyChanged(CenterXProperty);
    }

    private static void CenterYPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (RotateTransform3D)d;

        target._cachedCenterYValue = (double)e.NewValue;


        target.PropertyChanged(CenterYProperty);
    }

    private static void CenterZPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (RotateTransform3D)d;

        target._cachedCenterZValue = (double)e.NewValue;


        target.PropertyChanged(CenterZProperty);
    }

    private static void RotationPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // The first change to the default value of a mutable collection property (e.g. GeometryGroup.Children) 
        // will promote the property value from a default value to a local value. This is technically a sub-property 
        // change because the collection was changed and not a new collection set (GeometryGroup.Children.
        // Add versus GeometryGroup.Children = myNewChildrenCollection). However, we never marshalled 
        // the default value to the compositor. If the property changes from a default value, the new local value 
        // needs to be marshalled to the compositor. We detect this scenario with the second condition 
        // e.OldValueSource != e.NewValueSource. Specifically in this scenario the OldValueSource will be 
        // Default and the NewValueSource will be Local.
        if (e.IsASubPropertyChange &&
            e.OldValueSource == e.NewValueSource)
            return;


        var target = (RotateTransform3D)d;


        target._cachedRotationValue = (Rotation3D)e.NewValue;

        var oldV = (Rotation3D)e.OldValue;
        var newV = (Rotation3D)e.NewValue;
        var dispatcher = target.Dispatcher;

        if (dispatcher != null)
        {
            var targetResource = (DUCE.IResource)target;
            using (CompositionEngineLock.Acquire())
            {
                var channelCount = targetResource.GetChannelCount();

                for (var channelIndex = 0; channelIndex < channelCount; channelIndex++)
                {
                    var channel = targetResource.GetChannel(channelIndex);
                    Debug.Assert(!channel.IsOutOfBandChannel);
                    Debug.Assert(!targetResource.GetHandle(channel).IsNull);
                    target.ReleaseResource(oldV, channel);
                    target.AddRefResource(newV, channel);
                }
            }
        }

        target.PropertyChanged(RotationProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new RotateTransform3D();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            base.UpdateResource(channel, skipOnChannelCheck);

            // Read values of properties into local variables
            var vRotation = Rotation;

            // Obtain handles for properties that implement DUCE.IResource
            var hRotation = vRotation != null
                ? ((DUCE.IResource)vRotation).GetHandle(channel)
                : DUCE.ResourceHandle.Null;

            // Obtain handles for animated properties
            var hCenterXAnimations = GetAnimationResourceHandle(CenterXProperty, channel);
            var hCenterYAnimations = GetAnimationResourceHandle(CenterYProperty, channel);
            var hCenterZAnimations = GetAnimationResourceHandle(CenterZProperty, channel);

            // Pack & send command packet
            DUCE.MILCMD_ROTATETRANSFORM3D data;
            unsafe
            {
                data.Type = MILCMD.MilCmdRotateTransform3D;
                data.Handle = _duceResource.GetHandle(channel);
                if (hCenterXAnimations.IsNull) data.centerX = CenterX;
                data.hCenterXAnimations = hCenterXAnimations;
                if (hCenterYAnimations.IsNull) data.centerY = CenterY;
                data.hCenterYAnimations = hCenterYAnimations;
                if (hCenterZAnimations.IsNull) data.centerZ = CenterZ;
                data.hCenterZAnimations = hCenterZAnimations;
                data.hrotation = hRotation;

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_ROTATETRANSFORM3D));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_ROTATETRANSFORM3D))
        {
            var vRotation = Rotation;
            if (vRotation != null) ((DUCE.IResource)vRotation).AddRefOnChannel(channel);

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
            var vRotation = Rotation;
            if (vRotation != null) ((DUCE.IResource)vRotation).ReleaseOnChannel(channel);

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