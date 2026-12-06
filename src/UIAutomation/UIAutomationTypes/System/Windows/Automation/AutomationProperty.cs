// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Identifier for Automation Properties


using MS.Internal.Automation;

namespace System.Windows.Automation;

#if INTERNAL_COMPILE
internal class AutomationProperty: AutomationIdentifier
#else
public class AutomationProperty : AutomationIdentifier
#endif
{
    internal AutomationProperty(int id, string programmaticName)
        : base(UiaCoreTypesApi.AutomationIdType.Property, id, programmaticName)
    {
    }

    internal static AutomationProperty Register(AutomationIdentifierConstants.Properties id, string programmaticName)
    {
        return (AutomationProperty)Register(UiaCoreTypesApi.AutomationIdType.Property, (int)id, programmaticName);
    }


    public static AutomationProperty LookupById(int id)
    {
        return (AutomationProperty)LookupById(UiaCoreTypesApi.AutomationIdType.Property, id);
    }
}