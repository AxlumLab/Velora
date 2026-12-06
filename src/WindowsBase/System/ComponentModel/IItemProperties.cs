// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Editing functionality for collection views.
//
// See spec at http://sharepoint/sites/wpftsv/Documents/DataGrid/DataGrid_CollectionView.mht

using System.Collections.ObjectModel;

namespace System.ComponentModel;

public interface IItemProperties
{
    ReadOnlyCollection<ItemPropertyInfo> ItemProperties { get; }
}

public class ItemPropertyInfo
{
    public ItemPropertyInfo(string name, Type type, object descriptor)
    {
        Name = name;
        PropertyType = type;
        Descriptor = descriptor;
    }

    public string Name { get; }

    public Type PropertyType { get; }

    public object Descriptor { get; }
}