// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Collection view over an IEnumerable.
//

using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Data;
using System;
using SR = System.Windows.SR;

namespace MS.Internal.Data;

internal class EnumerableCollectionView : CollectionView, IItemProperties
{
    private readonly bool _pollForChanges;
    private readonly ObservableCollection<object> _snapshot;


    private readonly ListCollectionView _view;
    private int _ignoreEventsLevel;
    private IEnumerator _trackingEnumerator;
    private bool _warningHasBeenRaised;


    // Set up a ListCollectionView over the
    // snapshot.  We will delegate all CollectionView functionality
    // to this view.
    internal EnumerableCollectionView(IEnumerable source)
        : base(source, -1)
    {
        _snapshot = new ObservableCollection<object>();

        // if the source doesn't raise collection change events, try to
        // detect changes by polling the enumerator
        _pollForChanges = source is not INotifyCollectionChanged;

        LoadSnapshotCore(source);

        if (_snapshot.Count > 0)
            SetCurrent(_snapshot[0], 0, 1);
        else
            SetCurrent(null, -1, 0);

        _view = new ListCollectionView(_snapshot);

        var incc = _view as INotifyCollectionChanged;
        incc.CollectionChanged += _OnViewChanged;

        var ipc = _view as INotifyPropertyChanged;
        ipc.PropertyChanged += _OnPropertyChanged;

        _view.CurrentChanging += _OnCurrentChanging;
        _view.CurrentChanged += _OnCurrentChanged;
    }


    public override CultureInfo Culture
    {
        get => _view.Culture;
        set => _view.Culture = value;
    }

    public override Predicate<object> Filter
    {
        get => _view.Filter;
        set => _view.Filter = value;
    }

    public override bool CanFilter => _view.CanFilter;

    public override SortDescriptionCollection SortDescriptions => _view.SortDescriptions;

    public override bool CanSort => _view.CanSort;

    public override bool CanGroup => _view.CanGroup;

    public override ObservableCollection<GroupDescription> GroupDescriptions => _view.GroupDescriptions;

    public override ReadOnlyObservableCollection<object> Groups => _view.Groups;

    public override object CurrentItem => _view.CurrentItem;

    public override int CurrentPosition => _view.CurrentPosition;

    public override bool IsCurrentAfterLast => _view.IsCurrentAfterLast;

    public override bool IsCurrentBeforeFirst => _view.IsCurrentBeforeFirst;


    public override int Count
    {
        get
        {
            EnsureSnapshot();
            return _view.Count;
        }
    }

    public override bool IsEmpty
    {
        get
        {
            EnsureSnapshot();
            return _view != null ? _view.IsEmpty : true;
        }
    }

    public override bool NeedsRefresh => _view.NeedsRefresh;


    public ReadOnlyCollection<ItemPropertyInfo> ItemProperties => ((IItemProperties)_view).ItemProperties;

    public override bool Contains(object item)
    {
        EnsureSnapshot();
        return _view.Contains(item);
    }

    public override IDisposable DeferRefresh()
    {
        return _view.DeferRefresh();
    }

    public override bool MoveCurrentToFirst()
    {
        return _view.MoveCurrentToFirst();
    }

    public override bool MoveCurrentToPrevious()
    {
        return _view.MoveCurrentToPrevious();
    }

    public override bool MoveCurrentToNext()
    {
        return _view.MoveCurrentToNext();
    }

    public override bool MoveCurrentToLast()
    {
        return _view.MoveCurrentToLast();
    }

    public override bool MoveCurrentTo(object item)
    {
        return _view.MoveCurrentTo(item);
    }

    public override bool MoveCurrentToPosition(int position)
    {
        //
        // If the index is out of range here, I'll let the
        // _view be the one to make that determination.
        //
        return _view.MoveCurrentToPosition(position);
    }


    public override int IndexOf(object item)
    {
        EnsureSnapshot();
        return _view.IndexOf(item);
    }

    public override bool PassesFilter(object item)
    {
        if (_view.CanFilter && _view.Filter != null)
            return _view.Filter(item);

        return true;
    }

    public override object GetItemAt(int index)
    {
        EnsureSnapshot();
        return _view.GetItemAt(index);
    }


