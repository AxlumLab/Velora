// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: TextChanged event argument.
//

using System.Collections.ObjectModel;
using System.ComponentModel;

namespace System.Windows.Controls;

public enum UndoAction
{
    None = 0,

    Merge = 1,

    Undo = 2,

    Redo = 3,

    Clear = 4,

    Create = 5
}

public delegate void TextChangedEventHandler(object sender, TextChangedEventArgs e);

public class TextChangedEventArgs : RoutedEventArgs
{
    public TextChangedEventArgs(RoutedEvent id, UndoAction action, ICollection<TextChange> changes)
    {
        ArgumentNullException.ThrowIfNull(id);

        if (action is < UndoAction.None or > UndoAction.Create)
            throw new InvalidEnumArgumentException("action", (int)action, typeof(UndoAction));

        RoutedEvent = id;
        UndoAction = action;
        Changes = changes;
    }

    public TextChangedEventArgs(RoutedEvent id, UndoAction action)
        : this(id, action, ReadOnlyCollection<TextChange>.Empty)
    {
    }

    public UndoAction UndoAction { get; }

    public ICollection<TextChange> Changes { get; }

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        TextChangedEventHandler handler;

        handler = (TextChangedEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}