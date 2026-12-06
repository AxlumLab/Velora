// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Automation Identifiers for Scroll Pattern

using System.Runtime.InteropServices;
using MS.Internal.Automation;

namespace System.Windows.Automation;

[ComVisible(true)]
[Guid("bd52d3c7-f990-4c52-9ae3-5c377e9eb772")]
#if NO_INTERNAL_COMPILE_BUG1080665
internal enum ScrollAmount
#else
public enum ScrollAmount
#endif
{
    LargeDecrement,

    SmallDecrement,

    NoAmount,

    LargeIncrement,

    SmallIncrement
}


#if INTERNAL_COMPILE
internal static class ScrollPatternIdentifiers
#else
public static class ScrollPatternIdentifiers
#endif
{
    public const double NoScroll = -1.0;

    public static readonly AutomationPattern Pattern =
        AutomationPattern.Register(AutomationIdentifierConstants.Patterns.Scroll, "ScrollPatternIdentifiers.Pattern");

    public static readonly AutomationProperty HorizontalScrollPercentProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.ScrollHorizontalScrollPercent,
            "ScrollPatternIdentifiers.HorizontalScrollPercentProperty");

    public static readonly AutomationProperty HorizontalViewSizeProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.ScrollHorizontalViewSize,
            "ScrollPatternIdentifiers.HorizontalViewSizeProperty");

    public static readonly AutomationProperty VerticalScrollPercentProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.ScrollVerticalScrollPercent,
            "ScrollPatternIdentifiers.VerticalScrollPercentProperty");

    public static readonly AutomationProperty VerticalViewSizeProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.ScrollVerticalViewSize,
            "ScrollPatternIdentifiers.VerticalViewSizeProperty");

    public static readonly AutomationProperty HorizontallyScrollableProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.ScrollHorizontallyScrollable,
            "ScrollPatternIdentifiers.HorizontallyScrollableProperty");

    public static readonly AutomationProperty VerticallyScrollableProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.ScrollVerticallyScrollable,
            "ScrollPatternIdentifiers.VerticallyScrollableProperty");
}