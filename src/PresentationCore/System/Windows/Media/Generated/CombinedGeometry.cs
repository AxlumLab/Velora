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

public sealed partial class CombinedGeometry : Geometry
{
    internal const GeometryCombineMode c_GeometryCombineMode = GeometryCombineMode.Union;


    public static readonly DependencyProperty GeometryCombineModeProperty;
    public static readonly DependencyProperty Geometry1Property;
    public static readonly DependencyProperty Geometry2Property;
    internal static Geometry s_Geometry1 = Empty;
    internal static Geometry s_Geometry2 = Empty;


    internal DUCE.MultiChannelResource _duceResource;


    static CombinedGeometry()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.
        Debug.Assert(s_Geometry1 == null || s_Geometry1.IsFrozen,
            "Detected context bound default value CombinedGeometry.s_Geometry1 (See OS Bug #947272).");


        Debug.Assert(s_Geometry2 == null || s_Geometry2.IsFrozen,
            "Detected context bound default value CombinedGeometry.s_Geometry2 (See OS Bug #947272).");


        // Initializations
        var typeofThis = typeof(CombinedGeometry);
        GeometryCombineModeProperty =
            RegisterProperty("GeometryCombineMode",
                typeof(GeometryCombineMode),
                typeofThis,
                GeometryCombineMode.Union,
                GeometryCombineModePropertyChanged,
                ValidateEnums.IsGeometryCombineModeValid,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        Geometry1Property =
            RegisterProperty("Geometry1",
                typeof(Geometry),
                typeofThis,
                Empty,
                Geometry1PropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        Geometry2Property =
            RegisterProperty("Geometry2",
                typeof(Geometry),
                typeofThis,
                Empty,
                Geometry2PropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public GeometryCombineMode GeometryCombineMode
    {
        get => (GeometryCombineMode)GetValue(GeometryCombineModeProperty);
        set => SetValueInternal(GeometryCombineModeProperty, value);
    }

    public Geometry Geometry1
    {
        get => (Geometry)GetValue(Geometry1Property);
        set => SetValueInternal(Geometry1Property, value);
    }

    public Geometry Geometry2
    {
        get => (Geometry)GetValue(Geometry2Property);
        set => SetValueInternal(Geometry2Property, value);
    }


    //
    //  This property finds the correct initial size for the _effectiveValues store on the
    //  current DependencyObject as a performance optimization
    //
    //  This includes:
    //    GeometryCombineMode
    //    Geometry1
    //    Geometry2
    //
    internal override int EffectiveValuesInitialSize => 3;


    public new CombinedGeometry Clone()
    {
        return (CombinedGeometry)base.Clone();
    }

    public new CombinedGeometry CloneCurrentValue()
    {
        return (CombinedGeometry)base.CloneCurrentValue();
    }


    private static void GeometryCombineModePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (CombinedGeometry)d;


        target.PropertyChanged(GeometryCombineModeProperty);
    }

    private static void Geometry1PropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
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


        var target = (CombinedGeometry)d;


        var oldV = (Geometry)e.OldValue;
        var newV = (Geometry)e.NewValue;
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

        target.PropertyChanged(Geometry1Property);
    }

    private static void Geometry2PropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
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


        var target = (CombinedGeometry)d;


        var oldV = (Geometry)e.OldValue;
        var newV = (Geometry)e.NewValue;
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

        target.PropertyChanged(Geometry2Property);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new CombinedGeometry();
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
            var vGeometry1 = Geometry1;
            var vGeometry2 = Geometry2;

            // Obtain handles for properties that implement DUCE.IResource
            DUCE.ResourceHandle hTransform;
            if (vTransform == null ||
                ReferenceEquals(vTransform, Transform.Identity)
               )
                hTransform = DUCE.ResourceHandle.Null;
            else
                hTransform = ((DUCE.IResource)vTransform).GetHandle(channel);
            var hGeometry1 = vGeometry1 != null
                ? ((DUCE.IResource)vGeometry1).GetHandle(channel)
                : DUCE.ResourceHandle.Null;
            var hGeometry2 = vGeometry2 != null
                ? ((DUCE.IResource)vGeometry2).GetHandle(channel)
                : DUCE.ResourceHandle.Null;

            // Pack & send command packet
            DUCE.MILCMD_COMBINEDGEOMETRY data;
            unsafe
            {
                data.Type = MILCMD.MilCmdCombinedGeometry;
                data.Handle = _duceResource.GetHandle(channel);
                data.hTransform = hTransform;
                data.GeometryCombineMode = GeometryCombineMode;
                data.hGeometry1 = hGeometry1;
                data.hGeometry2 = hGeometry2;

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_COMBINEDGEOMETRY));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_COMBINEDGEOMETRY))
        {
            var vTransform = Transform;
            if (vTransform != null) ((DUCE.IResource)vTransform).AddRefOnChannel(channel);
            var vGeometry1 = Geometry1;
            if (vGeometry1 != null) ((DUCE.IResource)vGeometry1).AddRefOnChannel(channel);
            var vGeometry2 = Geometry2;
            if (vGeometry2 != null) ((DUCE.IResource)vGeometry2).AddRefOnChannel(channel);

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
            var vGeometry1 = Geometry1;
            if (vGeometry1 != null) ((DUCE.IResource)vGeometry1).ReleaseOnChannel(channel);
            var vGeometry2 = Geometry2;
            if (vGeometry2 != null) ((DUCE.IResource)vGeometry2).ReleaseOnChannel(channel);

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