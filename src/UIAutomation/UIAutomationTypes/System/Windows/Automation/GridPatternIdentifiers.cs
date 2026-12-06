// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Automation Identifiers for Grid Pattern

using MS.Internal.Automation;

namespace System.Windows.Automation;

#if INTERNAL_COMPILE
internal static class GridPatternIdentifiers
#else
public static class GridPatternIdentifiers
#endif
{
    public static readonly AutomationPattern Pattern =
        AutomationPattern.Register(AutomationIdentifierConstants.Patterns.Grid, "GridPatternIdentifiers.Pattern");

    public static readonly AutomationProperty RowCountProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.GridRowCount,
            "GridPatternIdentifiers.RowCountProperty");

    public static readonly AutomationProperty ColumnCountProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.GridColumnCount,
            "GridPatternIdentifiers.ColumnCountProperty");
}