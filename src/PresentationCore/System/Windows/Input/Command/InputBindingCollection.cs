// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: InputBindingCollection serves the purpose of Storing/Retrieving InputBindings
//
//              See spec at : http://avalon/coreui/Specs/Commanding(new).mht

using System.Collections;
using MS.Internal;

namespace System.Windows.Input;

public sealed class InputBindingCollection : IList
{
    private readonly DependencyObject _owner;

    private List<InputBinding> _innerBindingList;

    public InputBindingCollection()
    {
    }

    public InputBindingCollection(IList inputBindings)
    {
        if (inputBindings != null && inputBindings.Count > 0) AddRange(inputBindings);
    }

    internal InputBindingCollection(DependencyObject owner)
    {
        _owner = owner;
    }

    public InputBinding this[int index]
    {
        get
        {
            if (_innerBindingList != null) return _innerBindingList[index];

            throw new ArgumentOutOfRangeException(nameof(index));
        }
        set
        {
            if (_innerBindingList != null)
            {
                InputBinding oldInputBinding = null;
                if (index >= 0 && index < _innerBindingList.Count) oldInputBinding = _innerBindingList[index];
                _innerBindingList[index] = value;
                if (oldInputBinding != null) InheritanceContextHelper.RemoveContextFromObject(_owner, oldInputBinding);
                InheritanceContextHelper.ProvideContextForObject(_owner, value);
            }
            else
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
        }
    }


    void ICollection.CopyTo(Array array, int index)
    {
        if (_innerBindingList != null) ((ICollection)_innerBindingList).CopyTo(array, index);
    }

    bool IList.Contains(object key)
    {
        return Contains(key as InputBinding);
    }

    int IList.IndexOf(object value)
    {
        return value is InputBinding inputBinding ? IndexOf(inputBinding) : -1;
    }

    void IList.Insert(int index, object value)
    {
        Insert(index, value as InputBinding);
    }

    int IList.Add(object inputBinding)
    {
        Add(inputBinding as InputBinding);
        return 0; // ICollection.Add no longer returns the indice
    }

    void IList.Remove(object inputBinding)
    {
        Remove(inputBinding as InputBinding);
    }

    object IList.this[int index]
    {
        get => this[index];
        set
        {
            if (value is not InputBinding inputBinding)
                throw new NotSupportedException(SR.CollectionOnlyAcceptsInputBindings);

            this[index] = inputBinding;
        }
    }

    public bool IsSynchronized
    {
        get
        {
            if (_innerBindingList != null)
                return ((IList)_innerBindingList).IsSynchronized;

            return false;
        }
    }

    public void RemoveAt(int index)
    {
        if (_innerBindingList != null)
        {
            InputBinding oldInputBinding = null;
            if (index >= 0 && index < _innerBindingList.Count) oldInputBinding = _innerBindingList[index];
            _innerBindingList.RemoveAt(index);
            if (oldInputBinding != null) InheritanceContextHelper.RemoveContextFromObject(_owner, oldInputBinding);
        }
    }

    public bool IsFixedSize => IsReadOnly;

    public int Count => _innerBindingList != null ? _innerBindingList.Count : 0;

    public object SyncRoot => this;

    public void Clear()
    {
        if (_innerBindingList != null)
        {
            List<InputBinding> oldInputBindings = new(_innerBindingList);
            _innerBindingList.Clear();
            _innerBindingList = null;
            foreach (var inputBinding in oldInputBindings)
                InheritanceContextHelper.RemoveContextFromObject(_owner, inputBinding);
        }
    }

    public IEnumerator GetEnumerator()
    {
        if (_innerBindingList != null)
            return _innerBindingList.GetEnumerator();

        List<InputBinding> list = new(0);
        return list.GetEnumerator();
    }

    public bool IsReadOnly { get; } = false;

    public int Add(InputBinding inputBinding)
    {
        if (inputBinding != null)
        {
            _innerBindingList ??= new List<InputBinding>(1);

            _innerBindingList.Add(inputBinding);
            InheritanceContextHelper.ProvideContextForObject(_owner, inputBinding);
            return 0; // ICollection.Add no longer returns the indice
        }

        throw new NotSupportedException(SR.CollectionOnlyAcceptsInputBindings);
    }

    public int IndexOf(InputBinding value)
    {
        return _innerBindingList != null ? _innerBindingList.IndexOf(value) : -1;
    }

    public void AddRange(ICollection collection)
    {
        ArgumentNullException.ThrowIfNull(collection);

        if (collection.Count > 0)
        {
            _innerBindingList ??= new List<InputBinding>(collection.Count);

            var collectionEnum = collection.GetEnumerator();
            while (collectionEnum.MoveNext())
                if (collectionEnum.Current is InputBinding inputBinding)
                {
                    _innerBindingList.Add(inputBinding);
                    InheritanceContextHelper.ProvideContextForObject(_owner, inputBinding);
                }
                else
                {
                    throw new NotSupportedException(SR.CollectionOnlyAcceptsInputBindings);
                }
        }
    }

    public void Insert(int index, InputBinding inputBinding)
    {
        if (inputBinding == null) throw new NotSupportedException(SR.CollectionOnlyAcceptsInputBindings);

        if (_innerBindingList != null)
        {
            _innerBindingList.Insert(index, inputBinding);
            InheritanceContextHelper.ProvideContextForObject(_owner, inputBinding);
        }
    }

    public void Remove(InputBinding inputBinding)
    {
        if (_innerBindingList != null && inputBinding != null)
            if (_innerBindingList.Remove(inputBinding))
                InheritanceContextHelper.RemoveContextFromObject(_owner, inputBinding);
    }

    public bool Contains(InputBinding key)
    {
        if (_innerBindingList != null && key != null) return _innerBindingList.Contains(key);

        return false;
    }

    public void CopyTo(InputBinding[] inputBindings, int index)
    {
        _innerBindingList?.CopyTo(inputBindings, index);
    }


    internal InputBinding FindMatch(object targetElement, InputEventArgs inputEventArgs)
    {
        for (var i = Count - 1; i >= 0; i--)
        {
            var inputBinding = this[i];
            if (inputBinding.Command != null && inputBinding.Gesture != null &&
                inputBinding.Gesture.Matches(targetElement, inputEventArgs))
                return inputBinding;
        }

        return null;
    }
}