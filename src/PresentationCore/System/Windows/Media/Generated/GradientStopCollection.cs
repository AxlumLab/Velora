// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Collections;
using System.Text;
using System.Windows.Media.Animation;
using MS.Internal;
using MS.Utility;

namespace System.Windows.Media;

public sealed class GradientStopCollection : Animatable, IFormattable, IList, IList<GradientStop>
{
    private static GradientStopCollection s_empty;


    internal FrugalStructList<GradientStop> _collection;
    internal uint _version;


    public GradientStopCollection()
    {
        _collection = new FrugalStructList<GradientStop>();
    }

    public GradientStopCollection(int capacity)
    {
        _collection = new FrugalStructList<GradientStop>(capacity);
    }

    public GradientStopCollection(IEnumerable<GradientStop> collection)
    {
        // The WritePreamble and WritePostscript aren't technically necessary
        // in the constructor as of 1/20/05 but they are put here in case
        // their behavior changes at a later date

        WritePreamble();

        ArgumentNullException.ThrowIfNull(collection);

        var needsItemValidation = true;

        if (collection is ICollection<GradientStop> icollectionOfT)
        {
            _collection = new FrugalStructList<GradientStop>(icollectionOfT);
        }
        else
        {
            if (collection is ICollection icollection) // an IC but not and IC<T>
            {
                _collection = new FrugalStructList<GradientStop>(icollection);
            }
            else // not a IC or IC<T> so fall back to the slower Add
            {
                _collection = new FrugalStructList<GradientStop>();

                foreach (var item in collection)
                {
                    if (item == null) throw new ArgumentException(SR.Collection_NoNull);
                    var newValue = item;
                    OnFreezablePropertyChanged( /* oldValue = */ null, newValue);
                    _collection.Add(newValue);
                }

                needsItemValidation = false;
            }
        }

        if (needsItemValidation)
            foreach (var item in collection)
            {
                if (item == null) throw new ArgumentException(SR.Collection_NoNull);
                OnFreezablePropertyChanged( /* oldValue = */null, item);
            }


        WritePostscript();
    }


