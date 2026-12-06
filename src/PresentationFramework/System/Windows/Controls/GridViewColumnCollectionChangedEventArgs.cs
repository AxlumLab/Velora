// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections.ObjectModel;
using System.Collections.Specialized;
// NotifyCollectionChangedEventArgs

// Collection, ReadOnlyCollection

namespace System.Windows.Controls;

internal class GridViewColumnCollectionChangedEventArgs : NotifyCollectionChangedEventArgs
{
    internal GridViewColumnCollectionChangedEventArgs(GridViewColumn column, string propertyName)
        : base(NotifyCollectionChangedAction
            .Reset) // NotifyCollectionChangedEventArgs doesn't have 0 parameter constructor, so pass in an arbitrary parameter.
    {
        Column = column;
        PropertyName = propertyName;
    }

    internal GridViewColumnCollectionChangedEventArgs(NotifyCollectionChangedAction action,
        GridViewColumn[] clearedColumns)
        : base(action)
    {
        ClearedColumns = Array.AsReadOnly(clearedColumns);
    }

    internal GridViewColumnCollectionChangedEventArgs(NotifyCollectionChangedAction action, GridViewColumn changedItem,
        int index, int actualIndex)
        : base(action, changedItem, index)
    {
        Debug.Assert(action is NotifyCollectionChangedAction.Add or NotifyCollectionChangedAction.Remove,
            "This constructor only supports Add/Remove action.");
        Debug.Assert(changedItem != null, "changedItem can't be null");
        Debug.Assert(index >= 0, "index must >= 0");
        Debug.Assert(actualIndex >= 0, "actualIndex must >= 0");

        ActualIndex = actualIndex;
    }

    internal GridViewColumnCollectionChangedEventArgs(NotifyCollectionChangedAction action, GridViewColumn newItem,
        GridViewColumn oldItem, int index, int actualIndex)
        : base(action, newItem, oldItem, index)
    {
        Debug.Assert(newItem != null, "newItem can't be null");
        Debug.Assert(oldItem != null, "oldItem can't be null");
        Debug.Assert(index >= 0, "index must >= 0");
        Debug.Assert(actualIndex >= 0, "actualIndex must >= 0");

        ActualIndex = actualIndex;
    }

    internal GridViewColumnCollectionChangedEventArgs(NotifyCollectionChangedAction action, GridViewColumn changedItem,
        int index, int oldIndex, int actualIndex)
        : base(action, changedItem, index, oldIndex)
    {
        Debug.Assert(changedItem != null, "changedItem can't be null");
        Debug.Assert(index >= 0, "index must >= 0");
        Debug.Assert(oldIndex >= 0, "oldIndex must >= 0");
        Debug.Assert(actualIndex >= 0, "actualIndex must >= 0");

        ActualIndex = actualIndex;
    }

    internal int ActualIndex { get; } = -1;

    internal ReadOnlyCollection<GridViewColumn> ClearedColumns { get; }


    // The following two properties are used to store information of GridViewColumns.PropertyChanged event.
    //
    // GridViewColumnCollection hookup GridViewColumns.PropertyChanged event. When GridViewColumns.PropertyChanged
    // event is raised, GridViewColumnCollection will raised CollectionChanged event with GridViewColumnCollectionChangedEventArgs.
    // In the event arg the following two properties will be set, so GridViewRowPresenter will be informed.
    //
    // GridViewRowPresenter needn't hookup PropertyChanged event of each column, which cost a lot of time in scroll operation.

    internal GridViewColumn Column { get; }

    internal string PropertyName { get; }
}