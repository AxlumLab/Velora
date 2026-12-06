// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;

namespace System.Windows;

internal class ResourceDictionaryCollection : ObservableCollection<ResourceDictionary>
{
    private readonly ResourceDictionary _owner;

    internal ResourceDictionaryCollection(ResourceDictionary owner)
    {
        Debug.Assert(owner != null, "ResourceDictionaryCollection's owner cannot be null");

        _owner = owner;
    }


    protected override void ClearItems()
    {
        for (var i = 0; i < Count; i++) _owner.RemoveParentOwners(this[i]);

        base.ClearItems();
    }

    protected override void InsertItem(int index, ResourceDictionary item)
    {
        ArgumentNullException.ThrowIfNull(item);

        base.InsertItem(index, item);
    }

    protected override void SetItem(int index, ResourceDictionary item)
    {
        ArgumentNullException.ThrowIfNull(item);

        base.SetItem(index, item);
    }
}