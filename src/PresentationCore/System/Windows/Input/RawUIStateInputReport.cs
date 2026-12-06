// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;

namespace System.Windows.Input;

internal class RawUIStateInputReport : InputReport
{
    public RawUIStateInputReport(
        PresentationSource inputSource,
        InputMode mode,
        int timestamp,
        RawUIStateActions action,
        RawUIStateTargets targets) : base(inputSource, InputType.Keyboard, mode, timestamp)
    {
        if (!IsValidRawUIStateAction(action))
            throw new InvalidEnumArgumentException("action", (int)action, typeof(RawUIStateActions));
        if (!IsValidRawUIStateTargets(targets))
            throw new InvalidEnumArgumentException("targets", (int)targets, typeof(RawUIStateTargets));

        Action = action;
        Targets = targets;
    }

    public RawUIStateActions Action { get; }

    public RawUIStateTargets Targets { get; }

    // IsValid Method for RawUIStateActions.
    internal static bool IsValidRawUIStateAction(RawUIStateActions action)
    {
        return action is RawUIStateActions.Set or
            RawUIStateActions.Clear or
            RawUIStateActions.Initialize;
    }

    // IsValid Method for RawUIStateTargets. Relies on the enum being [Flags].
    internal static bool IsValidRawUIStateTargets(RawUIStateTargets targets)
    {
        return (targets & (RawUIStateTargets.HideFocus |
                           RawUIStateTargets.HideAccelerators |
                           RawUIStateTargets.Active))
               == targets;
    }
}