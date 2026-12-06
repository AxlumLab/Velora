// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//


using System.Runtime.InteropServices;
using MS.Internal.Media;

namespace System.Windows.Media.Effects;

public partial class DropShadowBitmapEffect
{
    private const double _MAX_EMULATED_BLUR_RADIUS = 25.0;

    private DropShadowEffect _imageEffectEmulation;

    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    protected override SafeHandle CreateUnmanagedEffect()
    {
        return null;
    }

    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    protected override void UpdateUnmanagedPropertyState(SafeHandle unmanagedEffect)
    {
    }

    internal override bool CanBeEmulatedUsingEffectPipeline()
    {
        return Noise == 0.0;
    }

    internal override Effect GetEmulatingEffect()
    {
        if (_imageEffectEmulation != null && _imageEffectEmulation.IsFrozen) return _imageEffectEmulation;

        _imageEffectEmulation ??= new DropShadowEffect();

        var color = Color;
        if (_imageEffectEmulation.Color != color) _imageEffectEmulation.Color = color;
        // The limits on ShadowDepth preserve existing behavior.
        // A scale transform can scale the shadow depth to exceed 50.0, 
        // and this behavior is also handled correctly in the unmanaged layer.
        var shadowDepth = ShadowDepth;
        if (_imageEffectEmulation.ShadowDepth != shadowDepth)
        {
            if (shadowDepth >= 50.0)
                _imageEffectEmulation.ShadowDepth = 50.0;
            else if (shadowDepth < 0.0)
                _imageEffectEmulation.ShadowDepth = 0.0;
            else
                _imageEffectEmulation.ShadowDepth = shadowDepth;
        }

        var direction = Direction;
        if (_imageEffectEmulation.Direction != direction) _imageEffectEmulation.Direction = direction;

        var opacity = Opacity;
        if (_imageEffectEmulation.Opacity != opacity)
        {
            if (opacity >= 1.0)
                _imageEffectEmulation.Opacity = 1.0;
            else if (opacity <= 0.0)
                _imageEffectEmulation.Opacity = 0.0;
            else
                _imageEffectEmulation.Opacity = opacity;
        }

        var softness = Softness;
        if (_imageEffectEmulation.BlurRadius / _MAX_EMULATED_BLUR_RADIUS != softness)
        {
            if (softness >= 1.0)
                _imageEffectEmulation.BlurRadius = _MAX_EMULATED_BLUR_RADIUS;
            else if (softness <= 0.0)
                _imageEffectEmulation.BlurRadius = 0.0;
            else
                _imageEffectEmulation.BlurRadius = _MAX_EMULATED_BLUR_RADIUS * softness;
        }

        _imageEffectEmulation.RenderingBias = RenderingBias.Performance;

        if (IsFrozen) _imageEffectEmulation.Freeze();

        return _imageEffectEmulation;
    }
}