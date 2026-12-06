// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls.Primitives;

public class DragStartedEventArgs : RoutedEventArgs
{
    public DragStartedEventArgs(double horizontalOffset, double verticalOffset)
    {
        HorizontalOffset = horizontalOffset;
        VerticalOffset = verticalOffset;
        RoutedEvent = Thumb.DragStartedEvent;
    }

    public double HorizontalOffset { get; }

    public double VerticalOffset { get; }

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (DragStartedEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

public delegate void DragStartedEventHandler(object sender, DragStartedEventArgs e);