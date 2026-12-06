// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls.Primitives;

[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public enum PlacementMode
{
    Absolute,

    Relative,

    Bottom,

    Center,

    Right,

    AbsolutePoint,

    RelativePoint,

    Mouse,

    MousePoint,

    Left,

    Top,

    Custom

    // NOTE: if you add or remove any values in this enum, be sure to update Popup.IsValidPlacementMode()    
}