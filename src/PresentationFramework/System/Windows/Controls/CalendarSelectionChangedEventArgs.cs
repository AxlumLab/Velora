// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;

namespace System.Windows.Controls;

internal class CalendarSelectionChangedEventArgs : SelectionChangedEventArgs
{
    public CalendarSelectionChangedEventArgs(RoutedEvent eventId, IList removedItems, IList addedItems) :
        base(eventId, removedItems, addedItems)
    {
    }

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        if (genericHandler is EventHandler<SelectionChangedEventArgs> handler)
            handler(genericTarget, this);
        else
            base.InvokeEventHandler(genericHandler, genericTarget);
    }
}