// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Defines BindingList object, a list of binds.
//
// Specs:       UIBind.mht
//

using System.Collections.ObjectModel;
using System.Windows.Data;
using System;
using SR = System.Windows.SR;

namespace MS.Internal.Data;

internal class BindingCollection : Collection<BindingBase>
{
    private readonly BindingCollectionChangedCallback _collectionChangedCallback;


    private readonly BindingBase _owner;

    internal BindingCollection(BindingBase owner, BindingCollectionChangedCallback callback)
    {
        Invariant.Assert(owner != null && callback != null);
        _owner = owner;
        _collectionChangedCallback = callback;
    }

    // disable default constructor
    private BindingCollection()
    {
    }


    protected override void ClearItems()
    {
        _owner.CheckSealed();
        base.ClearItems();
        OnBindingCollectionChanged();
    }

    protected override void RemoveItem(int index)
    {
        _owner.CheckSealed();
        base.RemoveItem(index);
        OnBindingCollectionChanged();
    }

    protected override void InsertItem(int index, BindingBase item)
    {
        ArgumentNullException.ThrowIfNull(item);
        ValidateItem(item);
        _owner.CheckSealed();

        base.InsertItem(index, item);
        OnBindingCollectionChanged();
    }

    protected override void SetItem(int index, BindingBase item)
    {
        ArgumentNullException.ThrowIfNull(item);
        ValidateItem(item);
        _owner.CheckSealed();

        base.SetItem(index, item);
        OnBindingCollectionChanged();
    }


    private void ValidateItem(BindingBase binding)
    {
        // for V1, we only allow Binding as an item of BindingCollection.
        if (binding is not Binding)
            throw new NotSupportedException(SR.Format(SR.BindingCollectionContainsNonBinding, binding.GetType().Name));
    }

    private void OnBindingCollectionChanged()
    {
        if (_collectionChangedCallback != null)
            _collectionChangedCallback();
    }
}

// the delegate to use for getting BindingListChanged notifications
internal delegate void BindingCollectionChangedCallback();