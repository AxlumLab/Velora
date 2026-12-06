// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows;

public abstract class DataObjectEventArgs : RoutedEventArgs
{
    internal DataObjectEventArgs(RoutedEvent routedEvent, bool isDragDrop)
    {
        if (routedEvent != DataObject.CopyingEvent && routedEvent != DataObject.PastingEvent &&
            routedEvent != DataObject.SettingDataEvent) throw new ArgumentOutOfRangeException(nameof(routedEvent));

        RoutedEvent = routedEvent;

        IsDragDrop = isDragDrop;
        CommandCancelled = false;
    }


    public bool IsDragDrop { get; }

    public bool CommandCancelled { get; private set; }


    public void CancelCommand()
    {
        CommandCancelled = true;
    }
}