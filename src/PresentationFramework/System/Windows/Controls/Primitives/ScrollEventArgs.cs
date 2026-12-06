// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls.Primitives;

public class ScrollEventArgs : RoutedEventArgs
{
    public ScrollEventArgs(ScrollEventType scrollEventType, double newValue)
    {
        ScrollEventType = scrollEventType;
        NewValue = newValue;
        RoutedEvent = ScrollBar.ScrollEvent;
    }

    public ScrollEventType ScrollEventType { get; }

    public double NewValue { get; }


    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (ScrollEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

public delegate void ScrollEventHandler(object sender, ScrollEventArgs e);