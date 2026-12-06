// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Collections;
using System.ComponentModel;
using System.Text;
using System.Windows.Markup;
using System.Windows.Media.Converters;
using MS.Internal;
using MS.Utility;

namespace System.Windows.Media;

[TypeConverter(typeof(VectorCollectionConverter))]
[ValueSerializer(typeof(VectorCollectionValueSerializer))] // Used by MarkupWriter
public sealed class VectorCollection : Freezable, IFormattable, IList, IList<Vector>
{
    private static VectorCollection s_empty;


    internal FrugalStructList<Vector> _collection;
    internal uint _version;


    public VectorCollection()
    {
        _collection = new FrugalStructList<Vector>();
    }

    public VectorCollection(int capacity)
    {
        _collection = new FrugalStructList<Vector>(capacity);
    }

    public VectorCollection(IEnumerable<Vector> collection)
    {
        // The WritePreamble and WritePostscript aren't technically necessary
        // in the constructor as of 1/20/05 but they are put here in case
        // their behavior changes at a later date

        WritePreamble();

        ArgumentNullException.ThrowIfNull(collection);


        if (collection is ICollection<Vector> icollectionOfT)
        {
            _collection = new FrugalStructList<Vector>(icollectionOfT);
        }
        else
        {
            if (collection is ICollection icollection) // an IC but not and IC<T>
            {
                _collection = new FrugalStructList<Vector>(icollection);
            }
            else // not a IC or IC<T> so fall back to the slower Add
            {
                _collection = new FrugalStructList<Vector>();

                foreach (var item in collection) _collection.Add(item);
            }
        }


        WritePostscript();
    }


    internal static VectorCollection Empty
    {
        get
        {
            if (s_empty == null)
            {
                VectorCollection collection = new();
                collection.Freeze();
                s_empty = collection;
            }

            return s_empty;
        }
    }

    string IFormattable.ToString(string format, IFormatProvider provider)
    {
        ReadPreamble();
        // Delegate to the internal method which implements all ToString calls.
        return ConvertToString(format, provider);
    }

    public void Clear()
    {
        WritePreamble();

        _collection.Clear();

        ++_version;
        WritePostscript();
    }

    public void RemoveAt(int index)
    {
        RemoveAtWithoutFiringPublicEvents(index);

        // RemoveAtWithoutFiringPublicEvents incremented the version

        WritePostscript();
    }


    public int Count
    {
        get
        {
            ReadPreamble();

            return _collection.Count;
        }
    }


    bool IList.IsReadOnly => ((ICollection<Vector>)this).IsReadOnly;

    bool IList.IsFixedSize
    {
        get
        {
            ReadPreamble();

            return IsFrozen;
        }
    }

    object IList.this[int index]
    {
        get => this[index];
        set =>
            // Forwards to typed implementation
            this[index] = Cast(value);
    }

    int IList.Add(object value)
    {
        // Forward to typed helper
        return AddHelper(Cast(value));
    }

    bool IList.Contains(object value)
    {
        if (value is Vector) return Contains((Vector)value);

        return false;
    }

    int IList.IndexOf(object value)
    {
        if (value is Vector) return IndexOf((Vector)value);

        return -1;
    }

    void IList.Insert(int index, object value)
    {
        // Forward to IList<T> Insert
        Insert(index, Cast(value));
    }

    void IList.Remove(object value)
    {
        if (value is Vector) Remove((Vector)value);
    }


    void ICollection.CopyTo(Array array, int index)
    {
        ReadPreamble();

        ArgumentNullException.ThrowIfNull(array);

        // This will not throw in the case that we are copying
        // from an empty collection.  This is consistent with the
        // BCL Collection implementations. (Windows 1587365)
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, array.Length - _collection.Count);

        if (array.Rank != 1) throw new ArgumentException(SR.Collection_BadRank);

