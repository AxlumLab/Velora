// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Manages a view of a collection of data items.
//
// See spec at http://avalon/connecteddata/Specs/CollectionView.mht

using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;

namespace System.ComponentModel;

public interface ICollectionView : IEnumerable, INotifyCollectionChanged
{
    CultureInfo Culture { get; set; }

    IEnumerable SourceCollection { get; }

    Predicate<object> Filter { get; set; }

    bool CanFilter { get; }

    SortDescriptionCollection SortDescriptions { get; }

    bool CanSort { get; }

    bool CanGroup { get; }

    ObservableCollection<GroupDescription> GroupDescriptions { get; }

    ReadOnlyObservableCollection<object> Groups { get; }

    bool IsEmpty { get; }

    // CurrentItem

    object CurrentItem { get; }

    int CurrentPosition { get; }

    bool IsCurrentAfterLast { get; }

    bool IsCurrentBeforeFirst { get; }

    bool Contains(object item);

    void Refresh();

    IDisposable DeferRefresh();

    bool MoveCurrentToFirst();

    bool MoveCurrentToLast();

    bool MoveCurrentToNext();

    bool MoveCurrentToPrevious();

    bool MoveCurrentTo(object item);

    bool MoveCurrentToPosition(int position);


    event CurrentChangingEventHandler CurrentChanging;

    event EventHandler CurrentChanged;
}