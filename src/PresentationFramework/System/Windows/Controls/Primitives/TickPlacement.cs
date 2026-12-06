// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls.Primitives;

public enum TickPlacement
{
    None,
    TopLeft,
    BottomRight,
    Both

    // NOTE: if you add or remove any values in this enum, be sure to update Slider.IsValidTickPlacement()    
}