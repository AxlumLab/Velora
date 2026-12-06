// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Automation Identifiers for Toggle Pattern

using System.Runtime.InteropServices;
using MS.Internal.Automation;

namespace System.Windows.Automation;

[ComVisible(true)]
[Guid("ad7db4af-7166-4478-a402-ad5b77eab2fa")]
#if NO_INTERNAL_COMPILE_BUG1080665
internal enum ToggleState
#else
public enum ToggleState
#endif
{
    Off,
    On,
    Indeterminate
}

#if INTERNAL_COMPILE
internal static class TogglePatternIdentifiers
#else
public static class TogglePatternIdentifiers
#endif
{
    public static readonly AutomationPattern Pattern =
        AutomationPattern.Register(AutomationIdentifierConstants.Patterns.Toggle, "TogglePatternIdentifiers.Pattern");

    public static readonly AutomationProperty ToggleStateProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.ToggleToggleState,
            "TogglePatternIdentifiers.ToggleStateProperty");
}