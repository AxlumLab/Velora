// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Automation Identifiers for GridItem Pattern

using MS.Internal.Automation;

namespace System.Windows.Automation;

#if INTERNAL_COMPILE
internal static class GridItemPatternIdentifiers
#else
public static class GridItemPatternIdentifiers
#endif
{
    public static readonly AutomationPattern Pattern =
        AutomationPattern.Register(AutomationIdentifierConstants.Patterns.GridItem,
            "GridItemPatternIdentifiers.Pattern");

    public static readonly AutomationProperty RowProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.GridItemRow,
            "GridItemPatternIdentifiers.RowProperty");

    public static readonly AutomationProperty ColumnProperty = AutomationProperty.Register(
        AutomationIdentifierConstants.Properties.GridItemColumn, "GridItemPatternIdentifiers.ColumnProperty");

    public static readonly AutomationProperty RowSpanProperty = AutomationProperty.Register(
        AutomationIdentifierConstants.Properties.GridItemRowSpan, "GridItemPatternIdentifiers.RowSpanProperty");

    public static readonly AutomationProperty ColumnSpanProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.GridItemColumnSpan,
            "GridItemPatternIdentifiers.ColumnSpanProperty");

    public static readonly AutomationProperty ContainingGridProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.GridItemContainingGrid,
            "GridItemPatternIdentifiers.ContainingGridProperty");
}