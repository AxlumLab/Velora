// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Markup;
using SC = System.Collections;

namespace System.Windows.Media;

public sealed class LanguageSpecificStringDictionary : IDictionary<XmlLanguage, string>, SC.IDictionary
{
    private readonly IDictionary<XmlLanguage, string> _innerDictionary;

    internal LanguageSpecificStringDictionary(IDictionary<XmlLanguage, string> innerDictionary)
    {
        _innerDictionary = innerDictionary;
    }

    SC.IDictionaryEnumerator SC.IDictionary.GetEnumerator()
    {
        return new EntryEnumerator(_innerDictionary);
    }

    bool SC.ICollection.IsSynchronized => false;

    object SC.ICollection.SyncRoot => _innerDictionary;

    void SC.ICollection.CopyTo(Array array, int index)
    {
        ArgumentNullException.ThrowIfNull(array);

        ArgumentOutOfRangeException.ThrowIfNegative(index);

        if (index >= array.Length)
            throw new ArgumentException(SR.Format(SR.Collection_CopyTo_IndexGreaterThanOrEqualToArrayLength, "index",
                "array"));

        if (_innerDictionary.Count > array.Length - index)
            throw new ArgumentException(SR.Format(SR.Collection_CopyTo_NumberOfElementsExceedsArrayLength, index,
                "array"));

        if (array is SC.DictionaryEntry[] typedArray)
        {
            // it's an array of the exact type
            foreach (var item in _innerDictionary) typedArray[index++] = new SC.DictionaryEntry(item.Key, item.Value);
        }
        else
        {
            // it's an array of some other type, e.g., object[]; make sure it's one dimensional
            if (array.Rank != 1)
                throw new ArgumentException(SR.Collection_CopyTo_ArrayCannotBeMultidimensional);

            // make sure the element type is compatible
            var elementType = array.GetType().GetElementType();
            if (!elementType.IsAssignableFrom(typeof(SC.DictionaryEntry)))
                throw new ArgumentException(SR.Format(SR.CannotConvertType, typeof(SC.DictionaryEntry), elementType));

            foreach (var item in _innerDictionary)
                array.SetValue(new SC.DictionaryEntry(item.Key, item.Value), index++);
        }
    }

    bool SC.IDictionary.IsFixedSize => false;

    object SC.IDictionary.this[object key]
    {
        get
        {
            var language = TryConvertKey(key);
            if (language == null)
                return null;

            return _innerDictionary[language];
        }

        set => _innerDictionary[ConvertKey(key)] = ConvertValue(value);
    }

    SC.ICollection SC.IDictionary.Keys => new KeyCollection(_innerDictionary);

    SC.ICollection SC.IDictionary.Values => new ValueCollection(_innerDictionary);

    void SC.IDictionary.Add(object key, object value)
    {
        _innerDictionary.Add(ConvertKey(key), ConvertValue(value));
    }

    bool SC.IDictionary.Contains(object key)
    {
        var language = TryConvertKey(key);
        if (language == null)
            return false;

        return _innerDictionary.ContainsKey(language);
    }

    void SC.IDictionary.Remove(object key)
    {
        var language = TryConvertKey(key);
        if (language != null)
            _innerDictionary.Remove(language);
    }


    [CLSCompliant(false)]
    public IEnumerator<KeyValuePair<XmlLanguage, string>> GetEnumerator()
    {
        return _innerDictionary.GetEnumerator();
    }

    SC.IEnumerator SC.IEnumerable.GetEnumerator()
    {
        return new EntryEnumerator(_innerDictionary);
    }

    public bool TryGetValue(XmlLanguage key, out string value)
    {
        return _innerDictionary.TryGetValue(key, out value);
    }


    public int Count => _innerDictionary.Count;

    public bool IsReadOnly => _innerDictionary.IsReadOnly;

    [CLSCompliant(false)]
    public void Add(KeyValuePair<XmlLanguage, string> item)
    {
        Add(item.Key, item.Value);
    }

    public void Clear()
    {
        _innerDictionary.Clear();
    }

    [CLSCompliant(false)]
    public bool Contains(KeyValuePair<XmlLanguage, string> item)
    {
        return _innerDictionary.Contains(item);
    }

    [CLSCompliant(false)]
    public void CopyTo(KeyValuePair<XmlLanguage, string>[] array, int index)
    {
        ArgumentNullException.ThrowIfNull(array);

        ArgumentOutOfRangeException.ThrowIfNegative(index);

        if (index >= array.Length)
            throw new ArgumentException(SR.Format(SR.Collection_CopyTo_IndexGreaterThanOrEqualToArrayLength, "index",
                "array"));

        if (_innerDictionary.Count > array.Length - index)
            throw new ArgumentException(SR.Format(SR.Collection_CopyTo_NumberOfElementsExceedsArrayLength, index,
                "array"));

        _innerDictionary.CopyTo(array, index);
    }

    [CLSCompliant(false)]
    public bool Remove(KeyValuePair<XmlLanguage, string> item)
    {
        return _innerDictionary.Remove(item);
    }


    public void Add(XmlLanguage key, string value)
    {
        _innerDictionary.Add(key, ValidateValue(value));
    }

