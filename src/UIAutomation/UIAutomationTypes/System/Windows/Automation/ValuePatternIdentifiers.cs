// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Automation Identifiers for Value Pattern

using MS.Internal.Automation;

namespace System.Windows.Automation;

#if INTERNAL_COMPILE
internal static class ValuePatternIdentifiers
#else
public static class ValuePatternIdentifiers
#endif
{
    public static readonly AutomationPattern Pattern =
        AutomationPattern.Register(AutomationIdentifierConstants.Patterns.Value, "ValuePatternIdentifiers.Pattern");

    public static readonly AutomationProperty ValueProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.ValueValue,
            "ValuePatternIdentifiers.ValueProperty");

    public static readonly AutomationProperty IsReadOnlyProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.ValueIsReadOnly,
            "ValuePatternIdentifiers.IsReadOnlyProperty");
}