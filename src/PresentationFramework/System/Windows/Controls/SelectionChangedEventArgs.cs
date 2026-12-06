// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

public delegate void SelectionChangedEventHandler(
    object sender,
    SelectionChangedEventArgs e);

public class SelectionChangedEventArgs : RoutedEventArgs
{
    private readonly object[] _addedItems;
    private readonly object[] _removedItems;

    public SelectionChangedEventArgs(
        RoutedEvent id,
        IList removedItems,
        IList addedItems)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(removedItems);
        ArgumentNullException.ThrowIfNull(addedItems);

        RoutedEvent = id;

        _removedItems = new object[removedItems.Count];
        removedItems.CopyTo(_removedItems, 0);

        _addedItems = new object[addedItems.Count];
        addedItems.CopyTo(_addedItems, 0);
    }

    internal SelectionChangedEventArgs(List<ItemsControl.ItemInfo> unselectedInfos,
        List<ItemsControl.ItemInfo> selectedInfos)
    {
        RoutedEvent = Selector.SelectionChangedEvent;

        _removedItems = new object[unselectedInfos.Count];
        for (var i = 0; i < unselectedInfos.Count; ++i) _removedItems[i] = unselectedInfos[i].Item;

        _addedItems = new object[selectedInfos.Count];
        for (var i = 0; i < selectedInfos.Count; ++i) _addedItems[i] = selectedInfos[i].Item;

        RemovedInfos = unselectedInfos;
        AddedInfos = selectedInfos;
    }


    public IList RemovedItems => _removedItems;

    public IList AddedItems => _addedItems;


    internal List<ItemsControl.ItemInfo> RemovedInfos { get; }

    internal List<ItemsControl.ItemInfo> AddedInfos { get; }


    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (SelectionChangedEventHandler)genericHandler;

        handler(genericTarget, this);
    }
}