// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//  Contents:  BamlLocalizationDictionary and BamlLocalizationDictionaryEnumerator
//

using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Markup.Localizer;

public sealed class BamlLocalizationDictionaryEnumerator : IDictionaryEnumerator
{
    private readonly IEnumerator _enumerator;

    internal BamlLocalizationDictionaryEnumerator(IEnumerator enumerator)
    {
        _enumerator = enumerator;
    }

    public BamlLocalizableResourceKey Key => (BamlLocalizableResourceKey)Entry.Key;

    public BamlLocalizableResource Value => (BamlLocalizableResource)Entry.Value;

    public DictionaryEntry Current => Entry;

    public bool MoveNext()
    {
        return _enumerator.MoveNext();
    }

    public void Reset()
    {
        _enumerator.Reset();
    }

    public DictionaryEntry Entry => (DictionaryEntry)_enumerator.Current;


    object IEnumerator.Current => Current;

    object IDictionaryEnumerator.Key => Key;

    object IDictionaryEnumerator.Value => Value;
}

internal readonly struct BamlLocalizationDictEnumerator
{
    private readonly BamlLocalizationDictionary _dictionary;

    public BamlLocalizationDictEnumerator(BamlLocalizationDictionary dictionary)
    {
        _dictionary = dictionary;
    }

    public Dictionary<BamlLocalizableResourceKey, BamlLocalizableResource>.Enumerator GetEnumerator()
    {
        return _dictionary.GetStructEnumerator();
    }
}

public sealed class BamlLocalizationDictionary : IDictionary
{
    private readonly Dictionary<BamlLocalizableResourceKey, BamlLocalizableResource> _dictionary;

    public BamlLocalizationDictionary()
    {
        _dictionary = new Dictionary<BamlLocalizableResourceKey, BamlLocalizableResource>();
    }

    public BamlLocalizableResourceKey RootElementKey { get; private set; }

    public BamlLocalizableResource this[BamlLocalizableResourceKey key]
    {
        get
        {
            ArgumentNullException.ThrowIfNull(key);
            return _dictionary[key];
        }
        set
        {
            ArgumentNullException.ThrowIfNull(key);
            _dictionary[key] = value;
        }
    }

    public int Count => _dictionary.Count;

    public bool IsFixedSize => false;

    public bool IsReadOnly => false;

    public ICollection Keys => ((IDictionary)_dictionary).Keys;

    public ICollection Values => ((IDictionary)_dictionary).Values;

    public void Clear()
    {
        _dictionary.Clear();
    }


    bool IDictionary.Contains(object key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return ((IDictionary)_dictionary).Contains(key);
    }

    void IDictionary.Add(object key, object value)
    {
        ArgumentNullException.ThrowIfNull(key);
        ((IDictionary)_dictionary).Add(key, value);
    }

    void IDictionary.Remove(object key)
    {
        ArgumentNullException.ThrowIfNull(key);
        ((IDictionary)_dictionary).Remove(key);
    }

    object IDictionary.this[object key]
    {
        get
        {
            ArgumentNullException.ThrowIfNull(key);
            return ((IDictionary)_dictionary)[key];
        }
        set
        {
            ArgumentNullException.ThrowIfNull(key);
            ((IDictionary)_dictionary)[key] = value;
        }
    }

    IDictionaryEnumerator IDictionary.GetEnumerator()
    {
        return GetEnumerator();
    }

    void ICollection.CopyTo(Array array, int index)
    {
        if (array != null && array.Rank != 1)
            throw new ArgumentException(SR.Format(SR.Collection_CopyTo_ArrayCannotBeMultidimensional), nameof(array));

        CopyTo(array as DictionaryEntry[], index);
    }

    int ICollection.Count => Count;

    object ICollection.SyncRoot => ((IDictionary)_dictionary).SyncRoot;

    bool ICollection.IsSynchronized => ((IDictionary)_dictionary).IsSynchronized;

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    internal Dictionary<BamlLocalizableResourceKey, BamlLocalizableResource>.Enumerator GetStructEnumerator()
    {
        return _dictionary.GetEnumerator();
    }

    public void Add(BamlLocalizableResourceKey key, BamlLocalizableResource value)
    {
        ArgumentNullException.ThrowIfNull(key);
        _dictionary.Add(key, value);
    }

    public void Remove(BamlLocalizableResourceKey key)
    {
        _dictionary.Remove(key);
    }

    public bool Contains(BamlLocalizableResourceKey key)
    {
        return _dictionary.ContainsKey(key);
    }

    internal bool TryGetValue(BamlLocalizableResourceKey key, [MaybeNullWhen(false)] out BamlLocalizableResource value)
    {
        return _dictionary.TryGetValue(key, out value);
    }

    public BamlLocalizationDictionaryEnumerator GetEnumerator()
    {
        return new BamlLocalizationDictionaryEnumerator(((IDictionary)_dictionary).GetEnumerator());
    }

    public void CopyTo(DictionaryEntry[] array, int arrayIndex)
    {
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);

        if (arrayIndex >= array.Length)
            throw new ArgumentException(
                SR.Format(SR.Collection_CopyTo_IndexGreaterThanOrEqualToArrayLength, "arrayIndex", "array"),
                nameof(arrayIndex));

        if (Count > array.Length - arrayIndex)
            throw new ArgumentException(SR.Format(SR.Collection_CopyTo_NumberOfElementsExceedsArrayLength, "arrayIndex",
                "array"));

        foreach (var pair in _dictionary)
        {
            DictionaryEntry entry = new(pair.Key, pair.Value);
            array[arrayIndex++] = entry;
        }
    }

    internal BamlLocalizationDictionary Copy()
    {
        BamlLocalizationDictionary newDictionary = new();
        foreach (var pair in _dictionary)
        {
            var resourceCopy = pair.Value == null ? null : new BamlLocalizableResource(pair.Value);

            newDictionary.Add(pair.Key, resourceCopy);
        }

        newDictionary.RootElementKey = RootElementKey;

        // return the new dictionary
        return newDictionary;
    }

    internal void SetRootElementKey(BamlLocalizableResourceKey key)
    {
        RootElementKey = key;
    }
}