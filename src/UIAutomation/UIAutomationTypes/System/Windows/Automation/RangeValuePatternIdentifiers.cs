// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Automation Identifiers for RangeValue Pattern

using MS.Internal.Automation;

namespace System.Windows.Automation;


#if INTERNAL_COMPILE
internal static class RangeValuePatternIdentifiers
#else
public static class RangeValuePatternIdentifiers
#endif
{
    public static readonly AutomationPattern Pattern =
        AutomationPattern.Register(AutomationIdentifierConstants.Patterns.RangeValue,
            "RangeValuePatternIdentifiers.Pattern");

    public static readonly AutomationProperty ValueProperty = AutomationProperty.Register(
        AutomationIdentifierConstants.Properties.RangeValueValue, "RangeValuePatternIdentifiers.ValueProperty");

    public static readonly AutomationProperty IsReadOnlyProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.RangeValueIsReadOnly,
            "RangeValuePatternIdentifiers.IsReadOnlyProperty");

    public static readonly AutomationProperty MinimumProperty = AutomationProperty.Register(
        AutomationIdentifierConstants.Properties.RangeValueMinimum, "RangeValuePatternIdentifiers.MinimumProperty");

    public static readonly AutomationProperty MaximumProperty = AutomationProperty.Register(
        AutomationIdentifierConstants.Properties.RangeValueMaximum, "RangeValuePatternIdentifiers.MaximumProperty");

    public static readonly AutomationProperty LargeChangeProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.RangeValueLargeChange,
            "RangeValuePatternIdentifiers.LargeChangeProperty");

    public static readonly AutomationProperty SmallChangeProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.RangeValueSmallChange,
            "RangeValuePatternIdentifiers.SmallChangeProperty");
}