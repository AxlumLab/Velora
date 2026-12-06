// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows;

public class RequestBringIntoViewEventArgs : RoutedEventArgs
{
    internal RequestBringIntoViewEventArgs(DependencyObject target, Rect targetRect)
    {
        TargetObject = target;
        TargetRect = targetRect;
    }

    public DependencyObject TargetObject { get; }

    public Rect TargetRect { get; }

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (RequestBringIntoViewEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}