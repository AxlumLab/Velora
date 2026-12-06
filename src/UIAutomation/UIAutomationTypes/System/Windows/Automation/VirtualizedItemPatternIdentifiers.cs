// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Automation Identifiers for VirtualizedItem Pattern

using MS.Internal.Automation;

namespace System.Windows.Automation;

#if INTERNAL_COMPILE
internal static class VirtualizedItemPatternIdentifiers
#else
public static class VirtualizedItemPatternIdentifiers
#endif
{
    public static readonly AutomationPattern Pattern = AutomationPattern.Register(
        AutomationIdentifierConstants.Patterns.VirtualizedItem, "VirtualizedItemPatternIdentifiers.Pattern");
}