// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Automation Identifiers for ExpandCollapse Pattern

using System.Runtime.InteropServices;
using MS.Internal.Automation;

namespace System.Windows.Automation;

[ComVisible(true)]
[Guid("76d12d7e-b227-4417-9ce2-42642ffa896a")]
#if NO_INTERNAL_COMPILE_BUG1080665
internal enum ExpandCollapseState
#else
public enum ExpandCollapseState
#endif
{
    Collapsed,
    Expanded,
    PartiallyExpanded,
    LeafNode
}


#if INTERNAL_COMPILE
internal static class ExpandCollapsePatternIdentifiers
#else
public static class ExpandCollapsePatternIdentifiers
#endif
{
    public static readonly AutomationPattern Pattern = AutomationPattern.Register(
        AutomationIdentifierConstants.Patterns.ExpandCollapse, "ExpandCollapsePatternIdentifiers.Pattern");

    public static readonly AutomationProperty ExpandCollapseStateProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.ExpandCollapseExpandCollapseState,
            "ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty");
}