// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: NotificationEventArgs event args class

namespace System.Windows.Automation;

#if INTERNAL_COMPILE
internal sealed class NotificationEventArgs  : AutomationEventArgs
#else
public sealed class NotificationEventArgs : AutomationEventArgs
#endif
{
    public NotificationEventArgs(AutomationNotificationKind notificationKind,
        AutomationNotificationProcessing notificationProcessing,
        string displayString,
        string activityId)
        : base(AutomationElementIdentifiers.NotificationEvent)
    {
        NotificationKind = notificationKind;
        NotificationProcessing = notificationProcessing;
        DisplayString = displayString;
        ActivityId = activityId;
    }


    public AutomationNotificationKind NotificationKind { get; private set; }

    public AutomationNotificationProcessing NotificationProcessing { get; private set; }

    public string DisplayString { get; private set; }

    public string ActivityId { get; private set; }
}