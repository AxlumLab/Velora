// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Collections;
using System.Windows.Media.Animation;
using MS.Internal.Collections;
using MS.Utility;

namespace System.Windows.Media;

public sealed class TransformCollection : Animatable, IList, IList<Transform>
{
    private static TransformCollection s_empty;


    internal FrugalStructList<Transform> _collection;
    internal uint _version;


    public TransformCollection()
    {
        _collection = new FrugalStructList<Transform>();
    }

    public TransformCollection(int capacity)
    {
        _collection = new FrugalStructList<Transform>(capacity);
    }

    public TransformCollection(IEnumerable<Transform> collection)
    {
        // The WritePreamble and WritePostscript aren't technically necessary
        // in the constructor as of 1/20/05 but they are put here in case
        // their behavior changes at a later date

        WritePreamble();

        ArgumentNullException.ThrowIfNull(collection);

        var needsItemValidation = true;

        if (collection is ICollection<Transform> icollectionOfT)
        {
            _collection = new FrugalStructList<Transform>(icollectionOfT);
        }
        else
        {
            if (collection is ICollection icollection) // an IC but not and IC<T>
            {
                _collection = new FrugalStructList<Transform>(icollection);
            }
            else // not a IC or IC<T> so fall back to the slower Add
            {
                _collection = new FrugalStructList<Transform>();

                foreach (var item in collection)
                {
                    if (item == null) throw new ArgumentException(SR.Collection_NoNull);
                    var newValue = item;
                    OnFreezablePropertyChanged( /* oldValue = */ null, newValue);
                    _collection.Add(newValue);
                    OnInsert(newValue);
                }

                needsItemValidation = false;
            }
        }

        if (needsItemValidation)
            foreach (var item in collection)
            {
                if (item == null) throw new ArgumentException(SR.Collection_NoNull);
                OnFreezablePropertyChanged( /* oldValue = */null, item);
                OnInsert(item);
            }


        WritePostscript();
    }


    internal static TransformCollection Empty
    {
        get
        {
            if (s_empty == null)
            {
                TransformCollection collection = new();
                collection.Freeze();
                s_empty = collection;
            }

            return s_empty;
        }
    }

    public void Clear()
    {
        WritePreamble();

        // As part of Clear()'ing the collection, we will iterate it and call
        // OnFreezablePropertyChanged and OnRemove for each item.
        // However, OnRemove assumes that the item to be removed has already been
        // pulled from the underlying collection.  To statisfy this condition,
        // we store the old collection and clear _collection before we call these methods.
        // As Clear() semantics do not include TrimToFit behavior, we create the new
        // collection storage at the same size as the previous.  This is to provide
        // as close as possible the same perf characteristics as less complicated collections.
        var oldCollection = _collection;
        _collection = new FrugalStructList<Transform>(_collection.Capacity);

        for (var i = oldCollection.Count - 1; i >= 0; i--)
        {
            OnFreezablePropertyChanged( /* oldValue = */ oldCollection[i], /* newValue = */ null);

            // Fire the OnRemove handlers for each item.  We're not ensuring that
            // all OnRemove's get called if a resumable exception is thrown.
            // At this time, these call-outs are not public, so we do not handle exceptions.
            OnRemove( /* oldValue */ oldCollection[i]);
        }

        ++_version;
        WritePostscript();
    }

    public void RemoveAt(int index)
    {
        RemoveAtWithoutFiringPublicEvents(index);

        // RemoveAtWithoutFiringPublicEvents incremented the version

        WritePostscript();
    }


    public int Count
    {
        get
        {
            ReadPreamble();

            return _collection.Count;
        }
    }


