// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Automation Identifiers for Window Pattern

using System.Runtime.InteropServices;
using MS.Internal.Automation;

namespace System.Windows.Automation;

// Disable warning for obsolete types.  These are scheduled to be removed in M8.2 so 
// only need the warning to come out for components outside of APT.
#pragma warning disable 0618

[ComVisible(true)]
[Guid("fdc8f176-aed2-477a-8c89-ea04cc5f278d")]
#if NO_INTERNAL_COMPILE_BUG1080665
internal enum WindowVisualState
#else
public enum WindowVisualState
#endif
{
    Normal,

    Maximized,

    Minimized
}

[ComVisible(true)]
[Guid("65101cc7-7904-408e-87a7-8c6dbd83a18b")]
#if NO_INTERNAL_COMPILE_BUG1080665
internal enum WindowInteractionState
#else
public enum WindowInteractionState
#endif
{
    Running,

    Closing,

    ReadyForUserInteraction,

    BlockedByModalWindow,

    NotResponding
}

#if INTERNAL_COMPILE
internal static class WindowPatternIdentifiers
#else
public static class WindowPatternIdentifiers
#endif
{
    public static readonly AutomationPattern Pattern =
        AutomationPattern.Register(AutomationIdentifierConstants.Patterns.Window, "WindowPatternIdentifiers.Pattern");

    public static readonly AutomationProperty CanMaximizeProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.WindowCanMaximize,
            "WindowPatternIdentifiers.CanMaximizeProperty");

    public static readonly AutomationProperty CanMinimizeProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.WindowCanMinimize,
            "WindowPatternIdentifiers.CanMinimizeProperty");

    public static readonly AutomationProperty IsModalProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.WindowIsModal,
            "WindowPatternIdentifiers.IsModalProperty");

    public static readonly AutomationProperty WindowVisualStateProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.WindowWindowVisualState,
            "WindowPatternIdentifiers.WindowVisualStateProperty");

    public static readonly AutomationProperty WindowInteractionStateProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.WindowWindowInteractionState,
            "WindowPatternIdentifiers.WindowInteractionStateProperty");

    public static readonly AutomationProperty IsTopmostProperty = AutomationProperty.Register(
        AutomationIdentifierConstants.Properties.WindowIsTopmost, "WindowPatternIdentifiers.IsTopmostProperty");

    public static readonly AutomationEvent WindowOpenedEvent = AutomationEvent.Register(
        AutomationIdentifierConstants.Events.Window_WindowOpened, "WindowPatternIdentifiers.WindowOpenedProperty");

    public static readonly AutomationEvent WindowClosedEvent = AutomationEvent.Register(
        AutomationIdentifierConstants.Events.Window_WindowClosed, "WindowPatternIdentifiers.WindowClosedProperty");
}