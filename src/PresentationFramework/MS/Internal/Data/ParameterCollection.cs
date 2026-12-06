// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: ParameterCollection with a simple change notification callback
//              and can be made Read-Only.  Created for ObjectDataProvider.
//

using System.Collections;
using System.Collections.ObjectModel;
using System;
using SR = System.Windows.SR;
// IList
// Collection<T>

// SR

namespace MS.Internal.Data;

internal class ParameterCollection : Collection<object>, IList
{
    private readonly ParameterCollectionChanged _parametersChanged;


    public ParameterCollection(ParameterCollectionChanged parametersChanged)
    {
        _parametersChanged = parametersChanged;
    }


    protected virtual bool IsReadOnly { get; set; }

    protected bool IsFixedSize => IsReadOnly;


    bool IList.IsReadOnly => IsReadOnly;

    bool IList.IsFixedSize => IsFixedSize;


    // Methods

    protected override void ClearItems()
    {
        CheckReadOnly();
        base.ClearItems();
        OnCollectionChanged();
    }

    protected override void InsertItem(int index, object value)
    {
        CheckReadOnly();
        base.InsertItem(index, value);
        OnCollectionChanged();
    }

    protected override void RemoveItem(int index)
    {
        CheckReadOnly();
        base.RemoveItem(index);
        OnCollectionChanged();
    }

    protected override void SetItem(int index, object value)
    {
        CheckReadOnly();
        base.SetItem(index, value);
        OnCollectionChanged();
    }


    internal void SetReadOnly(bool isReadOnly)
    {
        IsReadOnly = isReadOnly;
    }

    internal void ClearInternal()
    {
        base.ClearItems();
    }


    private void CheckReadOnly()
    {
        if (IsReadOnly) throw new InvalidOperationException(SR.ObjectDataProviderParameterCollectionIsNotInUse);
    }

    private void OnCollectionChanged()
    {
        _parametersChanged(this);
    }
}

internal delegate void ParameterCollectionChanged(ParameterCollection parameters);