    public bool ContainsKey(XmlLanguage key)
    {
        return _innerDictionary.ContainsKey(key);
    }

    public bool Remove(XmlLanguage key)
    {
        return _innerDictionary.Remove(key);
    }

    public string this[XmlLanguage key]
    {
        get => _innerDictionary[key];
        set => _innerDictionary[key] = ValidateValue(value);
    }

    [CLSCompliant(false)] public ICollection<XmlLanguage> Keys => _innerDictionary.Keys;

    [CLSCompliant(false)] public ICollection<string> Values => _innerDictionary.Values;


    // make sure value is not null
    private string ValidateValue(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return value;
    }

    // make sure value is a string, and throw exception on failure
    private string ConvertValue(object value)
    {
        if (value is not string s)
        {
            ArgumentNullException.ThrowIfNull(value);

            throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, value.GetType(), typeof(string)),
                nameof(value));
        }

        return s;
    }

    // Convert a key to an XmlLanguage, and throw exception on failure
    private XmlLanguage ConvertKey(object key)
    {
        var language = TryConvertKey(key);
        if (language == null)
        {
            ArgumentNullException.ThrowIfNull(key);

            throw new ArgumentException(SR.Format(SR.CannotConvertType, key.GetType(), typeof(XmlLanguage)),
                nameof(key));
        }

        return language;
    }

    // Convert a key to an XmlLanguage, and return null on failure
    private XmlLanguage TryConvertKey(object key)
    {
        if (key is XmlLanguage language)
            return language;

        if (key is string name)
            return XmlLanguage.GetLanguage(name);

        return null;
    }


    private class EntryEnumerator : SC.IDictionaryEnumerator
    {
        protected readonly IDictionary<XmlLanguage, string> _innerDictionary;
        protected IEnumerator<KeyValuePair<XmlLanguage, string>> _enumerator;

        internal EntryEnumerator(IDictionary<XmlLanguage, string> names)
        {
            _innerDictionary = names;
            _enumerator = names.GetEnumerator();
        }

        public bool MoveNext()
        {
            return _enumerator.MoveNext();
        }

        public void Reset()
        {
            // IDictionary<K,T> doesn't have a Reset() method so just create
            // a new enumerator.
            _enumerator = _innerDictionary.GetEnumerator();
        }

        // Current object in the sequence, which for an IDictionaryEnumerator
        // is expected to be a DictionaryEntry. This method is virtual because 
        // we override it in the derived KeyEnumerator and ValueEnumerator 
        // classes to return the Key and Value, respectively.
        public virtual object Current => Entry;

        public SC.DictionaryEntry Entry
        {
            get
            {
                var entry = GetCurrentEntry();
                return new SC.DictionaryEntry(entry.Key, entry.Value);
            }
        }

        public object Key => GetCurrentEntry().Key;

        public object Value => GetCurrentEntry().Value;

        private KeyValuePair<XmlLanguage, string> GetCurrentEntry()
        {
            // Get the key-value pair from the generic IDictionary.
            var entry = _enumerator.Current;

            // If there is no current item a non-generic IEnumerator should throw an exception,
            // but a generic IEnumerator<T> is not required to. Therefore we need to check for
            // this case here by checking for a null Key.
            if (entry.Key == null)
                throw new InvalidOperationException(SR.Enumerator_VerifyContext);

            return entry;
        }
    }

    private abstract class BaseCollection : SC.ICollection
    {
        protected readonly IDictionary<XmlLanguage, string> _innerDictionary;

        internal BaseCollection(IDictionary<XmlLanguage, string> names)
        {
            _innerDictionary = names;
        }

        public int Count => _innerDictionary.Count;

        public void CopyTo(Array array, int index)
        {
            foreach (var obj in this) array.SetValue(obj, index++);
        }

        public bool IsSynchronized => false;

        public object SyncRoot => _innerDictionary;

        public abstract SC.IEnumerator GetEnumerator();
    }

    private class KeyCollection : BaseCollection
    {
        internal KeyCollection(IDictionary<XmlLanguage, string> names) : base(names)
        {
        }

        public override SC.IEnumerator GetEnumerator()
        {
            return new KeyEnumerator(_innerDictionary);
        }

        // The enumerator the Keys collection is identical to the enumerator for the
        // dictionary itself except that Current is overridden to return Key instead 
        // of Entry.
        private class KeyEnumerator : EntryEnumerator
        {
            internal KeyEnumerator(IDictionary<XmlLanguage, string> names) : base(names)
            {
            }

            public override object Current => Key;
        }
    }

    private class ValueCollection : BaseCollection
    {
        internal ValueCollection(IDictionary<XmlLanguage, string> names)
            : base(names)
        {
        }

        public override SC.IEnumerator GetEnumerator()
        {
            return new ValueEnumerator(_innerDictionary);
        }

        // The enumerator the Values collection is identical to the enumerator for the
        // dictionary itself except that Current is overridden to return Value instead
        // of Entry.
        private class ValueEnumerator : EntryEnumerator
        {
            internal ValueEnumerator(IDictionary<XmlLanguage, string> names) : base(names)
            {
            }

            public override object Current => Value;
        }
    }
}