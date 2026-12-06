// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

[Flags]
internal enum RawUIStateTargets
{
    None = 0x0,

    HideFocus = 0x1, // == UISF_HIDEFOCUS

    HideAccelerators = 0x2, // == UISF_HIDEACCEL

    Active = 0x4 // == UISF_ACTIVE
}