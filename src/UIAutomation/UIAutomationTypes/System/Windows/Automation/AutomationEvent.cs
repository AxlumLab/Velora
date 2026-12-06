// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Identifier for Automation Events

using MS.Internal.Automation;

namespace System.Windows.Automation;

#if INTERNAL_COMPILE
internal class AutomationEvent: AutomationIdentifier
#else
public class AutomationEvent : AutomationIdentifier
#endif
{
    internal AutomationEvent(int id, string programmaticName)
        : base(UiaCoreTypesApi.AutomationIdType.Event, id, programmaticName)
    {
    }

    internal static AutomationEvent Register(AutomationIdentifierConstants.Events id, string programmaticName)
    {
        return (AutomationEvent)Register(UiaCoreTypesApi.AutomationIdType.Event, (int)id, programmaticName);
    }

    public static AutomationEvent LookupById(int id)
    {
        return (AutomationEvent)LookupById(UiaCoreTypesApi.AutomationIdType.Event, id);
    }
}