    protected override IEnumerator GetEnumerator()
    {
        EnsureSnapshot();
        return ((IEnumerable)_view).GetEnumerator();
    }

    protected override void RefreshOverride()
    {
        LoadSnapshot(SourceCollection);
    }

    protected override void ProcessCollectionChanged(NotifyCollectionChangedEventArgs args)
    {
        // ignore events received during initialization
        if (_view == null)
            return;

        // apply the change to the snapshot
        switch (args.Action)
        {
            case NotifyCollectionChangedAction.Add:
                if (args.NewStartingIndex < 0 || _snapshot.Count <= args.NewStartingIndex)
                    // append
                    for (var i = 0; i < args.NewItems.Count; ++i)
                        _snapshot.Add(args.NewItems[i]);
                else
                    // insert
                    for (var i = args.NewItems.Count - 1; i >= 0; --i)
                        _snapshot.Insert(args.NewStartingIndex, args.NewItems[i]);

                break;

            case NotifyCollectionChangedAction.Remove:
                if (args.OldStartingIndex < 0)
                    throw new InvalidOperationException(SR.RemovedItemNotFound);

                for (int i = args.OldItems.Count - 1, index = args.OldStartingIndex + i; i >= 0; --i, --index)
                {
                    if (!ItemsControl.EqualsEx(args.OldItems[i], _snapshot[index]))
                        // replace error message with a better one
                        throw new InvalidOperationException(SR.Format(SR.AddedItemNotAtIndex, index));
                    _snapshot.RemoveAt(index);
                }

                break;

            case NotifyCollectionChangedAction.Replace:
                for (int i = args.NewItems.Count - 1, index = args.NewStartingIndex + i; i >= 0; --i, --index)
                {
                    if (!ItemsControl.EqualsEx(args.OldItems[i], _snapshot[index]))
                        // replace error message with a better one
                        throw new InvalidOperationException(SR.Format(SR.AddedItemNotAtIndex, index));
                    _snapshot[index] = args.NewItems[i];
                }

                break;

            case NotifyCollectionChangedAction.Move:
                if (args.NewStartingIndex < 0)
                    throw new InvalidOperationException(SR.CannotMoveToUnknownPosition);

                if (args.OldStartingIndex < args.NewStartingIndex)
                    for (int i = args.OldItems.Count - 1,
                         oldIndex = args.OldStartingIndex + i,
                         newIndex = args.NewStartingIndex + i;
                         i >= 0;
                         --i, --oldIndex, --newIndex)
                    {
                        if (!ItemsControl.EqualsEx(args.OldItems[i], _snapshot[oldIndex]))
                            // replace error message with a better one
                            throw new InvalidOperationException(SR.Format(SR.AddedItemNotAtIndex, oldIndex));
                        _snapshot.Move(oldIndex, newIndex);
                    }
                else
                    for (int i = 0,
                         oldIndex = args.OldStartingIndex + i,
                         newIndex = args.NewStartingIndex + i;
                         i < args.OldItems.Count;
                         ++i, ++oldIndex, ++newIndex)
                    {
                        if (!ItemsControl.EqualsEx(args.OldItems[i], _snapshot[oldIndex]))
                            // replace error message with a better one
                            throw new InvalidOperationException(SR.Format(SR.AddedItemNotAtIndex, oldIndex));
                        _snapshot.Move(oldIndex, newIndex);
                    }

                break;

            case NotifyCollectionChangedAction.Reset:
                LoadSnapshot(SourceCollection);
                break;
        }
    }


