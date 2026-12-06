// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows;

public sealed class SourceChangedEventArgs : RoutedEventArgs
{
    public SourceChangedEventArgs(PresentationSource oldSource,
        PresentationSource newSource)
        : this(oldSource, newSource, null, null)
    {
    }

    public SourceChangedEventArgs(PresentationSource oldSource,
        PresentationSource newSource,
        IInputElement element,
        IInputElement oldParent)
    {
        OldSource = oldSource;
        NewSource = newSource;
        Element = element;
        OldParent = oldParent;
    }

    public PresentationSource OldSource { get; }

    public PresentationSource NewSource { get; }

    public IInputElement Element { get; }

    public IInputElement OldParent { get; }

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (SourceChangedEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}