// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: This file contains the implementation of a GradientStop.
//              The GradientStop class contains a color and an offset, and is
//              used by GradientBrush.
//
//

using System.Windows.Media.Animation;

namespace System.Windows.Media;

[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public sealed partial class GradientStop : Animatable
{
    public GradientStop()
    {
    }

    public GradientStop(Color color, double offset)
    {
        Color = color;
        Offset = offset;
    }
}