// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

public class KeyboardFocusChangedEventArgs : KeyboardEventArgs
{
    public KeyboardFocusChangedEventArgs(KeyboardDevice keyboard, int timestamp, IInputElement oldFocus,
        IInputElement newFocus) : base(keyboard, timestamp)
    {
        if (oldFocus != null && !InputElement.IsValid(oldFocus))
            throw new InvalidOperationException(SR.Format(SR.Invalid_IInputElement, oldFocus.GetType()));

        if (newFocus != null && !InputElement.IsValid(newFocus))
            throw new InvalidOperationException(SR.Format(SR.Invalid_IInputElement, newFocus.GetType()));

        OldFocus = oldFocus;
        NewFocus = newFocus;
    }

    public IInputElement OldFocus { get; }

    public IInputElement NewFocus { get; }

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (KeyboardFocusChangedEventHandler)genericHandler;

        handler(genericTarget, this);
    }
}