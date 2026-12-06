// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Automation Identifiers for SynchronizedInput Pattern

using System.Runtime.InteropServices;
using MS.Internal.Automation;

namespace System.Windows.Automation;

[ComVisible(true)]
[Guid("fdc8f176-aed2-477a-8c89-5604c66f278d")]
#if NO_INTERNAL_COMPILE_BUG1080665
internal  enum SynchronizedInputType
#else
public enum SynchronizedInputType
#endif
{
    KeyUp = 0x01,
    KeyDown = 0x02,
    MouseLeftButtonUp = 0x04,
    MouseLeftButtonDown = 0x08,
    MouseRightButtonUp = 0x10,
    MouseRightButtonDown = 0x20
}

#if INTERNAL_COMPILE
internal static class SynchronizedInputPatternIdentifiers
#else
public static class SynchronizedInputPatternIdentifiers
#endif
{
    public static readonly AutomationPattern Pattern = AutomationPattern.Register(
        AutomationIdentifierConstants.Patterns.SynchronizedInput, "SynchronizedInputPatternIdentifiers.Pattern");


    public static readonly AutomationEvent InputReachedTargetEvent =
        AutomationEvent.Register(AutomationIdentifierConstants.Events.InputReachedTarget,
            "SynchronizedInputPatternIdentifiers.InputReachedTargetEvent");

    public static readonly AutomationEvent InputReachedOtherElementEvent =
        AutomationEvent.Register(AutomationIdentifierConstants.Events.InputReachedOtherElement,
            "SynchronizedInputPatternIdentifiers.InputReachedOtherElementEvent");

    public static readonly AutomationEvent InputDiscardedEvent = AutomationEvent.Register(
        AutomationIdentifierConstants.Events.InputDiscarded, "SynchronizedInputPatternIdentifiers.InputDiscardedEvent");
}