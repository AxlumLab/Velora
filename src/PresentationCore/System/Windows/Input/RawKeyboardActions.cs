// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

[Flags]
internal enum RawKeyboardActions
{
    None = 0x0,

    AttributesChanged = 0x1,

    Activate = 0x2,

    Deactivate = 0x4,

    KeyDown = 0x8,

    KeyUp = 0x10

    // Change the IsValid helper in RawKeyboardInputReport.cs  when this enum changes.
}