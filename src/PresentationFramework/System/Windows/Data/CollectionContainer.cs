// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Holds an existing collection structure
//              (e.g. ObservableCollection or DataSet) inside the ItemCollection.
//
// See specs at ItemCollection.mht
//              IDataCollection.mht
//

using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using MS.Internal;
using MS.Internal.Data;
using MS.Internal.Utility;
// Invariant.Assert

// IndexedEnumerable

namespace System.Windows.Data;

public class CollectionContainer : DependencyObject, INotifyCollectionChanged, IWeakEventListener
{
    public static readonly DependencyProperty CollectionProperty =
        DependencyProperty.Register(
            "Collection",
            typeof(IEnumerable),
            typeof(CollectionContainer),
            new FrameworkPropertyMetadata(OnCollectionPropertyChanged));


    private TraceLog _traceLog;
    private IndexedEnumerable _viewList; // cache of list wrapper for view


    static CollectionContainer()
    {
    }


    //ISSUE/davidjen/030820 perf will potentially degrade if assigned collection
    //                      is only IEnumerable, but will improve if it
    //                      implements ICollection (for Count property), or,
    //                      better yet IList (for IndexOf and forward/backward enum using indexer)
    public IEnumerable Collection
    {
        get => (IEnumerable)GetValue(CollectionProperty);
        set => SetValue(CollectionProperty, value);
    }


    internal ICollectionView View { get; private set; }

    internal int ViewCount
    {
        get
        {
            if (View == null)
                return 0;

            if (View is CollectionView cv)
                return cv.Count;

            if (View is ICollection coll)
                return coll.Count;

            // As a last resort, use the IList interface or IndexedEnumerable to find the count.
            if (ViewList != null)
                return ViewList.Count;

            return 0;
        }
    }

    internal bool ViewIsEmpty
    {
        get
        {
            if (View == null)
                return true;

            if (View is ICollectionView cv)
                return cv.IsEmpty;

            if (View is ICollection coll)
                return coll.Count == 0;

            // As a last resort, use the IList interface or IndexedEnumerable to find the count.
            if (ViewList != null)
            {
                if (ViewList is IndexedEnumerable le)
                    return le.IsEmpty;
                return ViewList.Count == 0;
            }

            return true;
        }
    }


    private IndexedEnumerable ViewList
    {
        get
        {
            if (_viewList == null && View != null) _viewList = new IndexedEnumerable(View);
            return _viewList;
        }
    }


    event NotifyCollectionChangedEventHandler INotifyCollectionChanged.CollectionChanged
    {
        add => CollectionChanged += value;
        remove => CollectionChanged -= value;
    }


    bool IWeakEventListener.ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
    {
        return ReceiveWeakEvent(managerType, sender, e);
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeCollection()
    {
        if (Collection == null) return false;

        // Try to see if there is an item in the Collection without
        // creating an enumerator.
        if (Collection is ICollection collection && collection.Count == 0) return false;

        // If MoveNext returns true, then the enumerator is non-empty.
        var enumerator = Collection.GetEnumerator();
        var result = enumerator.MoveNext();
        var d = enumerator as IDisposable;
        d?.Dispose();

        return result;
    }


    internal object ViewItem(int index)
    {
        Invariant.Assert(index >= 0 && View != null);

        if (View is CollectionView cv) return cv.GetItemAt(index);

        // As a last resort, use the IList interface or IndexedEnumerable to iterate to the nth item.
        if (ViewList != null)
            return ViewList[index];

        return null;
    }

    internal int ViewIndexOf(object item)
    {
        if (View == null)
            return -1;

        if (View is CollectionView cv) return cv.IndexOf(item);

        // As a last resort, use the IList interface or IndexedEnumerable to look for the item.
        if (ViewList != null)
            return ViewList.IndexOf(item);

        return -1;
    }

    internal void GetCollectionChangedSources(int level, Action<int, object, bool?, List<string>> format,
        List<string> sources)
    {
        format(level, this, false, sources);
        if (View != null)
        {
            if (View is CollectionView cv)
                cv.GetCollectionChangedSources(level + 1, format, sources);
            else
                format(level + 1, View, true, sources);
        }
    }

    protected virtual event NotifyCollectionChangedEventHandler CollectionChanged;

    protected virtual void OnContainedCollectionChanged(NotifyCollectionChangedEventArgs args)
    {
        if (CollectionChanged != null)
            CollectionChanged(this, args);
    }

    protected virtual bool ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
    {
        return false; // this method is no longer used (but must remain, for compat)
    }


    // called when value of CollectionProperty is required by property store
    private static object OnGetCollection(DependencyObject d)
    {
        return ((CollectionContainer)d).Collection;
    }

    // Called when CollectionProperty is changed on "d."
    private static void OnCollectionPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var cc = (CollectionContainer)d;
        cc.HookUpToCollection((IEnumerable)e.NewValue, true);
    }

    // To prevent CollectionContainer memory leak:
    // HookUpToCollection() is called to start listening to CV only when
    // the Container is being used by a CompositeCollectionView.
    // When the last CCV stops using the container (or the CCV is GC'ed),
    // HookUpToCollection() is called to stop listening to its CV, so that
    // this container can be GC'ed if no one else is holding on to it.

    // unhook old collection/view and hook up new collection/view
    private void HookUpToCollection(IEnumerable newCollection, bool shouldRaiseChangeEvent)
    {
        // clear cached helper
        _viewList = null;

        // unhook from the old collection view
        if (View != null)
        {
            CollectionChangedEventManager.RemoveHandler(View, OnCollectionChanged);

            _traceLog?.Add("Unsubscribe to CollectionChange from {0}",
                TraceLog.IdFor(View));
        }

        // change to the new view
        if (newCollection != null)
            View = CollectionViewSource.GetDefaultCollectionView(newCollection, this);
        else
            View = null;

        // hook up to the new collection view
        if (View != null)
        {
            CollectionChangedEventManager.AddHandler(View, OnCollectionChanged);

            _traceLog?.Add("Subscribe to CollectionChange from {0}", TraceLog.IdFor(View));
        }

        if (shouldRaiseChangeEvent) // it's as if this were a refresh of the container's collection
            OnContainedCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }

    private void OnCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        // forward the event to CompositeCollections that use this container
        OnContainedCollectionChanged(e);
    }


    // this method is here just to avoid the compiler error
    // error CS0649: Warning as Error: Field '..._traceLog' is never assigned to, and will always have its default value null
    private void InitializeTraceLog()
    {
        _traceLog = new TraceLog(20);
    }
}