// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls;

internal class DataGridItemAttachedStorage
{
    private Dictionary<object, Dictionary<DependencyProperty, object>> _itemStorageMap;

    public void SetValue(object item, DependencyProperty property, object value)
    {
        var map = EnsureItem(item);
        map[property] = value;
    }

    public bool TryGetValue(object item, DependencyProperty property, out object value)
    {
        value = null;

        EnsureItemStorageMap();
        if (_itemStorageMap.TryGetValue(item, out var map)) return map.TryGetValue(property, out value);

        return false;
    }

    public void ClearValue(object item, DependencyProperty property)
    {
        EnsureItemStorageMap();
        if (_itemStorageMap.TryGetValue(item, out var map)) map.Remove(property);
    }

    public void ClearItem(object item)
    {
        EnsureItemStorageMap();
        _itemStorageMap.Remove(item);
    }

    public void Clear()
    {
        _itemStorageMap = null;
    }

    private void EnsureItemStorageMap()
    {
        _itemStorageMap ??= new Dictionary<object, Dictionary<DependencyProperty, object>>();
    }

    private Dictionary<DependencyProperty, object> EnsureItem(object item)
    {
        EnsureItemStorageMap();
        if (!_itemStorageMap.TryGetValue(item, out var map))
        {
            map = new Dictionary<DependencyProperty, object>();
            _itemStorageMap[item] = map;
        }

        return map;
    }
}