    internal static GradientStopCollection Empty
    {
        get
        {
            if (s_empty == null)
            {
                GradientStopCollection collection = new();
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

        for (var i = _collection.Count - 1; i >= 0; i--)
            OnFreezablePropertyChanged( /* oldValue = */_collection[i], /* newValue = */ null);

        _collection.Clear();

        Debug.Assert(_collection.Count == 0);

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


    bool IList.IsReadOnly => ((ICollection<GradientStop>)this).IsReadOnly;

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
        return Contains(value as GradientStop);
    }

    int IList.IndexOf(object value)
    {
        return IndexOf(value as GradientStop);
    }

    void IList.Insert(int index, object value)
    {
        // Forward to IList<T> Insert
        Insert(index, Cast(value));
    }

    void IList.Remove(object value)
    {
        Remove(value as GradientStop);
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


    public void Add(GradientStop value)
    {
        AddHelper(value);
    }

    public bool Contains(GradientStop value)
    {
        ReadPreamble();

        return _collection.Contains(value);
    }

    public int IndexOf(GradientStop value)
    {
        ReadPreamble();

        return _collection.IndexOf(value);
    }

    public void Insert(int index, GradientStop value)
    {
        if (value == null) throw new ArgumentException(SR.Collection_NoNull);

        WritePreamble();

        OnFreezablePropertyChanged( /* oldValue = */ null, /* newValue = */ value);

        _collection.Insert(index, value);


        ++_version;
        WritePostscript();
    }

    public bool Remove(GradientStop value)
    {
        WritePreamble();

        // By design collections "succeed silently" if you attempt to remove an item
        // not in the collection.  Therefore we need to first verify the old value exists
        // before calling OnFreezablePropertyChanged.  Since we already need to locate
        // the item in the collection we keep the index and use RemoveAt(...) to do
        // the work.  (Windows OS #1016178)

        // We use the public IndexOf to guard our UIContext since OnFreezablePropertyChanged
        // is only called conditionally.  IList.IndexOf returns -1 if the value is not found.
        var index = IndexOf(value);

        if (index >= 0)
        {
            var oldValue = _collection[index];

            OnFreezablePropertyChanged(oldValue, null);

            _collection.RemoveAt(index);


            ++_version;
            WritePostscript();

            return true;
        }

        // Collection_Remove returns true, calls WritePostscript,
        // increments version, and does UpdateResource if it succeeds

        return false;
    }


    public GradientStop this[int index]
    {
        get
        {
            ReadPreamble();

            return _collection[index];
        }
        set
        {
            if (value == null) throw new ArgumentException(SR.Collection_NoNull);

            WritePreamble();

            if (!ReferenceEquals(_collection[index], value))
            {
                var oldValue = _collection[index];
                OnFreezablePropertyChanged(oldValue, value);

                _collection[index] = value;
            }


            ++_version;
            WritePostscript();
        }
    }

    public void CopyTo(GradientStop[] array, int index)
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

    bool ICollection<GradientStop>.IsReadOnly
    {
        get
        {
            ReadPreamble();

            return IsFrozen;
        }
    }

    IEnumerator<GradientStop> IEnumerable<GradientStop>.GetEnumerator()
    {
        return GetEnumerator();
    }


    public new GradientStopCollection Clone()
    {
        return (GradientStopCollection)base.Clone();
    }

    public new GradientStopCollection CloneCurrentValue()
    {
        return (GradientStopCollection)base.CloneCurrentValue();
    }


    internal void RemoveAtWithoutFiringPublicEvents(int index)
    {
        WritePreamble();

        var oldValue = _collection[index];

        OnFreezablePropertyChanged(oldValue, null);

        _collection.RemoveAt(index);


        ++_version;

        // No WritePostScript to avoid firing the Changed event.
    }


    public Enumerator GetEnumerator()
    {
        ReadPreamble();

        return new Enumerator(this);
    }

    internal GradientStop Internal_GetItem(int i)
    {
        return _collection[i];
    }

    internal override void OnInheritanceContextChangedCore(EventArgs args)
    {
        base.OnInheritanceContextChangedCore(args);

        for (var i = 0; i < Count; i++)
        {
            DependencyObject inheritanceChild = _collection[i];
            if (inheritanceChild != null && inheritanceChild.InheritanceContext == this)
                inheritanceChild.OnInheritanceContextChanged(args);
        }
    }


    private GradientStop Cast(object value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (value is not GradientStop)
            throw new ArgumentException(SR.Format(SR.Collection_BadType, GetType().Name, value.GetType().Name,
                "GradientStop"));

        return (GradientStop)value;
    }

    // IList.Add returns int and IList<T>.Add does not. This
    // is called by both Adds and IList<T>'s just ignores the
    // integer
    private int AddHelper(GradientStop value)
    {
        var index = AddWithoutFiringPublicEvents(value);

        // AddAtWithoutFiringPublicEvents incremented the version

        WritePostscript();

        return index;
    }

    internal int AddWithoutFiringPublicEvents(GradientStop value)
    {
        var index = -1;

        if (value == null) throw new ArgumentException(SR.Collection_NoNull);
        WritePreamble();
        var newValue = value;
        OnFreezablePropertyChanged( /* oldValue = */ null, newValue);
        index = _collection.Add(newValue);


        ++_version;

        // No WritePostScript to avoid firing the Changed event.

        return index;
    }


    protected override Freezable CreateInstanceCore()
    {
        return new GradientStopCollection();
    }

    protected override void CloneCore(Freezable source)
    {
        var sourceGradientStopCollection = (GradientStopCollection)source;

        base.CloneCore(source);

        var count = sourceGradientStopCollection._collection.Count;

        _collection = new FrugalStructList<GradientStop>(count);

        for (var i = 0; i < count; i++)
        {
            var newValue = sourceGradientStopCollection._collection[i].Clone();
            OnFreezablePropertyChanged( /* oldValue = */ null, newValue);
            _collection.Add(newValue);
        }
    }

    protected override void CloneCurrentValueCore(Freezable source)
    {
        var sourceGradientStopCollection = (GradientStopCollection)source;

        base.CloneCurrentValueCore(source);

        var count = sourceGradientStopCollection._collection.Count;

        _collection = new FrugalStructList<GradientStop>(count);

        for (var i = 0; i < count; i++)
        {
            var newValue = sourceGradientStopCollection._collection[i].CloneCurrentValue();
            OnFreezablePropertyChanged( /* oldValue = */ null, newValue);
            _collection.Add(newValue);
        }
    }

    protected override void GetAsFrozenCore(Freezable source)
    {
        var sourceGradientStopCollection = (GradientStopCollection)source;

        base.GetAsFrozenCore(source);

        var count = sourceGradientStopCollection._collection.Count;

        _collection = new FrugalStructList<GradientStop>(count);

        for (var i = 0; i < count; i++)
        {
            var newValue = (GradientStop)sourceGradientStopCollection._collection[i].GetAsFrozen();
            OnFreezablePropertyChanged( /* oldValue = */ null, newValue);
            _collection.Add(newValue);
        }
    }

    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        var sourceGradientStopCollection = (GradientStopCollection)source;

        base.GetCurrentValueAsFrozenCore(source);

        var count = sourceGradientStopCollection._collection.Count;

        _collection = new FrugalStructList<GradientStop>(count);

        for (var i = 0; i < count; i++)
        {
            var newValue = (GradientStop)sourceGradientStopCollection._collection[i].GetCurrentValueAsFrozen();
            OnFreezablePropertyChanged( /* oldValue = */ null, newValue);
            _collection.Add(newValue);
        }
    }

    protected override bool FreezeCore(bool isChecking)
    {
        var canFreeze = base.FreezeCore(isChecking);

        var count = _collection.Count;
        for (var i = 0; i < count && canFreeze; i++) canFreeze &= Freeze(_collection[i], isChecking);

        return canFreeze;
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

    public static GradientStopCollection Parse(string source)
    {
        IFormatProvider formatProvider = Markup.TypeConverterHelper.InvariantEnglishUS;

        TokenizerHelper th = new(source, formatProvider);
        GradientStopCollection resource = new();

        GradientStop value;

        while (th.NextToken())
        {
            value = new GradientStop(
                Parsers.ParseColor(th.GetCurrentToken(), formatProvider),
                Convert.ToDouble(th.NextTokenRequired(), formatProvider));

            resource.Add(value);
        }

        return resource;
    }


    public struct Enumerator : IEnumerator, IEnumerator<GradientStop>
    {
        internal Enumerator(GradientStopCollection list)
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

        public GradientStop Current
        {
            get
            {
                if (_index > -1) return _current;

                if (_index == -1) throw new InvalidOperationException(SR.Enumerator_NotStarted);

                Debug.Assert(_index == -2, "expected -2, got " + _index + "\n");
                throw new InvalidOperationException(SR.Enumerator_ReachedEnd);
            }
        }


        private GradientStop _current;
        private readonly GradientStopCollection _list;
        private readonly uint _version;
        private int _index;
    }
}