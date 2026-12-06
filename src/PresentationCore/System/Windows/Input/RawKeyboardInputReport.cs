// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;

namespace System.Windows.Input;

internal class RawKeyboardInputReport : InputReport
{
    public RawKeyboardInputReport(
        PresentationSource inputSource,
        InputMode mode,
        int timestamp,
        RawKeyboardActions actions,
        int scanCode,
        bool isExtendedKey,
        bool isSystemKey,
        int virtualKey,
        IntPtr extraInformation) : base(inputSource, InputType.Keyboard, mode, timestamp)
    {
        if (!IsValidRawKeyboardActions(actions))
            throw new InvalidEnumArgumentException("actions", (int)actions, typeof(RawKeyboardActions));

        Actions = actions;
        ScanCode = scanCode;
        IsExtendedKey = isExtendedKey;
        IsSystemKey = isSystemKey;
        VirtualKey = virtualKey;
        ExtraInformation = extraInformation;
    }

    public RawKeyboardActions Actions { get; }

    public int ScanCode { get; }

    public bool IsExtendedKey { get; }

    public bool IsSystemKey { get; }

    public int VirtualKey { get; }

    public IntPtr ExtraInformation { get; }

    // IsValid Method for RawKeyboardActions. Relies on the enum being flags.
    internal static bool IsValidRawKeyboardActions(RawKeyboardActions actions)
    {
        if (((RawKeyboardActions.AttributesChanged | RawKeyboardActions.Activate | RawKeyboardActions.Deactivate |
              RawKeyboardActions.KeyDown | RawKeyboardActions.KeyUp) & actions) == actions)
            if (!(((RawKeyboardActions.KeyUp | RawKeyboardActions.KeyDown) & actions) ==
                  (RawKeyboardActions.KeyUp | RawKeyboardActions.KeyDown) ||
                  ((RawKeyboardActions.Deactivate & actions) == actions && RawKeyboardActions.Deactivate != actions)))
                return true;

        return false;
    }
}