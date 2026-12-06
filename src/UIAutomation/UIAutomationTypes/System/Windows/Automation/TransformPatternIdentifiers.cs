// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Automation Identifiers for Transform Pattern

using MS.Internal.Automation;

namespace System.Windows.Automation;


#if INTERNAL_COMPILE
internal static class TransformPatternIdentifiers
#else
public static class TransformPatternIdentifiers
#endif
{
    public static readonly AutomationPattern Pattern =
        AutomationPattern.Register(AutomationIdentifierConstants.Patterns.Transform,
            "TransformPatternIdentifiers.Pattern");

    public static readonly AutomationProperty CanMoveProperty = AutomationProperty.Register(
        AutomationIdentifierConstants.Properties.TransformCanMove, "TransformPatternIdentifiers.CanMoveProperty");

    public static readonly AutomationProperty CanResizeProperty = AutomationProperty.Register(
        AutomationIdentifierConstants.Properties.TransformCanResize, "TransformPatternIdentifiers.CanResizeProperty");

    public static readonly AutomationProperty CanRotateProperty = AutomationProperty.Register(
        AutomationIdentifierConstants.Properties.TransformCanRotate, "TransformPatternIdentifiers.CanRotateProperty");
}