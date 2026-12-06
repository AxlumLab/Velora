// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Automation Identifiers for SelectionItem Pattern

using MS.Internal.Automation;

namespace System.Windows.Automation;

#if INTERNAL_COMPILE
internal static class SelectionItemPatternIdentifiers
#else
public static class SelectionItemPatternIdentifiers
#endif
{
    public static readonly AutomationPattern Pattern =
        AutomationPattern.Register(AutomationIdentifierConstants.Patterns.SelectionItem,
            "SelectionItemPatternIdentifiers.Pattern");

    public static readonly AutomationProperty IsSelectedProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.SelectionItemIsSelected,
            "SelectionItemPatternIdentifiers.IsSelectedProperty");

    public static readonly AutomationProperty SelectionContainerProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.SelectionItemSelectionContainer,
            "SelectionItemPatternIdentifiers.SelectionContainerProperty");

    public static readonly AutomationEvent ElementAddedToSelectionEvent =
        AutomationEvent.Register(AutomationIdentifierConstants.Events.SelectionItem_ElementAddedToSelection,
            "SelectionItemPatternIdentifiers.ElementAddedToSelectionEvent");

    public static readonly AutomationEvent ElementRemovedFromSelectionEvent =
        AutomationEvent.Register(AutomationIdentifierConstants.Events.SelectionItem_ElementRemovedFromSelection,
            "SelectionItemPatternIdentifiers.ElementRemovedFromSelectionEvent");

    public static readonly AutomationEvent ElementSelectedEvent = AutomationEvent.Register(
        AutomationIdentifierConstants.Events.SelectionItem_ElementSelected,
        "SelectionItemPatternIdentifiers.ElementSelectedEvent");
}