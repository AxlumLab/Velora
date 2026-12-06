// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

[Flags]
internal enum RawStylusActions
{
    None = 0x000,

    Activate = 0x001,

    Deactivate = 0x002,

    Down = 0x004,

    Up = 0x008,

    Move = 0x010,

    InAirMove = 0x020,

    InRange = 0x040,

    OutOfRange = 0x080,

    SystemGesture = 0x100
}

internal static class RawStylusActionsHelper
{
    private const RawStylusActions MaxActions =
        RawStylusActions.None |
        RawStylusActions.Activate |
        RawStylusActions.Deactivate |
        RawStylusActions.Down |
        RawStylusActions.Up |
        RawStylusActions.Move |
        RawStylusActions.InAirMove |
        RawStylusActions.InRange |
        RawStylusActions.OutOfRange |
        RawStylusActions.SystemGesture;

    internal static bool IsValid(RawStylusActions action)
    {
        if (action is < RawStylusActions.None or > MaxActions) return false;
        return true;
    }
}