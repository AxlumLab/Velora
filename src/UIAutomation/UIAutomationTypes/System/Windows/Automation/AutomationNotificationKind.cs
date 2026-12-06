// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Automation;

public enum AutomationNotificationKind
{
    ItemAdded = 0,

    ItemRemoved = 1,

    ActionCompleted = 2,

    ActionAborted = 3,

    Other = 4
}