    // Load a snapshot of the contents of the IEnumerable into the
    // ObservableCollection.
    private void LoadSnapshot(IEnumerable source)
    {
        // force currency off the collection (gives user a chance to save dirty information)
        OnCurrentChanging();

        // remember the values of the scalar properties, so that we can restore
        // them and raise events after reloading the data
        var oldCurrentItem = CurrentItem;
        var oldCurrentPosition = CurrentPosition;
        var oldIsCurrentBeforeFirst = IsCurrentBeforeFirst;
        var oldIsCurrentAfterLast = IsCurrentAfterLast;

        // reload the data
        LoadSnapshotCore(source);

        // tell listeners everything has changed
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));

        OnCurrentChanged();

        if (IsCurrentAfterLast != oldIsCurrentAfterLast)
            OnPropertyChanged(new PropertyChangedEventArgs(IsCurrentAfterLastPropertyName));

        if (IsCurrentBeforeFirst != oldIsCurrentBeforeFirst)
            OnPropertyChanged(new PropertyChangedEventArgs(IsCurrentBeforeFirstPropertyName));

        if (oldCurrentPosition != CurrentPosition)
            OnPropertyChanged(new PropertyChangedEventArgs(CurrentPositionPropertyName));

        if (oldCurrentItem != CurrentItem)
            OnPropertyChanged(new PropertyChangedEventArgs(CurrentItemPropertyName));
    }

    private void LoadSnapshotCore(IEnumerable source)
    {
        var ie = source.GetEnumerator();

        using (IgnoreViewEvents())
        {
            _snapshot.Clear();

            while (ie.MoveNext()) _snapshot.Add(ie.Current);
        }

        // if we're tracking changes, use the new enumerator
        if (_pollForChanges)
        {
            var temp = _trackingEnumerator;
            _trackingEnumerator = ie;
            ie = temp;
        }

        // we're done with an enumerator - dispose it
        var id = ie as IDisposable;
        id?.Dispose();
    }

    // if the IEnumerable has changed, bring the snapshot up to date.
    // (This isn't necessary if the IEnumerable is also INotifyCollectionChanged
    // because we keep the snapshot in sync incrementally.)
    private void EnsureSnapshot()
    {
        if (_pollForChanges)
            try
            {
                _trackingEnumerator.MoveNext();
            }
            catch (InvalidOperationException)
            {
                // We need to remove the code that detects un-notified changes 
                // This "feature" is necessarily incomplete (we cannot detect
                // the changes when they happen, only as a side-effect of some
                // later operation), and inconsistent (none of the other
                // collection views does this).  Instead we should document
                // that changing a collection without raising a notification
                // is not supported, and let the chips fall where they may.
                //
                // For WPF 3.5 (SP1), use TraceData to warn the user that
                // this scenario is not really supported.
                if (TraceData.IsEnabled && !_warningHasBeenRaised)
                {
                    _warningHasBeenRaised = true;
                    TraceData.TraceAndNotify(TraceEventType.Warning,
                        TraceData.CollectionChangedWithoutNotification(SourceCollection.GetType().FullName));
                }

                // collection was changed - start over with a new enumerator
                LoadSnapshotCore(SourceCollection);
            }
    }

    private IDisposable IgnoreViewEvents()
    {
        return new IgnoreViewEventsHelper(this);
    }

    private void BeginIgnoreEvents()
    {
        ++_ignoreEventsLevel;
    }

    private void EndIgnoreEvents()
    {
        --_ignoreEventsLevel;
    }

    // forward events from the internal view to our own listeners

    private void _OnPropertyChanged(object sender, PropertyChangedEventArgs args)
    {
        if (_ignoreEventsLevel != 0)
            return;

        OnPropertyChanged(args);
    }

    private void _OnViewChanged(object sender, NotifyCollectionChangedEventArgs args)
    {
        if (_ignoreEventsLevel != 0)
            return;

        OnCollectionChanged(args);
    }

    private void _OnCurrentChanging(object sender, CurrentChangingEventArgs args)
    {
        if (_ignoreEventsLevel != 0)
            return;

        OnCurrentChanging();
    }

    private void _OnCurrentChanged(object sender, EventArgs args)
    {
        if (_ignoreEventsLevel != 0)
            return;

        OnCurrentChanged();
    }

    private class IgnoreViewEventsHelper : IDisposable
    {
        private EnumerableCollectionView _parent;

        public IgnoreViewEventsHelper(EnumerableCollectionView parent)
        {
            _parent = parent;
            _parent.BeginIgnoreEvents();
        }

        public void Dispose()
        {
            _parent?.EndIgnoreEvents();
            _parent = null;

            GC.SuppressFinalize(this);
        }
    }
}