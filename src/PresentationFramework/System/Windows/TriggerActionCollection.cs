// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
* A collection of TriggerAction objects to be associated with a Trigger
*  object
*
*
\***************************************************************************/

using System.Collections;
using MS.Internal;
// IList

namespace System.Windows;

public sealed class TriggerActionCollection : IList, IList<TriggerAction>
{
    // The actual underlying storage for our TriggerActions
    private readonly List<TriggerAction> _rawList;

    // Whether we are allowing further changes to the collection

    // The event trigger that we're in
    private DependencyObject _owner;
    //  Public members

    public TriggerActionCollection()
    {
        _rawList = new List<TriggerAction>();
    }

    public TriggerActionCollection(int initialSize)
    {
        _rawList = new List<TriggerAction>(initialSize);
    }

    // The event trigger that we're in

    internal DependencyObject Owner
    {
        get => _owner;
        set
        {
            Debug.Assert(Owner == null);
            _owner = value;
        }
    }

    // Public non-type-specific properties and methods that satisfy 
    //  implementation requirements of both IList and IList<T>

    public int Count => _rawList.Count;

    public bool IsReadOnly { get; } = false;

    public void Clear()
    {
        CheckSealed();

        for (var i = _rawList.Count - 1; i >= 0; i--)
            InheritanceContextHelper.RemoveContextFromObject(_owner, _rawList[i]);

        _rawList.Clear();
    }

    public void RemoveAt(int index)
    {
        CheckSealed();
        var oldValue = _rawList[index];
        InheritanceContextHelper.RemoveContextFromObject(_owner, oldValue);
        _rawList.RemoveAt(index);
    }

    //  Object-based implementations that can be removed once Parser 
    //      has IList<T> support for strong typing.

    int IList.Add(object value)
    {
        CheckSealed();
        InheritanceContextHelper.ProvideContextForObject(_owner, value as DependencyObject);
        var index = ((IList)_rawList).Add(VerifyIsTriggerAction(value));
        return index;
    }

    bool IList.Contains(object value)
    {
        return _rawList.Contains(VerifyIsTriggerAction(value));
    }

    int IList.IndexOf(object value)
    {
        return _rawList.IndexOf(VerifyIsTriggerAction(value));
    }

    void IList.Insert(int index, object value)
    {
        Insert(index, VerifyIsTriggerAction(value));
    }

    bool IList.IsFixedSize => IsReadOnly;

    void IList.Remove(object value)
    {
        Remove(VerifyIsTriggerAction(value));
    }

    object IList.this[int index]
    {
        get => _rawList[index];
        set => this[index] = VerifyIsTriggerAction(value);
    }

    void ICollection.CopyTo(Array array, int index)
    {
        ((ICollection)_rawList).CopyTo(array, index);
    }

    object ICollection.SyncRoot => this;

    bool ICollection.IsSynchronized => false;

    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable)_rawList).GetEnumerator();
    }

    //  Strongly-typed implementations


    public void Add(TriggerAction value)
    {
        CheckSealed();
        InheritanceContextHelper.ProvideContextForObject(_owner, value);
        _rawList.Add(value);
    }


    public bool Contains(TriggerAction value)
    {
        return _rawList.Contains(value);
    }

    public void CopyTo(TriggerAction[] array, int index)
    {
        _rawList.CopyTo(array, index);
    }

    public int IndexOf(TriggerAction value)
    {
        return _rawList.IndexOf(value);
    }

    public void Insert(int index, TriggerAction value)
    {
        CheckSealed();
        InheritanceContextHelper.ProvideContextForObject(_owner, value);
        _rawList.Insert(index, value);
    }

    public bool Remove(TriggerAction value)
    {
        CheckSealed();
        InheritanceContextHelper.RemoveContextFromObject(_owner, value);
        var wasRemoved = _rawList.Remove(value);
        return wasRemoved;
    }

    public TriggerAction this[int index]
    {
        get => _rawList[index];
        set
        {
            CheckSealed();

            object oldValue = _rawList[index];
            InheritanceContextHelper.RemoveContextFromObject(Owner, oldValue as DependencyObject);
            _rawList[index] = value;
        }
    }

    [CLSCompliant(false)]
    public IEnumerator<TriggerAction> GetEnumerator()
    {
        return _rawList.GetEnumerator();
    }

    //  Internal members

    internal void Seal(TriggerBase containingTrigger)
    {
        for (var i = 0; i < _rawList.Count; i++) _rawList[i].Seal(containingTrigger);
    }

    //  Private members

    // Throw if a change is attempted at a time we're not allowing them
    private void CheckSealed()
    {
        if (IsReadOnly)
            throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "TriggerActionCollection"));
    }

    // Throw if the given object isn't a TriggerAction
    private TriggerAction VerifyIsTriggerAction(object value)
    {
        if (value is not TriggerAction action)
        {
            ArgumentNullException.ThrowIfNull(value);

            throw new ArgumentException(SR.MustBeTriggerAction);
        }

        return action;
    }
}