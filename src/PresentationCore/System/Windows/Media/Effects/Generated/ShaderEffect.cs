// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Composition;

namespace System.Windows.Media.Effects;

public partial class ShaderEffect : Effect
{
    protected static readonly DependencyProperty PixelShaderProperty;


    internal DUCE.MultiChannelResource _duceResource;


    static ShaderEffect()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(ShaderEffect);
        PixelShaderProperty =
            RegisterProperty("PixelShader",
                typeof(PixelShader),
                typeofThis,
                null,
                PixelShaderPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    protected PixelShader PixelShader
    {
        get => (PixelShader)GetValue(PixelShaderProperty);
        set => SetValueInternal(PixelShaderProperty, value);
    }


    public new ShaderEffect Clone()
    {
        return (ShaderEffect)base.Clone();
    }

    public new ShaderEffect CloneCurrentValue()
    {
        return (ShaderEffect)base.CloneCurrentValue();
    }


    private static void PixelShaderPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (ShaderEffect)d;


        target.PixelShaderPropertyChangedHook(e);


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


        var oldV = (PixelShader)e.OldValue;
        var newV = (PixelShader)e.NewValue;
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

        target.PropertyChanged(PixelShaderProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        // ShaderEffect is an abstract type, so
        // explicitly create the invoking type via
        // Activator. 
        return (Freezable)Activator.CreateInstance(GetType());
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        ManualUpdateResource(channel, skipOnChannelCheck);
        base.UpdateResource(channel, skipOnChannelCheck);
    }

    private DUCE.ResourceHandle GeneratedAddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_SHADEREFFECT))
        {
            var vPixelShader = PixelShader;
            if (vPixelShader != null) ((DUCE.IResource)vPixelShader).AddRefOnChannel(channel);

            AddRefOnChannelAnimations(channel);


            UpdateResource(channel, true /* skip "on channel" check - we already know that we're on channel */);
        }

        return _duceResource.GetHandle(channel);
    }

    private void GeneratedReleaseOnChannelCore(DUCE.Channel channel)
    {
        Debug.Assert(_duceResource.IsOnChannel(channel));

        if (_duceResource.ReleaseOnChannel(channel))
        {
            var vPixelShader = PixelShader;
            if (vPixelShader != null) ((DUCE.IResource)vPixelShader).ReleaseOnChannel(channel);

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