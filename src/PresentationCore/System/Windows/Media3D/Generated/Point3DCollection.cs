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
using System.Windows.Media.Media3D.Converters;
using MS.Internal;
using MS.Utility;

namespace System.Windows.Media.Media3D;

[TypeConverter(typeof(Point3DCollectionConverter))]
[ValueSerializer(typeof(Point3DCollectionValueSerializer))] // Used by MarkupWriter
public sealed partial class Point3DCollection : Freezable, IFormattable, IList, IList<Point3D>
{
    private static Point3DCollection s_empty;


    internal FrugalStructList<Point3D> _collection;
    internal uint _version;


    public Point3DCollection()
    {
        _collection = new FrugalStructList<Point3D>();
    }

    public Point3DCollection(int capacity)
    {
        _collection = new FrugalStructList<Point3D>(capacity);
    }

    public Point3DCollection(IEnumerable<Point3D> collection)
    {
        // The WritePreamble and WritePostscript aren't technically necessary
        // in the constructor as of 1/20/05 but they are put here in case
        // their behavior changes at a later date

        WritePreamble();

        ArgumentNullException.ThrowIfNull(collection);


        if (collection is ICollection<Point3D> icollectionOfT)
        {
            _collection = new FrugalStructList<Point3D>(icollectionOfT);
        }
        else
        {
            if (collection is ICollection icollection) // an IC but not and IC<T>
            {
                _collection = new FrugalStructList<Point3D>(icollection);
            }
            else // not a IC or IC<T> so fall back to the slower Add
            {
                _collection = new FrugalStructList<Point3D>();

                foreach (var item in collection) _collection.Add(item);
            }
        }


        WritePostscript();
    }


    internal static Point3DCollection Empty
    {
        get
        {
            if (s_empty == null)
            {
                Point3DCollection collection = new();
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


    bool IList.IsReadOnly => ((ICollection<Point3D>)this).IsReadOnly;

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
        if (value is Point3D) return Contains((Point3D)value);

        return false;
    }

    int IList.IndexOf(object value)
    {
        if (value is Point3D) return IndexOf((Point3D)value);

        return -1;
    }

    void IList.Insert(int index, object value)
    {
        // Forward to IList<T> Insert
        Insert(index, Cast(value));
    }

    void IList.Remove(object value)
    {
        if (value is Point3D) Remove((Point3D)value);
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


    public void Add(Point3D value)
    {
        AddHelper(value);
    }

    public bool Contains(Point3D value)
    {
        ReadPreamble();

        return _collection.Contains(value);
    }

    public int IndexOf(Point3D value)
    {
        ReadPreamble();

        return _collection.IndexOf(value);
    }

    public void Insert(int index, Point3D value)
    {
        WritePreamble();
        _collection.Insert(index, value);


        ++_version;
        WritePostscript();
    }

    public bool Remove(Point3D value)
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


    public Point3D this[int index]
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

    public void CopyTo(Point3D[] array, int index)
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

    bool ICollection<Point3D>.IsReadOnly
    {
        get
        {
            ReadPreamble();

            return IsFrozen;
        }
    }

    IEnumerator<Point3D> IEnumerable<Point3D>.GetEnumerator()
    {
        return GetEnumerator();
    }


    public new Point3DCollection Clone()
    {
        return (Point3DCollection)base.Clone();
    }

    public new Point3DCollection CloneCurrentValue()
    {
        return (Point3DCollection)base.CloneCurrentValue();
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

    internal Point3D Internal_GetItem(int i)
    {
        return _collection[i];
    }


    private Point3D Cast(object value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (value is not Point3D)
            throw new ArgumentException(SR.Format(SR.Collection_BadType, GetType().Name, value.GetType().Name,
                "Point3D"));

        return (Point3D)value;
    }

    // IList.Add returns int and IList<T>.Add does not. This
    // is called by both Adds and IList<T>'s just ignores the
    // integer
    private int AddHelper(Point3D value)
    {
        var index = AddWithoutFiringPublicEvents(value);

        // AddAtWithoutFiringPublicEvents incremented the version

        WritePostscript();

        return index;
    }

    internal int AddWithoutFiringPublicEvents(Point3D value)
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
        return new Point3DCollection();
    }

    protected override void CloneCore(Freezable source)
    {
        var sourcePoint3DCollection = (Point3DCollection)source;

        base.CloneCore(source);

        var count = sourcePoint3DCollection._collection.Count;

        _collection = new FrugalStructList<Point3D>(count);

        for (var i = 0; i < count; i++) _collection.Add(sourcePoint3DCollection._collection[i]);
    }

    protected override void CloneCurrentValueCore(Freezable source)
    {
        var sourcePoint3DCollection = (Point3DCollection)source;

        base.CloneCurrentValueCore(source);

        var count = sourcePoint3DCollection._collection.Count;

        _collection = new FrugalStructList<Point3D>(count);

        for (var i = 0; i < count; i++) _collection.Add(sourcePoint3DCollection._collection[i]);
    }

    protected override void GetAsFrozenCore(Freezable source)
    {
        var sourcePoint3DCollection = (Point3DCollection)source;

        base.GetAsFrozenCore(source);

        var count = sourcePoint3DCollection._collection.Count;

        _collection = new FrugalStructList<Point3D>(count);

        for (var i = 0; i < count; i++) _collection.Add(sourcePoint3DCollection._collection[i]);
    }

    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        var sourcePoint3DCollection = (Point3DCollection)source;

        base.GetCurrentValueAsFrozenCore(source);

        var count = sourcePoint3DCollection._collection.Count;

        _collection = new FrugalStructList<Point3D>(count);

        for (var i = 0; i < count; i++) _collection.Add(sourcePoint3DCollection._collection[i]);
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

    public static Point3DCollection Parse(string source)
    {
        IFormatProvider formatProvider = Markup.TypeConverterHelper.InvariantEnglishUS;

        TokenizerHelper th = new(source, formatProvider);
        Point3DCollection resource = new();

        Point3D value;

        while (th.NextToken())
        {
            value = new Point3D(
                Convert.ToDouble(th.GetCurrentToken(), formatProvider),
                Convert.ToDouble(th.NextTokenRequired(), formatProvider),
                Convert.ToDouble(th.NextTokenRequired(), formatProvider));

            resource.Add(value);
        }

        return resource;
    }


    public struct Enumerator : IEnumerator, IEnumerator<Point3D>
    {
        internal Enumerator(Point3DCollection list)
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

        public Point3D Current
        {
            get
            {
                if (_index > -1) return _current;

                if (_index == -1) throw new InvalidOperationException(SR.Enumerator_NotStarted);

                Debug.Assert(_index == -2, "expected -2, got " + _index + "\n");
                throw new InvalidOperationException(SR.Enumerator_ReachedEnd);
            }
        }


        private Point3D _current;
        private readonly Point3DCollection _list;
        private readonly uint _version;
        private int _index;
    }
}