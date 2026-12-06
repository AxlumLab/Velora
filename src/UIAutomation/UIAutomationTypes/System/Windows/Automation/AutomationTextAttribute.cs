// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Identifier for Automation Text Attributes


using MS.Internal.Automation;

namespace System.Windows.Automation;

#if INTERNAL_COMPILE
internal class AutomationTextAttribute: AutomationIdentifier
#else
public class AutomationTextAttribute : AutomationIdentifier
#endif
{
    internal AutomationTextAttribute(int id, string programmaticName)
        : base(UiaCoreTypesApi.AutomationIdType.TextAttribute, id, programmaticName)
    {
    }

    internal static AutomationTextAttribute Register(AutomationIdentifierConstants.TextAttributes id,
        string programmaticName)
    {
        return (AutomationTextAttribute)Register(UiaCoreTypesApi.AutomationIdType.TextAttribute, (int)id,
            programmaticName);
    }

    public static AutomationTextAttribute LookupById(int id)
    {
        return (AutomationTextAttribute)LookupById(UiaCoreTypesApi.AutomationIdType.TextAttribute, id);
    }
}