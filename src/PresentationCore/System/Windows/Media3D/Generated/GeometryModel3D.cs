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

public sealed partial class GeometryModel3D : Model3D
{
    public static readonly DependencyProperty GeometryProperty;
    public static readonly DependencyProperty MaterialProperty;
    public static readonly DependencyProperty BackMaterialProperty;


    internal DUCE.MultiChannelResource _duceResource;


    static GeometryModel3D()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(GeometryModel3D);
        GeometryProperty =
            RegisterProperty("Geometry",
                typeof(Geometry3D),
                typeofThis,
                null,
                GeometryPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        MaterialProperty =
            RegisterProperty("Material",
                typeof(Material),
                typeofThis,
                null,
                MaterialPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        BackMaterialProperty =
            RegisterProperty("BackMaterial",
                typeof(Material),
                typeofThis,
                null,
                BackMaterialPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public Geometry3D Geometry
    {
        get => (Geometry3D)GetValue(GeometryProperty);
        set => SetValueInternal(GeometryProperty, value);
    }

    public Material Material
    {
        get => (Material)GetValue(MaterialProperty);
        set => SetValueInternal(MaterialProperty, value);
    }

    public Material BackMaterial
    {
        get => (Material)GetValue(BackMaterialProperty);
        set => SetValueInternal(BackMaterialProperty, value);
    }


    public new GeometryModel3D Clone()
    {
        return (GeometryModel3D)base.Clone();
    }

    public new GeometryModel3D CloneCurrentValue()
    {
        return (GeometryModel3D)base.CloneCurrentValue();
    }


    private static void GeometryPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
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


        var target = (GeometryModel3D)d;


        var oldV = (Geometry3D)e.OldValue;
        var newV = (Geometry3D)e.NewValue;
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

        target.PropertyChanged(GeometryProperty);
    }

    private static void MaterialPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (GeometryModel3D)d;


        target.MaterialPropertyChangedHook(e);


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


        var oldV = (Material)e.OldValue;
        var newV = (Material)e.NewValue;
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

        target.PropertyChanged(MaterialProperty);
    }

    private static void BackMaterialPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (GeometryModel3D)d;


        target.BackMaterialPropertyChangedHook(e);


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


        var oldV = (Material)e.OldValue;
        var newV = (Material)e.NewValue;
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

        target.PropertyChanged(BackMaterialProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new GeometryModel3D();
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
            var vGeometry = Geometry;
            var vMaterial = Material;
            var vBackMaterial = BackMaterial;

            // Obtain handles for properties that implement DUCE.IResource
            DUCE.ResourceHandle hTransform;
            if (vTransform == null ||
                ReferenceEquals(vTransform, Transform3D.Identity)
               )
                hTransform = DUCE.ResourceHandle.Null;
            else
                hTransform = ((DUCE.IResource)vTransform).GetHandle(channel);
            var hGeometry = vGeometry != null
                ? ((DUCE.IResource)vGeometry).GetHandle(channel)
                : DUCE.ResourceHandle.Null;
            var hMaterial = vMaterial != null
                ? ((DUCE.IResource)vMaterial).GetHandle(channel)
                : DUCE.ResourceHandle.Null;
            var hBackMaterial = vBackMaterial != null
                ? ((DUCE.IResource)vBackMaterial).GetHandle(channel)
                : DUCE.ResourceHandle.Null;

            // Pack & send command packet
            DUCE.MILCMD_GEOMETRYMODEL3D data;
            unsafe
            {
                data.Type = MILCMD.MilCmdGeometryModel3D;
                data.Handle = _duceResource.GetHandle(channel);
                data.htransform = hTransform;
                data.hgeometry = hGeometry;
                data.hmaterial = hMaterial;
                data.hbackMaterial = hBackMaterial;

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_GEOMETRYMODEL3D));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_GEOMETRYMODEL3D))
        {
            var vTransform = Transform;
            if (vTransform != null) ((DUCE.IResource)vTransform).AddRefOnChannel(channel);
            var vGeometry = Geometry;
            if (vGeometry != null) ((DUCE.IResource)vGeometry).AddRefOnChannel(channel);
            var vMaterial = Material;
            if (vMaterial != null) ((DUCE.IResource)vMaterial).AddRefOnChannel(channel);
            var vBackMaterial = BackMaterial;
            if (vBackMaterial != null) ((DUCE.IResource)vBackMaterial).AddRefOnChannel(channel);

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
            var vGeometry = Geometry;
            if (vGeometry != null) ((DUCE.IResource)vGeometry).ReleaseOnChannel(channel);
            var vMaterial = Material;
            if (vMaterial != null) ((DUCE.IResource)vMaterial).ReleaseOnChannel(channel);
            var vBackMaterial = BackMaterial;
            if (vBackMaterial != null) ((DUCE.IResource)vBackMaterial).ReleaseOnChannel(channel);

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