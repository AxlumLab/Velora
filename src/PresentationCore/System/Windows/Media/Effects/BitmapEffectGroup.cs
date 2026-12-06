// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

using System.Runtime.InteropServices;
using System.Windows.Markup;
using MS.Internal.Media;

namespace System.Windows.Media.Effects;

[ContentProperty("Children")]
public sealed partial class BitmapEffectGroup : BitmapEffect
{
    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    protected override void UpdateUnmanagedPropertyState(SafeHandle unmanagedEffect)
    {
    }

    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    protected override SafeHandle CreateUnmanagedEffect()
    {
        return null;
    }
}