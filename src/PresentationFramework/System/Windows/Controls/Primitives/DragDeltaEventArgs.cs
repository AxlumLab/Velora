// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls.Primitives;

public class DragDeltaEventArgs : RoutedEventArgs
{
    public DragDeltaEventArgs(double horizontalChange, double verticalChange)
    {
        HorizontalChange = horizontalChange;
        VerticalChange = verticalChange;
        RoutedEvent = Thumb.DragDeltaEvent;
    }

    public double HorizontalChange { get; }

    public double VerticalChange { get; }

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (DragDeltaEventHandler)genericHandler;

        handler(genericTarget, this);
    }
}

public delegate void DragDeltaEventHandler(object sender, DragDeltaEventArgs e);