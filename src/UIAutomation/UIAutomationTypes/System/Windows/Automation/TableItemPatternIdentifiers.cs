// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Automation Identifiers for TableItem Pattern


using MS.Internal.Automation;

namespace System.Windows.Automation;

#if INTERNAL_COMPILE
internal static class TableItemPatternIdentifiers
#else
public static class TableItemPatternIdentifiers
#endif
{
    public static readonly AutomationPattern Pattern =
        AutomationPattern.Register(AutomationIdentifierConstants.Patterns.TableItem,
            "TableItemPatternIdentifiers.Pattern");

    public static readonly AutomationProperty RowHeaderItemsProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.TableItemRowHeaderItems,
            "TableItemPatternIdentifiers.RowHeaderItemsProperty");

    public static readonly AutomationProperty ColumnHeaderItemsProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.TableItemColumnHeaderItems,
            "TableItemPatternIdentifiers.ColumnHeaderItemsProperty");
}