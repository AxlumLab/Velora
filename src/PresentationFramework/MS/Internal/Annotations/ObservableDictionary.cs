// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//     ContentLocatorPart represents a set of name/value pairs that identify a
//     piece of data within a certain context.  The names and values are
//     strings.
//
//     Spec: Simplifying Store Cache Model.doc
//

using System.Collections;
using System.ComponentModel;

namespace MS.Internal.Annotations;

internal class ObservableDictionary : IDictionary<string, string>, INotifyPropertyChanged
{
    private readonly Dictionary<string, string> _nameValues;


    public ObservableDictionary()
    {
        _nameValues = new Dictionary<string, string>();
    }


    public void Add(string key, string val)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(val);

        _nameValues.Add(key, val);
        FireDictionaryChanged();
    }

    public void Clear()
    {
        var count = _nameValues.Count;

        if (count > 0)
        {
            _nameValues.Clear();

            // Only fire changed event if the dictionary actually changed
            FireDictionaryChanged();
        }
    }

    public bool ContainsKey(string key)
    {
        return _nameValues.ContainsKey(key);
    }

    public bool Remove(string key)
    {
        var exists = _nameValues.Remove(key);

        // Only fire changed event if the key was actually removed
        if (exists) FireDictionaryChanged();

        return exists;
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return _nameValues.GetEnumerator();
    }

    public IEnumerator<KeyValuePair<string, string>> GetEnumerator()
    {
        return ((IEnumerable<KeyValuePair<string, string>>)_nameValues).GetEnumerator();
    }

    public bool TryGetValue(string key, out string value)
    {
        ArgumentNullException.ThrowIfNull(key);

        return _nameValues.TryGetValue(key, out value);
    }

    void ICollection<KeyValuePair<string, string>>.Add(KeyValuePair<string, string> pair)
    {
        ((ICollection<KeyValuePair<string, string>>)_nameValues).Add(pair);
    }

    bool ICollection<KeyValuePair<string, string>>.Contains(KeyValuePair<string, string> pair)
    {
        return ((ICollection<KeyValuePair<string, string>>)_nameValues).Contains(pair);
    }

    bool ICollection<KeyValuePair<string, string>>.Remove(KeyValuePair<string, string> pair)
    {
        return ((ICollection<KeyValuePair<string, string>>)_nameValues).Remove(pair);
    }

    void ICollection<KeyValuePair<string, string>>.CopyTo(KeyValuePair<string, string>[] target, int startIndex)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentOutOfRangeException.ThrowIfNegative(startIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(startIndex, target.Length);

        ((ICollection<KeyValuePair<string, string>>)_nameValues).CopyTo(target, startIndex);
    }


    public int Count => _nameValues.Count;

    public string this[string key]
    {
        get
        {
            ArgumentNullException.ThrowIfNull(key);

            _nameValues.TryGetValue(key, out var value);
            return value;
        }
        set
        {
            ArgumentNullException.ThrowIfNull(key);

            ArgumentNullException.ThrowIfNull(value);

            _nameValues.TryGetValue(key, out var oldValue);

            // If the new value is actually different, then we add it and fire
            // a change notification
            if (oldValue == null || oldValue != value)
            {
                _nameValues[key] = value;
                FireDictionaryChanged();
            }
        }
    }

    public bool IsReadOnly => false;

    public ICollection<string> Keys => _nameValues.Keys;

    public ICollection<string> Values => _nameValues.Values;


    public event PropertyChangedEventHandler PropertyChanged;


    private void FireDictionaryChanged()
    {
        if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs(null));
    }
}