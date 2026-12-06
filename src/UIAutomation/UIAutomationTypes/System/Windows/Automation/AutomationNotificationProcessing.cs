// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Automation;

public enum AutomationNotificationProcessing
{
    ImportantAll = 0,

    ImportantMostRecent = 1,

    All = 2,

    MostRecent = 3,

    CurrentThenMostRecent = 4
}