// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: The CommandBindingCollection class serves the purpose of Storing/Retrieving 
//                   CommandBindings.
//
//              See spec at : http://avalon/coreUI/Specs/Commanding%20--%20design.htm 

using System.Collections;

namespace System.Windows.Input;

public sealed class CommandBindingCollection : IList
{
    private List<CommandBinding> _innerCBList;

    public CommandBindingCollection()
    {
    }

    public CommandBindingCollection(IList commandBindings)
    {
        if (commandBindings is { Count: > 0 }) AddRange(commandBindings);
    }

    public CommandBinding this[int index]
    {
        get => _innerCBList?[index];
        set => _innerCBList?[index] = value;
    }


    void ICollection.CopyTo(Array array, int index)
    {
        ((ICollection)_innerCBList)?.CopyTo(array, index);
    }

    bool IList.Contains(object key)
    {
        return Contains(key as CommandBinding);
    }

    int IList.IndexOf(object value)
    {
        return value is CommandBinding commandBinding ? IndexOf(commandBinding) : -1;
    }

    void IList.Insert(int index, object value)
    {
        Insert(index, value as CommandBinding);
    }

    int IList.Add(object commandBinding)
    {
        return Add(commandBinding as CommandBinding);
    }

    void IList.Remove(object commandBinding)
    {
        Remove(commandBinding as CommandBinding);
    }

    object IList.this[int index]
    {
        get => this[index];
        set
        {
            if (value is not CommandBinding commandBinding)
                throw new NotSupportedException(SR.CollectionOnlyAcceptsCommandBindings);

            this[index] = commandBinding;
        }
    }

    public void RemoveAt(int index)
    {
        _innerCBList?.RemoveAt(index);
    }

    public bool IsFixedSize => IsReadOnly;

    public bool IsSynchronized => _innerCBList is not null && ((IList)_innerCBList).IsSynchronized;

    public object SyncRoot => this;

    public bool IsReadOnly => false;

    public int Count => _innerCBList?.Count ?? 0;

    public void Clear()
    {
        if (_innerCBList is null) return;
        _innerCBList.Clear();
        _innerCBList = null;
    }

    public IEnumerator GetEnumerator()
    {
        if (_innerCBList != null)
            return _innerCBList.GetEnumerator();

        List<CommandBinding> list = new(0);
        return list.GetEnumerator();
    }

    public int Add(CommandBinding commandBinding)
    {
        if (commandBinding != null)
        {
            _innerCBList ??= new List<CommandBinding>(1);

            _innerCBList.Add(commandBinding);
            return 0; // ICollection.Add no longer returns the indice
        }

        throw new NotSupportedException(SR.CollectionOnlyAcceptsCommandBindings);
    }

    public void AddRange(ICollection collection)
    {
        ArgumentNullException.ThrowIfNull(collection);

        if (collection.Count <= 0) return;
        _innerCBList ??= new List<CommandBinding>(collection.Count);

        var collectionEnum = collection.GetEnumerator();
        while (collectionEnum.MoveNext())
            if (collectionEnum.Current is CommandBinding cmdBinding)
                _innerCBList.Add(cmdBinding);
            else
                throw new NotSupportedException(SR.CollectionOnlyAcceptsCommandBindings);
    }

    public void Insert(int index, CommandBinding commandBinding)
    {
        if (commandBinding != null)
            _innerCBList?.Insert(index, commandBinding);
        else
            throw new NotSupportedException(SR.CollectionOnlyAcceptsCommandBindings);
    }

    public void Remove(CommandBinding commandBinding)
    {
        if (_innerCBList != null && commandBinding != null)
            _innerCBList.Remove(commandBinding);
    }

    public int IndexOf(CommandBinding value)
    {
        return _innerCBList?.IndexOf(value) ?? -1;
    }

    public bool Contains(CommandBinding commandBinding)
    {
        if (_innerCBList != null && commandBinding != null) return _innerCBList.Contains(commandBinding);
        return false;
    }

    public void CopyTo(CommandBinding[] commandBindings, int index)
    {
        _innerCBList?.CopyTo(commandBindings, index);
    }


    internal ICommand FindMatch(object targetElement, InputEventArgs inputEventArgs)
    {
        for (var i = 0; i < Count; i++)
        {
            var commandBinding = this[i];
            if (commandBinding.Command is not RoutedCommand routedCommand) continue;
            var inputGestures = routedCommand.InputGesturesInternal;
            if (inputGestures?.FindMatch(targetElement, inputEventArgs) != null) return routedCommand;
        }

        return null;
    }

    internal CommandBinding FindMatch(ICommand command, ref int index)
    {
        while (index < Count)
        {
            var commandBinding = this[index++];
            if (commandBinding.Command == command) return commandBinding;
        }

        return null;
    }
}