        // Elsewhere in the collection we throw an AE when the type is
        // bad so we do it here as well to be consistent
        try
        {
            var count = _collection.Count;
            for (var i = 0; i < count; i++) array.SetValue(_collection[i], index + i);
        }
        catch (InvalidCastException e)
        {
            throw new ArgumentException(SR.Format(SR.Collection_BadDestArray, GetType().Name), e);
        }
    }

    bool ICollection.IsSynchronized
    {
        get
        {
            ReadPreamble();

            return IsFrozen || Dispatcher != null;
        }
    }

    object ICollection.SyncRoot
    {
        get
        {
            ReadPreamble();
            return this;
        }
    }


    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }


    public void Add(Vector value)
    {
        AddHelper(value);
    }

    public bool Contains(Vector value)
    {
        ReadPreamble();

        return _collection.Contains(value);
    }

    public int IndexOf(Vector value)
    {
        ReadPreamble();

        return _collection.IndexOf(value);
    }

    public void Insert(int index, Vector value)
    {
        WritePreamble();
        _collection.Insert(index, value);


        ++_version;
        WritePostscript();
    }

    public bool Remove(Vector value)
    {
        WritePreamble();
        var index = IndexOf(value);
        if (index >= 0)
        {
            // we already have index from IndexOf so instead of using Remove,
            // which will search the collection a second time, we'll use RemoveAt
            _collection.RemoveAt(index);

            ++_version;
            WritePostscript();

            return true;
        }

        // Collection_Remove returns true, calls WritePostscript,
        // increments version, and does UpdateResource if it succeeds

        return false;
    }


    public Vector this[int index]
    {
        get
        {
            ReadPreamble();

            return _collection[index];
        }
        set
        {
            WritePreamble();
            _collection[index] = value;


            ++_version;
            WritePostscript();
        }
    }

    public void CopyTo(Vector[] array, int index)
    {
        ReadPreamble();

        ArgumentNullException.ThrowIfNull(array);

        // This will not throw in the case that we are copying
        // from an empty collection.  This is consistent with the
        // BCL Collection implementations. (Windows 1587365)
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, array.Length - _collection.Count);

        _collection.CopyTo(array, index);
    }

    bool ICollection<Vector>.IsReadOnly
    {
        get
        {
            ReadPreamble();

            return IsFrozen;
        }
    }

    IEnumerator<Vector> IEnumerable<Vector>.GetEnumerator()
    {
        return GetEnumerator();
    }


    public new VectorCollection Clone()
    {
        return (VectorCollection)base.Clone();
    }

    public new VectorCollection CloneCurrentValue()
    {
        return (VectorCollection)base.CloneCurrentValue();
    }


    internal void RemoveAtWithoutFiringPublicEvents(int index)
    {
        WritePreamble();
        _collection.RemoveAt(index);


        ++_version;

        // No WritePostScript to avoid firing the Changed event.
    }


    public Enumerator GetEnumerator()
    {
        ReadPreamble();

        return new Enumerator(this);
    }

    internal Vector Internal_GetItem(int i)
    {
        return _collection[i];
    }


    private Vector Cast(object value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (value is not Vector)
            throw new ArgumentException(
                SR.Format(SR.Collection_BadType, GetType().Name, value.GetType().Name, "Vector"));

        return (Vector)value;
    }

    // IList.Add returns int and IList<T>.Add does not. This
    // is called by both Adds and IList<T>'s just ignores the
    // integer
    private int AddHelper(Vector value)
    {
        var index = AddWithoutFiringPublicEvents(value);

        // AddAtWithoutFiringPublicEvents incremented the version

        WritePostscript();

        return index;
    }

    internal int AddWithoutFiringPublicEvents(Vector value)
    {
        var index = -1;


        WritePreamble();
        index = _collection.Add(value);


        ++_version;

        // No WritePostScript to avoid firing the Changed event.

        return index;
    }


    protected override Freezable CreateInstanceCore()
    {
        return new VectorCollection();
    }

    protected override void CloneCore(Freezable source)
    {
        var sourceVectorCollection = (VectorCollection)source;

        base.CloneCore(source);

        var count = sourceVectorCollection._collection.Count;

        _collection = new FrugalStructList<Vector>(count);

        for (var i = 0; i < count; i++) _collection.Add(sourceVectorCollection._collection[i]);
    }

    protected override void CloneCurrentValueCore(Freezable source)
    {
        var sourceVectorCollection = (VectorCollection)source;

        base.CloneCurrentValueCore(source);

        var count = sourceVectorCollection._collection.Count;

        _collection = new FrugalStructList<Vector>(count);

        for (var i = 0; i < count; i++) _collection.Add(sourceVectorCollection._collection[i]);
    }

    protected override void GetAsFrozenCore(Freezable source)
    {
        var sourceVectorCollection = (VectorCollection)source;

        base.GetAsFrozenCore(source);

        var count = sourceVectorCollection._collection.Count;

        _collection = new FrugalStructList<Vector>(count);

        for (var i = 0; i < count; i++) _collection.Add(sourceVectorCollection._collection[i]);
    }

    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        var sourceVectorCollection = (VectorCollection)source;

        base.GetCurrentValueAsFrozenCore(source);

        var count = sourceVectorCollection._collection.Count;

        _collection = new FrugalStructList<Vector>(count);

        for (var i = 0; i < count; i++) _collection.Add(sourceVectorCollection._collection[i]);
    }


    public override string ToString()
    {
        ReadPreamble();
        // Delegate to the internal method which implements all ToString calls.
        return ConvertToString(null /* format string */, null /* format provider */);
    }

    public string ToString(IFormatProvider provider)
    {
        ReadPreamble();
        // Delegate to the internal method which implements all ToString calls.
        return ConvertToString(null /* format string */, provider);
    }

    internal string ConvertToString(string format, IFormatProvider provider)
    {
        if (_collection.Count == 0) return string.Empty;

        StringBuilder str = new();

        // Consider using this separator
        // Helper to get the numeric list separator for a given culture.
        // char separator = MS.Internal.TokenizerHelper.GetNumericListSeparator(provider);

        for (var i = 0; i < _collection.Count; i++)
        {
            str.AppendFormat(
                provider,
                "{0:" + format + "}",
                _collection[i]);

            if (i != _collection.Count - 1) str.Append(' ');
        }

        return str.ToString();
    }

    public static VectorCollection Parse(string source)
    {
        IFormatProvider formatProvider = Markup.TypeConverterHelper.InvariantEnglishUS;

        TokenizerHelper th = new(source, formatProvider);
        VectorCollection resource = new();

        Vector value;

        while (th.NextToken())
        {
            value = new Vector(
                Convert.ToDouble(th.GetCurrentToken(), formatProvider),
                Convert.ToDouble(th.NextTokenRequired(), formatProvider));

            resource.Add(value);
        }

        return resource;
    }


    public struct Enumerator : IEnumerator, IEnumerator<Vector>
    {
        internal Enumerator(VectorCollection list)
        {
            Debug.Assert(list != null, "list may not be null.");

            _list = list;
            _version = list._version;
            _index = -1;
            _current = default;
        }


        void IDisposable.Dispose()
        {
        }

        public bool MoveNext()
        {
            _list.ReadPreamble();

            if (_version == _list._version)
            {
                if (_index > -2 && _index < _list._collection.Count - 1)
                {
                    _current = _list._collection[++_index];
                    return true;
                }

                _index = -2; // -2 indicates "past the end"
                return false;
            }

            throw new InvalidOperationException(SR.Enumerator_CollectionChanged);
        }

        public void Reset()
        {
            _list.ReadPreamble();

            if (_version == _list._version)
                _index = -1;
            else
                throw new InvalidOperationException(SR.Enumerator_CollectionChanged);
        }


        object IEnumerator.Current => Current;

        public Vector Current
        {
            get
            {
                if (_index > -1) return _current;

                if (_index == -1) throw new InvalidOperationException(SR.Enumerator_NotStarted);

                Debug.Assert(_index == -2, "expected -2, got " + _index + "\n");
                throw new InvalidOperationException(SR.Enumerator_ReachedEnd);
            }
        }


        private Vector _current;
        private readonly VectorCollection _list;
        private readonly uint _version;
        private int _index;
    }
}