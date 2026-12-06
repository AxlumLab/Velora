// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//   This data-structure is used
//   1. As the data that is passed around by the DescendentsWalker
//      during a resources change tree-walk.
//
//

namespace System.Windows;

internal struct ResourcesChangeInfo
{
    internal ResourcesChangeInfo(object key)
    {
        _oldDictionaries = null;
        _newDictionaries = null;
        _key = key;
        Container = null;
        _flags = 0;
    }

    internal ResourcesChangeInfo(ResourceDictionary oldDictionary, ResourceDictionary newDictionary)
    {
        _oldDictionaries = null;
        if (oldDictionary != null)
        {
            _oldDictionaries = new List<ResourceDictionary>(1);
            _oldDictionaries.Add(oldDictionary);
        }

        _newDictionaries = null;
        if (newDictionary != null)
        {
            _newDictionaries = new List<ResourceDictionary>(1);
            _newDictionaries.Add(newDictionary);
        }

        _key = null;
        Container = null;
        _flags = 0;
    }

    internal ResourcesChangeInfo(
        List<ResourceDictionary> oldDictionaries,
        List<ResourceDictionary> newDictionaries,
        bool isStyleResourcesChange,
        bool isTemplateResourcesChange,
        DependencyObject container)
    {
        _oldDictionaries = oldDictionaries;
        _newDictionaries = newDictionaries;
        _key = null;
        Container = container;
        _flags = 0;
        IsStyleResourcesChange = isStyleResourcesChange;
        IsTemplateResourcesChange = isTemplateResourcesChange;
    }


    internal static ResourcesChangeInfo ThemeChangeInfo
    {
        get
        {
            ResourcesChangeInfo info = new()
            {
                IsThemeChange = true
            };
            return info;
        }
    }

    internal static ResourcesChangeInfo TreeChangeInfo
    {
        get
        {
            ResourcesChangeInfo info = new()
            {
                IsTreeChange = true
            };
            return info;
        }
    }

    internal static ResourcesChangeInfo SysColorsOrSettingsChangeInfo
    {
        get
        {
            ResourcesChangeInfo info = new()
            {
                IsSysColorsOrSettingsChange = true
            };
            return info;
        }
    }

    internal static ResourcesChangeInfo CatastrophicDictionaryChangeInfo
    {
        get
        {
            ResourcesChangeInfo info = new()
            {
                IsCatastrophicDictionaryChange = true
            };
            return info;
        }
    }

    // This flag is used to indicate that a theme change has occured
    internal bool IsThemeChange
    {
        get => ReadPrivateFlag(PrivateFlags.IsThemeChange);
        set => WritePrivateFlag(PrivateFlags.IsThemeChange, value);
    }

    // This flag is used to indicate that a tree change has occured
    internal bool IsTreeChange
    {
        get => ReadPrivateFlag(PrivateFlags.IsTreeChange);
        set => WritePrivateFlag(PrivateFlags.IsTreeChange, value);
    }

    // This flag is used to indicate that a style has changed
    internal bool IsStyleResourcesChange
    {
        get => ReadPrivateFlag(PrivateFlags.IsStyleResourceChange);
        set => WritePrivateFlag(PrivateFlags.IsStyleResourceChange, value);
    }

    // This flag is used to indicate that this resource change was triggered from a Template change
    internal bool IsTemplateResourcesChange
    {
        get => ReadPrivateFlag(PrivateFlags.IsTemplateResourceChange);
        set => WritePrivateFlag(PrivateFlags.IsTemplateResourceChange, value);
    }

    // This flag is used to indicate that a system color or settings change has occured
    internal bool IsSysColorsOrSettingsChange
    {
        get => ReadPrivateFlag(PrivateFlags.IsSysColorsOrSettingsChange);
        set => WritePrivateFlag(PrivateFlags.IsSysColorsOrSettingsChange, value);
    }

    // This flag is used to indicate that a catastrophic dictionary change has occured
    internal bool IsCatastrophicDictionaryChange
    {
        get => ReadPrivateFlag(PrivateFlags.IsCatastrophicDictionaryChange);
        set => WritePrivateFlag(PrivateFlags.IsCatastrophicDictionaryChange, value);
    }

    // This flag is used to indicate that an implicit data template change has occured
    internal bool IsImplicitDataTemplateChange
    {
        get => ReadPrivateFlag(PrivateFlags.IsImplicitDataTemplateChange);
        set => WritePrivateFlag(PrivateFlags.IsImplicitDataTemplateChange, value);
    }

    // This flag is used to indicate if the current operation is an effective add operation
    internal bool IsResourceAddOperation => _key != null || (_newDictionaries != null && _newDictionaries.Count > 0);

    // This flag is used to indicate if the current operation is a single resource update operation
    internal bool IsIndividualResourceChange => _key != null;

    // This member is used to identify the container when a style change happens
    internal DependencyObject Container { get; }

    // Says if either the old or the new dictionaries contain the given key
    internal bool Contains(object key, bool isImplicitStyleKey)
    {
        if (IsTreeChange || IsCatastrophicDictionaryChange) return true;

        if (IsThemeChange || IsSysColorsOrSettingsChange)
            // Implicit Styles are not fetched from the Themes.
            // So we do not need to respond to theme changes.
            // This is a performance optimization.
            return !isImplicitStyleKey;

        Debug.Assert(_oldDictionaries != null || _newDictionaries != null || _key != null,
            "Must have a dictionary or a key that has changed");

        if (_key != null)
            if (Equals(_key, key))
                return true;

        if (_oldDictionaries != null)
            for (var i = 0; i < _oldDictionaries.Count; i++)
                if (_oldDictionaries[i].Contains(key))
                    return true;

        if (_newDictionaries != null)
            for (var i = 0; i < _newDictionaries.Count; i++)
                if (_newDictionaries[i].Contains(key))
                    return true;

        return false;
    }

    // determine whether this change affects implicit data templates
    internal void SetIsImplicitDataTemplateChange()
    {
        var isImplicitDataTemplateChange = IsCatastrophicDictionaryChange ||
                                           _key is DataTemplateKey;

        if (!isImplicitDataTemplateChange && _oldDictionaries != null)
            foreach (var rd in _oldDictionaries)
                if (rd.HasImplicitDataTemplates)
                {
                    isImplicitDataTemplateChange = true;
                    break;
                }

        if (!isImplicitDataTemplateChange && _newDictionaries != null)
            foreach (var rd in _newDictionaries)
                if (rd.HasImplicitDataTemplates)
                {
                    isImplicitDataTemplateChange = true;
                    break;
                }

        IsImplicitDataTemplateChange = isImplicitDataTemplateChange;
    }


    private void WritePrivateFlag(PrivateFlags bit, bool value)
    {
        if (value)
            _flags |= bit;
        else
            _flags &= ~bit;
    }

    private bool ReadPrivateFlag(PrivateFlags bit)
    {
        return (_flags & bit) != 0;
    }


    private enum PrivateFlags : byte
    {
        IsThemeChange = 0x01,
        IsTreeChange = 0x02,
        IsStyleResourceChange = 0x04,
        IsTemplateResourceChange = 0x08,
        IsSysColorsOrSettingsChange = 0x10,
        IsCatastrophicDictionaryChange = 0x20,
        IsImplicitDataTemplateChange = 0x40
    }


    private readonly List<ResourceDictionary> _oldDictionaries;
    private readonly List<ResourceDictionary> _newDictionaries;
    private readonly object _key;
    private PrivateFlags _flags;
}