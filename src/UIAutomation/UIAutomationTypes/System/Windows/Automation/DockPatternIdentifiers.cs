// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Automation Identifiers for Dock Pattern

using System.Runtime.InteropServices;
using MS.Internal.Automation;

namespace System.Windows.Automation;

[ComVisible(true)]
[Guid("70d46e77-e3a8-449d-913c-e30eb2afecdb")]
#if NO_INTERNAL_COMPILE_BUG1080665
internal enum DockPosition
#else
public enum DockPosition
#endif
{
    Top,
    Left,
    Bottom,
    Right,
    Fill,
    None
}

#if INTERNAL_COMPILE
internal static class DockPatternIdentifiers
#else
public static class DockPatternIdentifiers
#endif
{
    public static readonly AutomationPattern Pattern =
        AutomationPattern.Register(AutomationIdentifierConstants.Patterns.Dock, "DockPatternIdentifiers.Pattern");

    public static readonly AutomationProperty DockPositionProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.DockDockPosition,
            "DockPatternIdentifiers.DockPositionProperty");
}