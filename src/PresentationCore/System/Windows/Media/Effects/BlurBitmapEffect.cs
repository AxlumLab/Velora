// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

using System.Runtime.InteropServices;
using MS.Internal.Media;

namespace System.Windows.Media.Effects;

public sealed partial class BlurBitmapEffect : BitmapEffect
{
    private BlurEffect _imageEffectEmulation;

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
        return Radius <= 100.0;
    }

    internal override Effect GetEmulatingEffect()
    {
        if (_imageEffectEmulation != null && _imageEffectEmulation.IsFrozen) return _imageEffectEmulation;

        _imageEffectEmulation ??= new BlurEffect();

        var radius = Radius;
        if (_imageEffectEmulation.Radius != radius) _imageEffectEmulation.Radius = radius;

        var kernelType = KernelType;
        if (_imageEffectEmulation.KernelType != kernelType) _imageEffectEmulation.KernelType = kernelType;

        _imageEffectEmulation.RenderingBias = RenderingBias.Performance;

        if (IsFrozen) _imageEffectEmulation.Freeze();

        return _imageEffectEmulation;
    }
}