// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: This file contains the implementation of FreezableCollection<T>.
//     FreezableCollection<T> is an IList<T> implementation which implements
//     the requisite infrastructure for collections of DependencyObjects,
//     Freezables, and Animatables and which is itself an Animatable and a Freezable.

using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Media.Animation;
using MS.Internal;

// These types are aliased to match the unamanaged names used in interop

namespace System.Windows;

public class FreezableCollection<T> : Animatable, IList, IList<T>, INotifyCollectionChanged, INotifyPropertyChanged
    where T : DependencyObject
{
    private const string CountPropertyName = "Count";

    // This must agree with Binding.IndexerName.  It is declared separately
    // here so as to avoid a dependency on PresentationFramework.dll.
    private const string IndexerPropertyName = "Item[]";

    private readonly SimpleMonitor _monitor = new();


    internal List<T> _collection;
    internal uint _version;


    public FreezableCollection()
    {
        _collection = new List<T>();
    }

    public FreezableCollection(int capacity)
    {
        _collection = new List<T>(capacity);
    }

    public FreezableCollection(IEnumerable<T> collection)
    {
        // The WritePreamble and WritePostscript aren't technically necessary
        // in the constructor as of 1/20/05 but they are put here in case
        // their behavior changes at a later date

        WritePreamble();

        ArgumentNullException.ThrowIfNull(collection);

        var count = GetCount(collection);

        if (count > 0)
            _collection = new List<T>(count);
        else
            _collection = new List<T>();

        foreach (var item in collection)
        {
            if (item == null) throw new ArgumentException(SR.Collection_NoNull);

            OnFreezablePropertyChanged(null, item);

            _collection.Add(item);
        }

        WritePostscript();
    }

    public void Clear()
    {
        CheckReentrancy();

        WritePreamble();

        for (var i = _collection.Count - 1; i >= 0; i--) OnFreezablePropertyChanged(_collection[i], null);

        _collection.Clear();

        Debug.Assert(_collection.Count == 0);

        ++_version;
        WritePostscript();

        OnCollectionChanged(NotifyCollectionChangedAction.Reset, 0, null, 0, null);
    }

    public void RemoveAt(int index)
    {
        var oldValue = _collection[index];

        RemoveAtWithoutFiringPublicEvents(index);

        // RemoveAtWithoutFiringPublicEvents incremented the version

        WritePostscript();

        OnCollectionChanged(NotifyCollectionChangedAction.Remove, index, oldValue, 0, null);
    }


    public int Count
    {
        get
        {
            ReadPreamble();

            return _collection.Count;
        }
    }


    bool IList.IsReadOnly => ((ICollection<T>)this).IsReadOnly;

    bool IList.IsFixedSize
    {
        get
        {
            ReadPreamble();

            return IsFrozen;
        }
    }

    object IList.this[int index]
    {
        get => this[index];
        set =>
            // Forwards to typed implementation
            this[index] = Cast(value);
    }

    int IList.Add(object value)
    {
        // Forward to typed helper
        return AddHelper(Cast(value));
    }

    bool IList.Contains(object value)
    {
        return Contains(value as T);
    }

    int IList.IndexOf(object value)
    {
        return IndexOf(value as T);
    }

    void IList.Insert(int index, object value)
    {
        // Forward to IList<T> Insert
        Insert(index, Cast(value));
    }

    void IList.Remove(object value)
    {
        Remove(value as T);
    }


    void ICollection.CopyTo(Array array, int index)
    {
        ReadPreamble();

        ArgumentNullException.ThrowIfNull(array);

        // This will not throw in the case that we are copying
        // from an empty collection.  This is consistent with the
        // BCL Collection implementations. (Windows 1587365)
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, array.Length - _collection.Count);

        if (array.Rank != 1) throw new ArgumentException(SR.Collection_BadRank);

        // Elsewhere in the collection we throw an AE when the type is
        // bad so we do it here as well to be consistent
        try
        {
            var count = _collection.Count;
            for (var i = 0; i < count; i++) array.SetValue(_collection[i], index + i);
        }
        catch (InvalidCastException e)
        {
            throw new ArgumentException(SR.Format(SR.Collection_BadDestArray, GetType().Name), e);
        }
    }

    bool ICollection.IsSynchronized
    {
        get
        {
            ReadPreamble();

            return IsFrozen || Dispatcher != null;
        }
    }

    object ICollection.SyncRoot
    {
        get
        {
            ReadPreamble();
            return this;
        }
    }


    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }


    public void Add(T value)
    {
        AddHelper(value);
    }

    public bool Contains(T value)
    {
        ReadPreamble();

        return _collection.Contains(value);
    }

    public int IndexOf(T value)
    {
        ReadPreamble();

        return _collection.IndexOf(value);
    }

    public void Insert(int index, T value)
    {
        if (value == null) throw new ArgumentException(SR.Collection_NoNull);

        CheckReentrancy();

        WritePreamble();

        OnFreezablePropertyChanged(null, value);

        _collection.Insert(index, value);

        ++_version;
        WritePostscript();

        OnCollectionChanged(NotifyCollectionChangedAction.Add, 0, null, index, value);
    }

    public bool Remove(T value)
    {
        WritePreamble();

        // By design collections "succeed silently" if you attempt to remove an item
        // not in the collection.  Therefore we need to first verify the old value exists
        // before calling OnFreezablePropertyChanged.  Since we already need to locate
        // the item in the collection we keep the index and use RemoveAt(...) to do
        // the work.  (Windows OS #1016178)

        // We use the public IndexOf to guard our UIContext since OnFreezablePropertyChanged
        // is only called conditionally.  IList.IndexOf returns -1 if the value is not found.
        var index = IndexOf(value);

        if (index >= 0)
        {
            CheckReentrancy();

            var oldValue = _collection[index];

            OnFreezablePropertyChanged(oldValue, null);

            // we already have index from IndexOf so instead of using Remove -
            // which will search the collection a second time - we'll use RemoveAt
            _collection.RemoveAt(index);

            ++_version;
            WritePostscript();

            OnCollectionChanged(NotifyCollectionChangedAction.Remove, index, oldValue, 0, null);

            return true;
        }

        // Collection_Remove returns true, calls WritePostscript,
        // increments version, and does UpdateResource if it succeeds

        return false;
    }


    public T this[int index]
    {
        get
        {
            ReadPreamble();

            return _collection[index];
        }
        set
        {
            if (value == null) throw new ArgumentException(SR.Collection_NoNull);

            CheckReentrancy();

            WritePreamble();

            var oldValue = _collection[index];
            var isChanging = !ReferenceEquals(oldValue, value);

            if (isChanging)
            {
                OnFreezablePropertyChanged(oldValue, value);

                _collection[index] = value;
            }

            ++_version;
            WritePostscript();

            if (isChanging) OnCollectionChanged(NotifyCollectionChangedAction.Replace, index, oldValue, index, value);
        }
    }

    public void CopyTo(T[] array, int index)
    {
        ReadPreamble();

        ArgumentNullException.ThrowIfNull(array);

        // This will not throw in the case that we are copying
        // from an empty collection.  This is consistent with the
        // BCL Collection implementations. (Windows 1587365)
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, array.Length - _collection.Count);

        _collection.CopyTo(array, index);
    }

    bool ICollection<T>.IsReadOnly
    {
        get
        {
            ReadPreamble();

            return IsFrozen;
        }
    }

    IEnumerator<T> IEnumerable<T>.GetEnumerator()
    {
        return GetEnumerator();
    }


    event NotifyCollectionChangedEventHandler INotifyCollectionChanged.CollectionChanged
    {
        add => CollectionChanged += value;
        remove => CollectionChanged -= value;
    }


    event PropertyChangedEventHandler INotifyPropertyChanged.PropertyChanged
    {
        add => PrivatePropertyChanged += value;
        remove => PrivatePropertyChanged -= value;
    }


    public new FreezableCollection<T> Clone()
    {
        return (FreezableCollection<T>)base.Clone();
    }

    public new FreezableCollection<T> CloneCurrentValue()
    {
        return (FreezableCollection<T>)base.CloneCurrentValue();
    }


    internal void RemoveAtWithoutFiringPublicEvents(int index)
    {
        CheckReentrancy();

        WritePreamble();

        var oldValue = _collection[index];

        OnFreezablePropertyChanged(oldValue, null);

        _collection.RemoveAt(index);


        ++_version;

        // No WritePostScript to avoid firing the Changed event.
    }


    public Enumerator GetEnumerator()
    {
        ReadPreamble();

        return new Enumerator(this);
    }

    private event NotifyCollectionChangedEventHandler CollectionChanged;

    private void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
    {
        if (CollectionChanged != null)
            using (BlockReentrancy())
            {
                CollectionChanged(this, e);
            }
    }

    // We can't call this "PropertyChanged" because the base class Animatable
    // declares an internal method with that name.
    private event PropertyChangedEventHandler PrivatePropertyChanged;

    private void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        if (PrivatePropertyChanged != null) PrivatePropertyChanged(this, e);
    }


    internal override void OnInheritanceContextChangedCore(EventArgs args)
    {
        base.OnInheritanceContextChangedCore(args);

        for (var i = 0; i < Count; i++)
        {
            DependencyObject inheritanceChild = _collection[i];
            if (inheritanceChild != null && inheritanceChild.InheritanceContext == this)
                inheritanceChild.OnInheritanceContextChanged(args);
        }
    }


    private T Cast(object value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (value is not T)
            throw new ArgumentException(SR.Format(SR.Collection_BadType, GetType().Name, value.GetType().Name, "T"));

        return (T)value;
    }

    // Extracts the count for the given IEnumerable<T> by sniffing for the
    // ICollection and ICollection<T> interfaces.  If the count can not be
    // extract it return -1.
    private int GetCount(IEnumerable<T> enumerable)
    {
        if (enumerable is ICollection collectionAsICollection) return collectionAsICollection.Count;


        if (enumerable is ICollection<T> enumerableAsICollectionT) return enumerableAsICollectionT.Count;

        // We return -1 here and force the caller to decide how to handle
        // the unknown case.  In the future different collections might
        // use different estimates for unknown.  (e.g., Point3DCollections
        // tend to be 8+ while DoubleCollections are freqently <= 2, etc.)
        return -1;
    }

    // IList.Add returns int and IList<T>.Add does not. This
    // is called by both Adds and IList<T>'s just ignores the
    // integer
    private int AddHelper(T value)
    {
        CheckReentrancy();

        var index = AddWithoutFiringPublicEvents(value);

        // AddAtWithoutFiringPublicEvents incremented the version

        WritePostscript();

        // AddWithoutFiringPublicEvents returns the wrong answer,
        // which we adjust for here.  Fix this.
        OnCollectionChanged(NotifyCollectionChangedAction.Add, 0, null, index - 1, value);

        return index;
    }

    internal int AddWithoutFiringPublicEvents(T value)
    {
        if (value == null) throw new ArgumentException(SR.Collection_NoNull);
        WritePreamble();
        var newValue = value;
        OnFreezablePropertyChanged(null, newValue);
        _collection.Add(value);


        ++_version;

        // No WritePostScript to avoid firing the Changed event.

        // Fix this - it's off by one (too large)
        return _collection.Count;
    }

    // helper to raise events after the collection has changed
    private void OnCollectionChanged(NotifyCollectionChangedAction action,
        int oldIndex,
        T oldValue,
        int newIndex,
        T newValue)
    {
        if (PrivatePropertyChanged == null && CollectionChanged == null)
            return;

        using (BlockReentrancy())
        {
            // most collection changes imply a change in the Count and indexer
            // properties
            if (PrivatePropertyChanged != null)
            {
                if (action is not NotifyCollectionChangedAction.Replace and
                    not NotifyCollectionChangedAction.Move)
                    OnPropertyChanged(new PropertyChangedEventArgs(CountPropertyName));
                OnPropertyChanged(new PropertyChangedEventArgs(IndexerPropertyName));
            }

            if (CollectionChanged != null)
            {
                var args = action switch
                {
                    NotifyCollectionChangedAction.Reset => new NotifyCollectionChangedEventArgs(action),
                    NotifyCollectionChangedAction.Add => new NotifyCollectionChangedEventArgs(action, newValue,
                        newIndex),
                    NotifyCollectionChangedAction.Remove => new NotifyCollectionChangedEventArgs(action, oldValue,
                        oldIndex),
                    NotifyCollectionChangedAction.Replace => new NotifyCollectionChangedEventArgs(action, newValue,
                        oldValue, newIndex),
                    _ => throw new InvalidOperationException(SR.Freezable_UnexpectedChange)
                };
                OnCollectionChanged(args);
            }
        }
    }


    protected override Freezable CreateInstanceCore()
    {
        return new FreezableCollection<T>();
    }

    private void CloneCommon(FreezableCollection<T> source,
        CloneCommonType cloneType)
    {
        var count = source._collection.Count;

        _collection = new List<T>(count);

        for (var i = 0; i < count; i++)
        {
            var newValue = source._collection[i];


            if (newValue is Freezable itemAsFreezable)
            {
                switch (cloneType)
                {
                    case CloneCommonType.Clone:
                        newValue = itemAsFreezable.Clone() as T;
                        break;
                    case CloneCommonType.CloneCurrentValue:
                        newValue = itemAsFreezable.CloneCurrentValue() as T;
                        break;
                    case CloneCommonType.GetAsFrozen:
                        newValue = itemAsFreezable.GetAsFrozen() as T;
                        break;
                    case CloneCommonType.GetCurrentValueAsFrozen:
                        newValue = itemAsFreezable.GetCurrentValueAsFrozen() as T;
                        break;
                    default:
                        Invariant.Assert(false, "Invalid CloneCommonType encountered.");
                        break;
                }

                if (newValue == null)
                    throw new InvalidOperationException(SR.Format(SR.Freezable_CloneInvalidType, typeof(T).Name));
            }

            OnFreezablePropertyChanged(null, newValue);
            _collection.Add(newValue);
        }
    }

    protected override void CloneCore(Freezable source)
    {
        base.CloneCore(source);

        var sourceFreezableCollection = (FreezableCollection<T>)source;

        CloneCommon(sourceFreezableCollection, CloneCommonType.Clone);
    }

    protected override void CloneCurrentValueCore(Freezable source)
    {
        base.CloneCurrentValueCore(source);

        var sourceFreezableCollection = (FreezableCollection<T>)source;

        CloneCommon(sourceFreezableCollection, CloneCommonType.CloneCurrentValue);
    }

    protected override void GetAsFrozenCore(Freezable source)
    {
        base.GetAsFrozenCore(source);

        var sourceFreezableCollection = (FreezableCollection<T>)source;

        CloneCommon(sourceFreezableCollection, CloneCommonType.GetAsFrozen);
    }

    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        base.GetCurrentValueAsFrozenCore(source);

        var sourceFreezableCollection = (FreezableCollection<T>)source;

        CloneCommon(sourceFreezableCollection, CloneCommonType.GetCurrentValueAsFrozen);
    }

    protected override bool FreezeCore(bool isChecking)
    {
        var canFreeze = base.FreezeCore(isChecking);

        var count = _collection.Count;
        for (var i = 0; i < count && canFreeze; i++)
        {
            var item = _collection[i];

            if (item is Freezable itemAsFreezable)
                canFreeze &= Freeze(itemAsFreezable, isChecking);
            else
                canFreeze &= item.Dispatcher == null;
        }

        return canFreeze;
    }

    private IDisposable BlockReentrancy()
    {
        _monitor.Enter();
        return _monitor;
    }

    private void CheckReentrancy()
    {
        if (_monitor.Busy) throw new InvalidOperationException(SR.Freezable_Reentrant);
    }

    private enum CloneCommonType
    {
        Clone,
        CloneCurrentValue,
        GetAsFrozen,
        GetCurrentValueAsFrozen
    }


    public struct Enumerator : IEnumerator, IEnumerator<T>
    {
        internal Enumerator(FreezableCollection<T> list)
        {
            Debug.Assert(list != null, "list may not be null.");

            _list = list;
            _version = list._version;
            _index = -1;
            _current = default;
        }


        void IDisposable.Dispose()
        {
        }

        public bool MoveNext()
        {
            _list.ReadPreamble();

            if (_version == _list._version)
            {
                if (_index > -2 && _index < _list._collection.Count - 1)
                {
                    _current = _list._collection[++_index];
                    return true;
                }

                _index = -2; // -2 indicates "past the end"
                return false;
            }

            throw new InvalidOperationException(SR.Enumerator_CollectionChanged);
        }

        public void Reset()
        {
            _list.ReadPreamble();

            if (_version == _list._version)
                _index = -1;
            else
                throw new InvalidOperationException(SR.Enumerator_CollectionChanged);
        }


        object IEnumerator.Current => Current;

        public T Current
        {
            get
            {
                if (_index > -1) return _current;

                if (_index == -1) throw new InvalidOperationException(SR.Enumerator_NotStarted);

                Debug.Assert(_index == -2, "expected -2, got " + _index + "\n");
                throw new InvalidOperationException(SR.Enumerator_ReachedEnd);
            }
        }


        private T _current;
        private readonly FreezableCollection<T> _list;
        private readonly uint _version;
        private int _index;
    }

    private class SimpleMonitor : IDisposable
    {
        private int _busyCount;

        public bool Busy => _busyCount > 0;

        public void Dispose()
        {
            --_busyCount;
            GC.SuppressFinalize(this);
        }

        public void Enter()
        {
            ++_busyCount;
        }
    }
}