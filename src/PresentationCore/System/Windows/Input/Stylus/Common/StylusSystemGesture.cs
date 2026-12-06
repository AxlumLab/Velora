// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

public enum SystemGesture
{
    None = 0x00,
    Tap = 0x10,
    RightTap = 0x12,
    Drag = 0x13,
    RightDrag = 0x14,
    HoldEnter = 0x15,
    HoldLeave = 0x16,
    HoverEnter = 0x17,
    HoverLeave = 0x18,
    Flick = 0x1F,

    //
    // The following are Multi-Touch Static Gestures that are being implemented by WPF and not Wisptis.
    //

    TwoFingerTap = 0x1100
}