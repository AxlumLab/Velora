// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Identifier for Automation Patterns


using MS.Internal.Automation;

namespace System.Windows.Automation;

#if INTERNAL_COMPILE
internal class AutomationPattern: AutomationIdentifier
#else
public class AutomationPattern : AutomationIdentifier
#endif
{
    internal AutomationPattern(int id, string programmaticName)
        : base(UiaCoreTypesApi.AutomationIdType.Pattern, id, programmaticName)
    {
    }

    internal static AutomationPattern Register(AutomationIdentifierConstants.Patterns id, string programmaticName)
    {
        return (AutomationPattern)Register(UiaCoreTypesApi.AutomationIdType.Pattern, (int)id, programmaticName);
    }

    public static AutomationPattern LookupById(int id)
    {
        return (AutomationPattern)LookupById(UiaCoreTypesApi.AutomationIdType.Pattern, id);
    }
}