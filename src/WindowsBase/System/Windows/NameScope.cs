// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
*  Used to store mapping information for names occuring
*  within the logical tree section.
*
*
\***************************************************************************/

using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Markup;
using MS.Internal;

namespace System.Windows;

[TypeForwardedFrom("PresentationFramework, Version=3.5.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35")]
public class NameScope : INameScopeDictionary
{
    public static readonly DependencyProperty NameScopeProperty
        = DependencyProperty.RegisterAttached(
            "NameScope",
            typeof(INameScope),
            typeof(NameScope));


    // This is a HybridDictionary of Name-Object maps
    private HybridDictionary _nameMap;

    public void RegisterName(string name, object scopedElement)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(scopedElement);

        if (name.Length == 0)
            throw new ArgumentException(SR.NameScopeNameNotEmptyString);

        if (!NameValidationHelper.IsValidIdentifierName(name))
            throw new ArgumentException(SR.Format(SR.NameScopeInvalidIdentifierName, name));

        if (_nameMap == null)
        {
            _nameMap = new HybridDictionary();
            _nameMap[name] = scopedElement;
        }
        else
        {
            var nameContext = _nameMap[name];
            // first time adding the Name, set it
            if (nameContext == null)
                _nameMap[name] = scopedElement;
            else if (scopedElement != nameContext)
                throw new ArgumentException(SR.Format(SR.NameScopeDuplicateNamesNotAllowed, name));
        }

        if (TraceNameScope.IsEnabled)
            TraceNameScope.TraceActivityItem(TraceNameScope.RegisterName,
                this,
                name,
                scopedElement);
    }

    public void UnregisterName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        if (name.Length == 0)
            throw new ArgumentException(SR.NameScopeNameNotEmptyString);

        if (_nameMap != null && _nameMap[name] != null)
            _nameMap.Remove(name);
        else
            throw new ArgumentException(SR.Format(SR.NameScopeNameNotFound, name));

        if (TraceNameScope.IsEnabled)
            TraceNameScope.TraceActivityItem(TraceNameScope.UnregisterName,
                this, name);
    }

    public object FindName(string name)
    {
        if (_nameMap == null || string.IsNullOrEmpty(name))
            return null;

        return _nameMap[name];
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    IEnumerator<KeyValuePair<string, object>> IEnumerable<KeyValuePair<string, object>>.GetEnumerator()
    {
        return GetEnumerator();
    }

    public int Count
    {
        get
        {
            if (_nameMap == null) return 0;
            return _nameMap.Count;
        }
    }

    public bool IsReadOnly => false;

    public void Clear()
    {
        _nameMap = null;
    }

    public void CopyTo(KeyValuePair<string, object>[] array, int arrayIndex)
    {
        if (_nameMap == null)
        {
            array = null;
            return;
        }

        foreach (DictionaryEntry entry in _nameMap)
            array[arrayIndex++] = new KeyValuePair<string, object>((string)entry.Key, entry.Value);
    }

    public bool Remove(KeyValuePair<string, object> item)
    {
        if (!Contains(item)) return false;

        if (item.Value != this[item.Key]) return false;
        return Remove(item.Key);
    }

    public void Add(KeyValuePair<string, object> item)
    {
        if (item.Key == null) throw new ArgumentException(SR.Format(SR.ReferenceIsNull, "item.Key"), nameof(item));
        if (item.Value == null) throw new ArgumentException(SR.Format(SR.ReferenceIsNull, "item.Value"), nameof(item));

        Add(item.Key, item.Value);
    }

    public bool Contains(KeyValuePair<string, object> item)
    {
        if (item.Key == null) throw new ArgumentException(SR.Format(SR.ReferenceIsNull, "item.Key"), nameof(item));
        return ContainsKey(item.Key);
    }

    public object this[string key]
    {
        get
        {
            ArgumentNullException.ThrowIfNull(key);
            return FindName(key);
        }
        set
        {
            ArgumentNullException.ThrowIfNull(key);
            ArgumentNullException.ThrowIfNull(value);

            RegisterName(key, value);
        }
    }

    public void Add(string key, object value)
    {
        ArgumentNullException.ThrowIfNull(key);

        RegisterName(key, value);
    }

    public bool ContainsKey(string key)
    {
        ArgumentNullException.ThrowIfNull(key);

        var value = FindName(key);
        return value != null;
    }

    public bool Remove(string key)
    {
        if (!ContainsKey(key)) return false;
        UnregisterName(key);
        return true;
    }

    public bool TryGetValue(string key, out object value)
    {
        if (!ContainsKey(key))
        {
            value = null;
            return false;
        }

        value = FindName(key);
        return true;
    }

    public ICollection<string> Keys
    {
        get
        {
            if (_nameMap == null) return null;

            var list = new List<string>();
            foreach (string key in _nameMap.Keys) list.Add(key);
            return list;
        }
    }

    public ICollection<object> Values
    {
        get
        {
            if (_nameMap == null) return null;

            var list = new List<object>();
            foreach (var value in _nameMap.Values) list.Add(value);
            return list;
        }
    }


    internal static INameScope NameScopeFromObject(object obj)
    {
        var nameScope = obj as INameScope;
        if (nameScope == null)
            if (obj is DependencyObject objAsDO)
                nameScope = GetNameScope(objAsDO);

        return nameScope;
    }

    public static void SetNameScope(DependencyObject dependencyObject, INameScope value)
    {
        ArgumentNullException.ThrowIfNull(dependencyObject);

        dependencyObject.SetValue(NameScopeProperty, value);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public static INameScope GetNameScope(DependencyObject dependencyObject)
    {
        ArgumentNullException.ThrowIfNull(dependencyObject);

        return (INameScope)dependencyObject.GetValue(NameScopeProperty);
    }


    private IEnumerator<KeyValuePair<string, object>> GetEnumerator()
    {
        return new Enumerator(_nameMap);
    }

    private class Enumerator : IEnumerator<KeyValuePair<string, object>>
    {
        private readonly IDictionaryEnumerator _enumerator;

        public Enumerator(HybridDictionary nameMap)
        {
            _enumerator = null;

            if (nameMap != null) _enumerator = nameMap.GetEnumerator();
        }

        public void Dispose()
        {
            GC.SuppressFinalize(this);
        }

        public KeyValuePair<string, object> Current
        {
            get
            {
                if (_enumerator == null) return default;
                return new KeyValuePair<string, object>((string)_enumerator.Key, _enumerator.Value);
            }
        }

        public bool MoveNext()
        {
            if (_enumerator == null) return false;
            return _enumerator.MoveNext();
        }

        object IEnumerator.Current => Current;

        void IEnumerator.Reset()
        {
            _enumerator?.Reset();
        }
    }
}