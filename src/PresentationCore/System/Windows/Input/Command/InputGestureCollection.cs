// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: InputGestureCollection serves the purpose of Storing/Retrieving InputGestures 
//
//              See spec at : http://avalon/coreui/Specs/Commanding(new).mht

using System.Collections;

namespace System.Windows.Input;

public sealed class InputGestureCollection : IList
{
    private List<InputGesture> _innerGestureList;

    public InputGestureCollection()
    {
    }

    public InputGestureCollection(IList inputGestures)
    {
        if (inputGestures != null && inputGestures.Count > 0) AddRange(inputGestures);
    }

    public InputGesture this[int index]
    {
        get => _innerGestureList?[index];
        set
        {
            if (IsReadOnly)
                throw new NotSupportedException(SR.ReadOnlyInputGesturesCollection);

            EnsureList();
            _innerGestureList?[index] = value;
        }
    }


    void ICollection.CopyTo(Array array, int index)
    {
        if (_innerGestureList != null)
            ((ICollection)_innerGestureList).CopyTo(array, index);
    }

    bool IList.Contains(object key)
    {
        return Contains(key as InputGesture);
    }

    int IList.IndexOf(object value)
    {
        return value is InputGesture inputGesture ? IndexOf(inputGesture) : -1;
    }

    void IList.Insert(int index, object value)
    {
        if (IsReadOnly)
            throw new NotSupportedException(SR.ReadOnlyInputGesturesCollection);

        Insert(index, value as InputGesture);
    }

    int IList.Add(object inputGesture)
    {
        if (IsReadOnly)
            throw new NotSupportedException(SR.ReadOnlyInputGesturesCollection);

        return Add(inputGesture as InputGesture);
    }

    void IList.Remove(object inputGesture)
    {
        if (IsReadOnly)
            throw new NotSupportedException(SR.ReadOnlyInputGesturesCollection);

        Remove(inputGesture as InputGesture);
    }

    object IList.this[int index]
    {
        get => this[index];
        set
        {
            if (value is not InputGesture inputGesture)
                throw new NotSupportedException(SR.CollectionOnlyAcceptsInputGestures);

            this[index] = inputGesture;
        }
    }

    public IEnumerator GetEnumerator()
    {
        if (_innerGestureList != null)
            return _innerGestureList.GetEnumerator();

        List<InputGesture> list = new(0);
        return list.GetEnumerator();
    }

    public bool IsSynchronized
    {
        get
        {
            if (_innerGestureList != null)
                return ((IList)_innerGestureList).IsSynchronized;

            return false;
        }
    }

    public object SyncRoot => _innerGestureList != null ? ((IList)_innerGestureList).SyncRoot : this;

    public void RemoveAt(int index)
    {
        if (IsReadOnly)
            throw new NotSupportedException(SR.ReadOnlyInputGesturesCollection);

        _innerGestureList?.RemoveAt(index);
    }

    public bool IsFixedSize => IsReadOnly;

    public bool IsReadOnly { get; private set; }

    public int Count => _innerGestureList != null ? _innerGestureList.Count : 0;

    public void Clear()
    {
        if (IsReadOnly) throw new NotSupportedException(SR.ReadOnlyInputGesturesCollection);

        _innerGestureList?.Clear();
        _innerGestureList = null;
    }

    public int IndexOf(InputGesture value)
    {
        return _innerGestureList != null ? _innerGestureList.IndexOf(value) : -1;
    }

    public int Add(InputGesture inputGesture)
    {
        if (IsReadOnly) throw new NotSupportedException(SR.ReadOnlyInputGesturesCollection);

        ArgumentNullException.ThrowIfNull(inputGesture);

        EnsureList();
        _innerGestureList.Add(inputGesture);
        return 0; // ICollection.Add no longer returns the indice
    }

    public void AddRange(ICollection collection)
    {
        if (IsReadOnly) throw new NotSupportedException(SR.ReadOnlyInputGesturesCollection);

        ArgumentNullException.ThrowIfNull(collection);

        if (collection.Count > 0)
        {
            _innerGestureList ??= new List<InputGesture>(collection.Count);

            var collectionEnum = collection.GetEnumerator();
            while (collectionEnum.MoveNext())
                if (collectionEnum.Current is InputGesture inputGesture)
                    _innerGestureList.Add(inputGesture);
                else
                    throw new NotSupportedException(SR.CollectionOnlyAcceptsInputGestures);
        }
    }

    public void Insert(int index, InputGesture inputGesture)
    {
        if (IsReadOnly)
            throw new NotSupportedException(SR.ReadOnlyInputGesturesCollection);

        if (inputGesture == null)
            throw new NotSupportedException(SR.CollectionOnlyAcceptsInputGestures);

        _innerGestureList?.Insert(index, inputGesture);
    }

    public void Remove(InputGesture inputGesture)
    {
        if (IsReadOnly) throw new NotSupportedException(SR.ReadOnlyInputGesturesCollection);

        ArgumentNullException.ThrowIfNull(inputGesture);

        if (_innerGestureList != null && _innerGestureList.Contains(inputGesture))
            _innerGestureList.Remove(inputGesture);
    }

    public bool Contains(InputGesture key)
    {
        if (_innerGestureList != null && key != null) return _innerGestureList.Contains(key);
        return false;
    }

    public void CopyTo(InputGesture[] inputGestures, int index)
    {
        _innerGestureList?.CopyTo(inputGestures, index);
    }

    public void Seal()
    {
        IsReadOnly = true;
    }

    private void EnsureList()
    {
        _innerGestureList ??= new List<InputGesture>(1);
    }


    internal InputGesture FindMatch(object targetElement, InputEventArgs inputEventArgs)
    {
        for (var i = 0; i < Count; i++)
        {
            var inputGesture = this[i];
            if (inputGesture.Matches(targetElement, inputEventArgs)) return inputGesture;
        }

        return null;
    }
}