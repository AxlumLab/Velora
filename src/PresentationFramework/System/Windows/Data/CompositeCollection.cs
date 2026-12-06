// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: CompositeCollection holds the list of items that constitute the content of a ItemsControl.
//
// See specs at ItemsControl.mht
//

using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using MS.Internal.Data;

namespace System.Windows.Data;

[Localizability(LocalizationCategory.Ignore)]
public class CompositeCollection : IList, INotifyCollectionChanged, ICollectionViewFactory, IWeakEventListener
{
    public CompositeCollection()
    {
        Initialize(new ArrayList());
    }

    public CompositeCollection(int capacity)
    {
        Initialize(new ArrayList(capacity));
    }

    // ArrayList that holds collection containers as well as single items
    private ArrayList InternalList { get; set; }


    ICollectionView ICollectionViewFactory.CreateView()
    {
        return new CompositeCollectionView(this);
    }


    IEnumerator IEnumerable.GetEnumerator()
    {
        // Enumerator from the underlying ArrayList
        return InternalList.GetEnumerator();
    }

    public void CopyTo(Array array, int index)
    {
        // Forward call to internal list.
        InternalList.CopyTo(array, index);
    }

    public int Add(object newItem)
    {
        if (newItem is CollectionContainer cc) AddCollectionContainer(cc);

        var addedIndex = InternalList.Add(newItem);

        OnCollectionChanged(NotifyCollectionChangedAction.Add, newItem, addedIndex);
        return addedIndex;
    }

    public void Clear()
    {
        // unhook contained collections
        for (int k = 0, n = InternalList.Count; k < n; ++k)
            if (this[k] is CollectionContainer cc)
                RemoveCollectionContainer(cc);

        InternalList.Clear();
        OnCollectionChanged(NotifyCollectionChangedAction.Reset);
    }

    public bool Contains(object containItem)
    {
        return InternalList.Contains(containItem);
    }

    public int IndexOf(object indexItem)
    {
        return InternalList.IndexOf(indexItem);
    }

    public void Insert(int insertIndex, object insertItem)
    {
        if (insertItem is CollectionContainer cc) AddCollectionContainer(cc);

        // ArrayList implementation checks index and will throw out of range exception
        InternalList.Insert(insertIndex, insertItem);

        OnCollectionChanged(NotifyCollectionChangedAction.Add, insertItem, insertIndex);
    }

    public void Remove(object removeItem)
    {
        var index = InternalList.IndexOf(removeItem);
        if (index >= 0)
            // to ensure model parent is cleared and the CollectionChange notification is raised,
            // call this.RemoveAt, not the aggregated ArrayList
            RemoveAt(index);
    }

    public void RemoveAt(int removeIndex)
    {
        if (0 <= removeIndex && removeIndex < Count)
        {
            var removedItem = this[removeIndex];

            if (removedItem is CollectionContainer cc) RemoveCollectionContainer(cc);

            InternalList.RemoveAt(removeIndex);

            OnCollectionChanged(NotifyCollectionChangedAction.Remove, removedItem, removeIndex);
        }
        else
        {
            throw new ArgumentOutOfRangeException(nameof(removeIndex),
                SR.ItemCollectionRemoveArgumentOutOfRange);
        }
    }


    public int Count =>
        // Return value from the underlying ArrayList.
        InternalList.Count;

    public object this[int itemIndex]
    {
        get =>
            // ArrayList implementation checks index and will throw out of range exception
            InternalList[itemIndex];
        set
        {
            // ArrayList implementation checks index and will throw out of range exception
            var originalItem = InternalList[itemIndex];

            // unhook the old, hook the new
            if (originalItem is CollectionContainer cc) RemoveCollectionContainer(cc);
            if ((cc = value as CollectionContainer) != null) AddCollectionContainer(cc);

            // make the change
            InternalList[itemIndex] = value;

            OnCollectionChanged(NotifyCollectionChangedAction.Replace, originalItem, value, itemIndex);
        }
    }

    bool ICollection.IsSynchronized =>
        // Return value from the underlying ArrayList.
        InternalList.IsSynchronized;

