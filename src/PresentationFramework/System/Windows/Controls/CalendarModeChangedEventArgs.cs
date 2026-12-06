// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


namespace System.Windows.Controls;

public class CalendarModeChangedEventArgs : RoutedEventArgs
{
    public CalendarModeChangedEventArgs(CalendarMode oldMode, CalendarMode newMode)
    {
        OldMode = oldMode;
        NewMode = newMode;
    }

    public CalendarMode NewMode { get; private set; }

    public CalendarMode OldMode { get; private set; }
}