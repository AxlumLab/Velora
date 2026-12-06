// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls;

public class CalendarDateChangedEventArgs : RoutedEventArgs
{
    internal CalendarDateChangedEventArgs(DateTime? removedDate, DateTime? addedDate)
    {
        RemovedDate = removedDate;
        AddedDate = addedDate;
    }

    public DateTime? AddedDate { get; private set; }

    public DateTime? RemovedDate { get; private set; }
}