    object ICollection.SyncRoot =>
        // Return the SyncRoot object of the underlying ArrayList
        InternalList.SyncRoot;

    bool IList.IsFixedSize => InternalList.IsFixedSize;

    bool IList.IsReadOnly => InternalList.IsReadOnly;


    event NotifyCollectionChangedEventHandler INotifyCollectionChanged.CollectionChanged
    {
        add => CollectionChanged += value;
        remove => CollectionChanged -= value;
    }


    bool IWeakEventListener.ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
    {
        return ReceiveWeakEvent(managerType, sender, e);
    }

    protected event NotifyCollectionChangedEventHandler CollectionChanged;

    protected virtual bool ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
    {
        return false; // this method is no longer used (but must remain, for compat)
    }


    internal event NotifyCollectionChangedEventHandler ContainedCollectionChanged;

    private void OnContainedCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (ContainedCollectionChanged != null)
            ContainedCollectionChanged(sender, e);
    }


    // common ctor initialization
    private void Initialize(ArrayList internalList)
    {
        InternalList = internalList;
    }

    // Hook up to a newly-added CollectionContainer
    private void AddCollectionContainer(CollectionContainer cc)
    {
        if (InternalList.Contains(cc))
            throw new ArgumentException(SR.CollectionContainerMustBeUniqueForComposite, nameof(cc));

        CollectionChangedEventManager.AddHandler(cc, OnContainedCollectionChanged);

#if DEBUG
        _hasRepeatedCollectionIsValid = false;
#endif
    }

    // Unhook a newly-deleted CollectionContainer
    private void RemoveCollectionContainer(CollectionContainer cc)
    {
        CollectionChangedEventManager.RemoveHandler(cc, OnContainedCollectionChanged);

#if DEBUG
        _hasRepeatedCollectionIsValid = false;
#endif
    }

    // raise CollectionChanged event to any listeners
    private void OnCollectionChanged(NotifyCollectionChangedAction action)
    {
#if DEBUG
        _hasRepeatedCollectionIsValid = false;
#endif

        if (CollectionChanged != null) CollectionChanged(this, new NotifyCollectionChangedEventArgs(action));
    }

    // raise CollectionChanged event to any listeners
    private void OnCollectionChanged(NotifyCollectionChangedAction action, object item, int index)
    {
        if (CollectionChanged != null)
            CollectionChanged(this, new NotifyCollectionChangedEventArgs(action, item, index));
    }

    private void OnCollectionChanged(NotifyCollectionChangedAction action, object oldItem, object newItem, int index)
    {
        if (CollectionChanged != null)
            CollectionChanged(this, new NotifyCollectionChangedEventArgs(action, newItem, oldItem, index));
    }

    internal void GetCollectionChangedSources(int level, Action<int, object, bool?, List<string>> format,
        List<string> sources)
    {
        format(level, this, false, sources);
        foreach (var o in InternalList)
        {
            var cc = o as CollectionContainer;
            cc?.GetCollectionChangedSources(level + 1, format, sources);
        }
    }


#if DEBUG
    internal bool HasRepeatedCollection()
    {
        if (!_hasRepeatedCollectionIsValid)
        {
            _hasRepeatedCollection = FindRepeatedCollection(new ArrayList());
            _hasRepeatedCollectionIsValid = true;
        }

        return _hasRepeatedCollection;
    }

    // recursive depth-first search for repeated collection
    private bool FindRepeatedCollection(ArrayList collections)
    {
        for (var i = 0; i < Count; ++i)
            if (this[i] is CollectionContainer cc && cc.Collection != null)
            {
                if (cc.Collection is CompositeCollection composite)
                {
                    if (composite.FindRepeatedCollection(collections))
                        return true;
                }
                else if (collections.IndexOf(cc.Collection) > -1)
                {
                    return true;
                }
                else
                {
                    collections.Add(cc.Collection);
                }
            }

        return false;
    }

    private bool _hasRepeatedCollection;
    private bool _hasRepeatedCollectionIsValid;
#endif
}