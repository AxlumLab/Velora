// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

using System.Runtime.InteropServices;
using MS.Internal.Media;

namespace System.Windows.Media.Effects;

public sealed partial class OuterGlowBitmapEffect : BitmapEffect
{
    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    protected override SafeHandle CreateUnmanagedEffect()
    {
        return null;
    }

    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    protected override void UpdateUnmanagedPropertyState(SafeHandle unmanagedEffect)
    {
    }
}