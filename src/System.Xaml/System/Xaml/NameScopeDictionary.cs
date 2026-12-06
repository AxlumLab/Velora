// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

using System.Collections;
using System.Collections.Specialized;
using System.Windows.Markup;
using System.Xaml.MS.Impl;

namespace System.Xaml;

//
// The implementation for this class is taken directly from the source of NameScope, including the use
// of HybridDictionary to match the performance semantics of 3.0 for the time being
// Note that the IEnumerable<T> uses KeyValuePair<string, object>
// This means that we need to create KeyValuePairs on the fly
// The other option would be to just use IEnumerable (or change the HybridDictionary to Dictionary<K,V>)
// but I opted for generic usability for now since this shouldn't be a common hot path.
internal class NameScopeDictionary : INameScopeDictionary
{
    private readonly FrugalObjectList<string> _names;
    private HybridDictionary _nameMap;

    public NameScopeDictionary()
    {
    }

    public NameScopeDictionary(INameScope underlyingNameScope)
    {
        _names = new FrugalObjectList<string>();
        UnderlyingNameScope = underlyingNameScope ?? throw new ArgumentNullException(nameof(underlyingNameScope));
    }

    internal INameScope UnderlyingNameScope { get; }

    public void RegisterName(string name, object scopedElement)
    {
        ArgumentNullException.ThrowIfNull(name);

        ArgumentNullException.ThrowIfNull(scopedElement);

        if (name.Length == 0)
            throw new ArgumentException(SR.NameScopeNameNotEmptyString);

        if (!NameValidationHelper.IsValidIdentifierName(name))
            throw new ArgumentException(SR.Format(SR.NameScopeInvalidIdentifierName, name));

        if (UnderlyingNameScope is not null)
        {
            _names.Add(name);
            UnderlyingNameScope.RegisterName(name, scopedElement);
        }
        else
        {
            if (_nameMap is null)
            {
                _nameMap = new HybridDictionary();
                _nameMap[name] = scopedElement;
            }
            else
            {
                var nameContext = _nameMap[name];

                if (nameContext is null)
                    _nameMap[name] = scopedElement;
                else if (scopedElement != nameContext)
                    throw new ArgumentException(SR.Format(SR.NameScopeDuplicateNamesNotAllowed, name));
            }
        }
    }

    public void UnregisterName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        if (name.Length == 0)
            throw new ArgumentException(SR.NameScopeNameNotEmptyString);

        if (UnderlyingNameScope is not null)
        {
            UnderlyingNameScope.UnregisterName(name);
            _names.Remove(name);
        }
        else
        {
            if (_nameMap is not null && _nameMap[name] is not null)
                _nameMap.Remove(name);
            else
                throw new ArgumentException(SR.Format(SR.NameScopeNameNotFound, name));
        }
    }

    public object FindName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        if (name.Length == 0)
            throw new ArgumentException(SR.NameScopeNameNotEmptyString);

        if (UnderlyingNameScope is not null) return UnderlyingNameScope.FindName(name);

        if (_nameMap is null) return null;

        return _nameMap[name];
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    IEnumerator<KeyValuePair<string, object>> IEnumerable<KeyValuePair<string, object>>.GetEnumerator()
    {
        return new Enumerator(this);
    }

    int ICollection<KeyValuePair<string, object>>.Count => throw new NotImplementedException();

    bool ICollection<KeyValuePair<string, object>>.IsReadOnly => throw new NotImplementedException();

    void ICollection<KeyValuePair<string, object>>.Clear()
    {
        throw new NotImplementedException();
    }

    void ICollection<KeyValuePair<string, object>>.CopyTo(KeyValuePair<string, object>[] array, int arrayIndex)
    {
        throw new NotImplementedException();
    }

    bool ICollection<KeyValuePair<string, object>>.Remove(KeyValuePair<string, object> item)
    {
        throw new NotImplementedException();
    }

    void ICollection<KeyValuePair<string, object>>.Add(KeyValuePair<string, object> item)
    {
        throw new NotImplementedException();
    }

    bool ICollection<KeyValuePair<string, object>>.Contains(KeyValuePair<string, object> item)
    {
        throw new NotImplementedException();
    }


    object IDictionary<string, object>.this[string key]
    {
        get => throw new NotImplementedException();
        set => throw new NotImplementedException();
    }

    void IDictionary<string, object>.Add(string key, object value)
    {
        throw new NotImplementedException();
    }

    bool IDictionary<string, object>.ContainsKey(string key)
    {
        throw new NotImplementedException();
    }

    bool IDictionary<string, object>.Remove(string key)
    {
        throw new NotImplementedException();
    }

    bool IDictionary<string, object>.TryGetValue(string key, out object value)
    {
        throw new NotImplementedException();
    }

    ICollection<string> IDictionary<string, object>.Keys => throw new NotImplementedException();

    ICollection<object> IDictionary<string, object>.Values => throw new NotImplementedException();

    private IEnumerator<KeyValuePair<string, object>> GetEnumerator()
    {
        return new Enumerator(this);
    }

    private class Enumerator : IEnumerator<KeyValuePair<string, object>>
    {
        private readonly HybridDictionary _nameMap;
        private readonly FrugalObjectList<string> _names;
        private readonly INameScope _underlyingNameScope;
        private readonly IDictionaryEnumerator dictionaryEnumerator;
        private int index;

        public Enumerator(NameScopeDictionary nameScopeDictionary)
        {
            _nameMap = nameScopeDictionary._nameMap;
            _underlyingNameScope = nameScopeDictionary.UnderlyingNameScope;
            _names = nameScopeDictionary._names;

            if (_underlyingNameScope is not null)
            {
                index = -1;
            }
            else
            {
                if (_nameMap is not null) dictionaryEnumerator = _nameMap.GetEnumerator();
            }
        }

        public void Dispose()
        {
            GC.SuppressFinalize(this);
        }

        public KeyValuePair<string, object> Current
        {
            get
            {
                if (_underlyingNameScope is not null)
                {
                    var name = _names[index];
                    return new KeyValuePair<string, object>(name, _underlyingNameScope.FindName(name));
                }

                if (_nameMap is not null)
                    return new KeyValuePair<string, object>((string)dictionaryEnumerator.Key,
                        dictionaryEnumerator.Value);

                return default;
            }
        }

        public bool MoveNext()
        {
            if (_underlyingNameScope is not null)
            {
                if (index == _names.Count - 1) return false;

                index++;
                return true;
            }

            if (_nameMap is not null) return dictionaryEnumerator.MoveNext();

            return false;
        }

        object IEnumerator.Current => Current;

        void IEnumerator.Reset()
        {
            if (_underlyingNameScope is not null)
                index = -1;
            else
                dictionaryEnumerator.Reset();
        }
    }
}