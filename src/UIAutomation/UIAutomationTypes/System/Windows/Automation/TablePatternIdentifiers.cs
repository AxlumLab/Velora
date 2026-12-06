// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Automation Identifiers for Table Pattern

using System.Runtime.InteropServices;
using MS.Internal.Automation;

namespace System.Windows.Automation;

[ComVisible(true)]
[Guid("15fdf2e2-9847-41cd-95dd-510612a025ea")]
#if NO_INTERNAL_COMPILE_BUG1080665
internal enum RowOrColumnMajor
#else
public enum RowOrColumnMajor
#endif
{
    RowMajor,
    ColumnMajor,
    Indeterminate
}

#if INTERNAL_COMPILE
internal static class TablePatternIdentifiers
#else
public static class TablePatternIdentifiers
#endif
{
    public static readonly AutomationPattern Pattern =
        AutomationPattern.Register(AutomationIdentifierConstants.Patterns.Table, "TablePatternIdentifiers.Pattern");

    public static readonly AutomationProperty RowHeadersProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.TableRowHeaders,
            "TablePatternIdentifiers.RowHeadersProperty");

    public static readonly AutomationProperty ColumnHeadersProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.TableColumnHeaders,
            "TablePatternIdentifiers.ColumnHeadersProperty");

    public static readonly AutomationProperty RowOrColumnMajorProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.TableRowOrColumnMajor,
            "TablePatternIdentifiers.RowOrColumnMajorProperty");
}