    bool IList.IsReadOnly => ((ICollection<Transform>)this).IsReadOnly;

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
        return Contains(value as Transform);
    }

    int IList.IndexOf(object value)
    {
        return IndexOf(value as Transform);
    }

    void IList.Insert(int index, object value)
    {
        // Forward to IList<T> Insert
        Insert(index, Cast(value));
    }

    void IList.Remove(object value)
    {
        Remove(value as Transform);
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


    public void Add(Transform value)
    {
        AddHelper(value);
    }

    public bool Contains(Transform value)
    {
        ReadPreamble();

        return _collection.Contains(value);
    }

    public int IndexOf(Transform value)
    {
        ReadPreamble();

        return _collection.IndexOf(value);
    }

    public void Insert(int index, Transform value)
    {
        if (value == null) throw new ArgumentException(SR.Collection_NoNull);

        WritePreamble();

        OnFreezablePropertyChanged( /* oldValue = */ null, /* newValue = */ value);

        _collection.Insert(index, value);
        OnInsert(value);


        ++_version;
        WritePostscript();
    }

    public bool Remove(Transform value)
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
            var oldValue = _collection[index];

            OnFreezablePropertyChanged(oldValue, null);

            _collection.RemoveAt(index);

            OnRemove(oldValue);


            ++_version;
            WritePostscript();

            return true;
        }

        // Collection_Remove returns true, calls WritePostscript,
        // increments version, and does UpdateResource if it succeeds

        return false;
    }


    public Transform this[int index]
    {
        get
        {
            ReadPreamble();

            return _collection[index];
        }
        set
        {
            if (value == null) throw new ArgumentException(SR.Collection_NoNull);

            WritePreamble();

            if (!ReferenceEquals(_collection[index], value))
            {
                var oldValue = _collection[index];
                OnFreezablePropertyChanged(oldValue, value);

                _collection[index] = value;

                OnSet(oldValue, value);
            }


            ++_version;
            WritePostscript();
        }
    }

    public void CopyTo(Transform[] array, int index)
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

    bool ICollection<Transform>.IsReadOnly
    {
        get
        {
            ReadPreamble();

            return IsFrozen;
        }
    }

    IEnumerator<Transform> IEnumerable<Transform>.GetEnumerator()
    {
        return GetEnumerator();
    }


    public new TransformCollection Clone()
    {
        return (TransformCollection)base.Clone();
    }

    public new TransformCollection CloneCurrentValue()
    {
        return (TransformCollection)base.CloneCurrentValue();
    }


    internal void RemoveAtWithoutFiringPublicEvents(int index)
    {
        WritePreamble();

        var oldValue = _collection[index];

        OnFreezablePropertyChanged(oldValue, null);

        _collection.RemoveAt(index);

        OnRemove(oldValue);


        ++_version;

        // No WritePostScript to avoid firing the Changed event.
    }


    public Enumerator GetEnumerator()
    {
        ReadPreamble();

        return new Enumerator(this);
    }

    internal Transform Internal_GetItem(int i)
    {
        return _collection[i];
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


    private Transform Cast(object value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (value is not Transform)
            throw new ArgumentException(SR.Format(SR.Collection_BadType, GetType().Name, value.GetType().Name,
                "Transform"));

        return (Transform)value;
    }

    // IList.Add returns int and IList<T>.Add does not. This
    // is called by both Adds and IList<T>'s just ignores the
    // integer
    private int AddHelper(Transform value)
    {
        var index = AddWithoutFiringPublicEvents(value);

        // AddAtWithoutFiringPublicEvents incremented the version

        WritePostscript();

        return index;
    }

    internal int AddWithoutFiringPublicEvents(Transform value)
    {
        var index = -1;

        if (value == null) throw new ArgumentException(SR.Collection_NoNull);
        WritePreamble();
        var newValue = value;
        OnFreezablePropertyChanged( /* oldValue = */ null, newValue);
        index = _collection.Add(newValue);
        OnInsert(newValue);


        ++_version;

        // No WritePostScript to avoid firing the Changed event.

        return index;
    }

    internal event ItemInsertedHandler ItemInserted;
    internal event ItemRemovedHandler ItemRemoved;

    private void OnInsert(object item)
    {
        if (ItemInserted != null) ItemInserted(this, item);
    }

    private void OnRemove(object oldValue)
    {
        if (ItemRemoved != null) ItemRemoved(this, oldValue);
    }

    private void OnSet(object oldValue, object newValue)
    {
        OnInsert(newValue);
        OnRemove(oldValue);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new TransformCollection();
    }

    protected override void CloneCore(Freezable source)
    {
        var sourceTransformCollection = (TransformCollection)source;

        base.CloneCore(source);

        var count = sourceTransformCollection._collection.Count;

        _collection = new FrugalStructList<Transform>(count);

        for (var i = 0; i < count; i++)
        {
            var newValue = sourceTransformCollection._collection[i].Clone();
            OnFreezablePropertyChanged( /* oldValue = */ null, newValue);
            _collection.Add(newValue);
            OnInsert(newValue);
        }
    }

    protected override void CloneCurrentValueCore(Freezable source)
    {
        var sourceTransformCollection = (TransformCollection)source;

        base.CloneCurrentValueCore(source);

        var count = sourceTransformCollection._collection.Count;

        _collection = new FrugalStructList<Transform>(count);

        for (var i = 0; i < count; i++)
        {
            var newValue = sourceTransformCollection._collection[i].CloneCurrentValue();
            OnFreezablePropertyChanged( /* oldValue = */ null, newValue);
            _collection.Add(newValue);
            OnInsert(newValue);
        }
    }

    protected override void GetAsFrozenCore(Freezable source)
    {
        var sourceTransformCollection = (TransformCollection)source;

        base.GetAsFrozenCore(source);

        var count = sourceTransformCollection._collection.Count;

        _collection = new FrugalStructList<Transform>(count);

        for (var i = 0; i < count; i++)
        {
            var newValue = (Transform)sourceTransformCollection._collection[i].GetAsFrozen();
            OnFreezablePropertyChanged( /* oldValue = */ null, newValue);
            _collection.Add(newValue);
            OnInsert(newValue);
        }
    }

    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        var sourceTransformCollection = (TransformCollection)source;

        base.GetCurrentValueAsFrozenCore(source);

        var count = sourceTransformCollection._collection.Count;

        _collection = new FrugalStructList<Transform>(count);

        for (var i = 0; i < count; i++)
        {
            var newValue = (Transform)sourceTransformCollection._collection[i].GetCurrentValueAsFrozen();
            OnFreezablePropertyChanged( /* oldValue = */ null, newValue);
            _collection.Add(newValue);
            OnInsert(newValue);
        }
    }

    protected override bool FreezeCore(bool isChecking)
    {
        var canFreeze = base.FreezeCore(isChecking);

        var count = _collection.Count;
        for (var i = 0; i < count && canFreeze; i++) canFreeze &= Freeze(_collection[i], isChecking);

        return canFreeze;
    }


    public struct Enumerator : IEnumerator, IEnumerator<Transform>
    {
        internal Enumerator(TransformCollection list)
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

        public Transform Current
        {
            get
            {
                if (_index > -1) return _current;

                if (_index == -1) throw new InvalidOperationException(SR.Enumerator_NotStarted);

                Debug.Assert(_index == -2, "expected -2, got " + _index + "\n");
                throw new InvalidOperationException(SR.Enumerator_ReachedEnd);
            }
        }


        private Transform _current;
        private readonly TransformCollection _list;
        private readonly uint _version;
        private int _index;
    }
}