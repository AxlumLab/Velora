// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Delegate and args for the ItemsChanged event.
//
// Specs:       Data Styling.mht
//

using System.Collections.Specialized;

namespace System.Windows.Controls.Primitives;

public class ItemsChangedEventArgs : EventArgs
{
    internal ItemsChangedEventArgs(NotifyCollectionChangedAction action,
        GeneratorPosition position,
        GeneratorPosition oldPosition,
        int itemCount,
        int itemUICount)
    {
        Action = action;
        Position = position;
        OldPosition = oldPosition;
        ItemCount = itemCount;
        ItemUICount = itemUICount;
    }

    internal ItemsChangedEventArgs(NotifyCollectionChangedAction action,
        GeneratorPosition position,
        int itemCount,
        int itemUICount) : this(action, position, new GeneratorPosition(-1, 0), itemCount, itemUICount)

    {
    }


    public NotifyCollectionChangedAction Action { get; }

    public GeneratorPosition Position { get; }

    public GeneratorPosition OldPosition { get; }

    public int ItemCount { get; }

    public int ItemUICount { get; }
}

public delegate void ItemsChangedEventHandler(object sender, ItemsChangedEventArgs e);