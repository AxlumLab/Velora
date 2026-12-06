// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Automation Identifiers for MultipleView Pattern

using MS.Internal.Automation;

namespace System.Windows.Automation;


#if INTERNAL_COMPILE
internal static class MultipleViewPatternIdentifiers
#else
public static class MultipleViewPatternIdentifiers
#endif
{
    public static readonly AutomationPattern Pattern =
        AutomationPattern.Register(AutomationIdentifierConstants.Patterns.MultipleView,
            "MultipleViewPatternIdentifiers.Pattern");

    public static readonly AutomationProperty CurrentViewProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.MultipleViewCurrentView,
            "MultipleViewPatternIdentifiers.CurrentViewProperty");

    public static readonly AutomationProperty SupportedViewsProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.MultipleViewSupportedViews,
            "MultipleViewPatternIdentifiers.SupportedViewsProperty");
}