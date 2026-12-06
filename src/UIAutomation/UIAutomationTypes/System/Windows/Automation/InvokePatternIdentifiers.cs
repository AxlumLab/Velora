// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Automation Identifiers for Invoke Pattern

using MS.Internal.Automation;

namespace System.Windows.Automation;


#if INTERNAL_COMPILE
internal static class InvokePatternIdentifiers
#else
public static class InvokePatternIdentifiers
#endif
{
    public static readonly AutomationPattern Pattern =
        AutomationPattern.Register(AutomationIdentifierConstants.Patterns.Invoke, "InvokePatternIdentifiers.Pattern");

    public static readonly AutomationEvent InvokedEvent =
        AutomationEvent.Register(AutomationIdentifierConstants.Events.Invoke_Invoked,
            "InvokePatternIdentifiers.InvokedEvent");
}