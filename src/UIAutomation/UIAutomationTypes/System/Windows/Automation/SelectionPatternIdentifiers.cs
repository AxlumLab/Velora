// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Automation Identifiers for Selection Pattern

using MS.Internal.Automation;

namespace System.Windows.Automation;

#if INTERNAL_COMPILE
internal static class SelectionPatternIdentifiers
#else
public static class SelectionPatternIdentifiers
#endif
{
    public static readonly AutomationPattern Pattern =
        AutomationPattern.Register(AutomationIdentifierConstants.Patterns.Selection,
            "SelectionPatternIdentifiers.Pattern");

    public static readonly AutomationProperty SelectionProperty = AutomationProperty.Register(
        AutomationIdentifierConstants.Properties.SelectionSelection, "SelectionPatternIdentifiers.SelectionProperty");

    public static readonly AutomationProperty CanSelectMultipleProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.SelectionCanSelectMultiple,
            "SelectionPatternIdentifiers.CanSelectMultipleProperty");

    public static readonly AutomationProperty IsSelectionRequiredProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.SelectionIsSelectionRequired,
            "SelectionPatternIdentifiers.IsSelectionRequiredProperty");

    public static readonly AutomationEvent InvalidatedEvent = AutomationEvent.Register(
        AutomationIdentifierConstants.Events.Selection_Invalidated, "SelectionPatternIdentifiers.InvalidatedEvent");
}