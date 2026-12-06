// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Animation;
using System.Windows.Media.Composition;

namespace System.Windows.Media.Effects;

public sealed partial class PixelShader : Animatable, DUCE.IResource
{
    internal const ShaderRenderMode c_ShaderRenderMode = ShaderRenderMode.Auto;


    public static readonly DependencyProperty UriSourceProperty;
    public static readonly DependencyProperty ShaderRenderModeProperty;

    internal static Uri s_UriSource = null;


    internal DUCE.MultiChannelResource _duceResource;


    static PixelShader()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(PixelShader);
        UriSourceProperty =
            RegisterProperty("UriSource",
                typeof(Uri),
                typeofThis,
                null,
                UriSourcePropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        ShaderRenderModeProperty =
            RegisterProperty("ShaderRenderMode",
                typeof(ShaderRenderMode),
                typeofThis,
                ShaderRenderMode.Auto,
                ShaderRenderModePropertyChanged,
                ValidateEnums.IsShaderRenderModeValid,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public Uri UriSource
    {
        get => (Uri)GetValue(UriSourceProperty);
        set => SetValueInternal(UriSourceProperty, value);
    }

    public ShaderRenderMode ShaderRenderMode
    {
        get => (ShaderRenderMode)GetValue(ShaderRenderModeProperty);
        set => SetValueInternal(ShaderRenderModeProperty, value);
    }


    //
    //  This property finds the correct initial size for the _effectiveValues store on the
    //  current DependencyObject as a performance optimization
    //
    //  This includes:
    //    UriSource
    //
    internal override int EffectiveValuesInitialSize => 1;

    DUCE.ResourceHandle DUCE.IResource.AddRefOnChannel(DUCE.Channel channel)
    {
        using (CompositionEngineLock.Acquire())
        {
            if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_PIXELSHADER))
            {
                AddRefOnChannelAnimations(channel);


                UpdateResource(channel, true /* skip "on channel" check - we already know that we're on channel */);
            }

            return _duceResource.GetHandle(channel);
        }
    }

    void DUCE.IResource.ReleaseOnChannel(DUCE.Channel channel)
    {
        using (CompositionEngineLock.Acquire())
        {
            Debug.Assert(_duceResource.IsOnChannel(channel));

            if (_duceResource.ReleaseOnChannel(channel)) ReleaseOnChannelAnimations(channel);
        }
    }

    DUCE.ResourceHandle DUCE.IResource.GetHandle(DUCE.Channel channel)
    {
        DUCE.ResourceHandle h;
        // Reconsider the need for this lock when removing the MultiChannelResource.
        using (CompositionEngineLock.Acquire())
        {
            h = _duceResource.GetHandle(channel);
        }

        return h;
    }

    int DUCE.IResource.GetChannelCount()
    {
        // must already be in composition lock here
        return _duceResource.GetChannelCount();
    }

    DUCE.Channel DUCE.IResource.GetChannel(int index)
    {
        // in a lock already
        return _duceResource.GetChannel(index);
    }


    public new PixelShader Clone()
    {
        return (PixelShader)base.Clone();
    }

    public new PixelShader CloneCurrentValue()
    {
        return (PixelShader)base.CloneCurrentValue();
    }


    private static void UriSourcePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (PixelShader)d;


        target.UriSourcePropertyChangedHook(e);

        target.PropertyChanged(UriSourceProperty);
    }

    private static void ShaderRenderModePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (PixelShader)d;


        target.PropertyChanged(ShaderRenderModeProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new PixelShader();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        ManualUpdateResource(channel, skipOnChannelCheck);
        base.UpdateResource(channel, skipOnChannelCheck);
    }
}