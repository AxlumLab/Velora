// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls.Primitives;

public class DragCompletedEventArgs : RoutedEventArgs
{
    public DragCompletedEventArgs(double horizontalChange, double verticalChange, bool canceled)
    {
        HorizontalChange = horizontalChange;
        VerticalChange = verticalChange;
        Canceled = canceled;
        RoutedEvent = Thumb.DragCompletedEvent;
    }

    public double HorizontalChange { get; }

    public double VerticalChange { get; }

    public bool Canceled { get; }

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (DragCompletedEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

public delegate void DragCompletedEventHandler(object sender, DragCompletedEventArgs e);