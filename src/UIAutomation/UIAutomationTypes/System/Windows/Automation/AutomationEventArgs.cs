// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Pattern or custom event args class

namespace System.Windows.Automation;

#if INTERNAL_COMPILE
internal delegate void AutomationEventHandler( object sender, AutomationEventArgs e );
#else
public delegate void AutomationEventHandler(object sender, AutomationEventArgs e);
#endif

#if INTERNAL_COMPILE
internal class AutomationEventArgs: EventArgs
#else
public class AutomationEventArgs : EventArgs
#endif
{
    public AutomationEventArgs(AutomationEvent eventId)
    {
        EventId = eventId;
    }


    public AutomationEvent EventId { get; }
}