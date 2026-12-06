// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows;

public sealed class QueryContinueDragEventArgs : RoutedEventArgs
{
    private DragAction _action;


    internal QueryContinueDragEventArgs(bool escapePressed, DragDropKeyStates dragDropKeyStates)
    {
        if (!DragDrop.IsValidDragDropKeyStates(dragDropKeyStates)) Debug.Fail("Invalid dragDropKeyStates");

        EscapePressed = escapePressed;
        KeyStates = dragDropKeyStates;
    }


    public bool EscapePressed { get; }

    public DragDropKeyStates KeyStates { get; }

    public DragAction Action
    {
        get => _action;

        set
        {
            if (!DragDrop.IsValidDragAction(value))
                throw new ArgumentException(SR.Format(SR.DragDrop_DragActionInvalid, "value"));

            _action = value;
        }
    }


    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (QueryContinueDragEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}