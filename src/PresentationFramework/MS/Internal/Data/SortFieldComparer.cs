// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: IComparer class to sort by class property value (using reflection).
//
// See spec at IDataCollection.mht
//

using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace MS.Internal.Data;

internal class SortFieldComparer : IComparer
{
    private readonly Comparer _comparer;

    // Private Fields
    private readonly SortPropertyInfo[] _fields;
    private readonly SortDescriptionCollection _sortFields;

    internal SortFieldComparer(SortDescriptionCollection sortFields, CultureInfo culture)
    {
        _sortFields = sortFields;
        _fields = CreatePropertyInfo(_sortFields);

        // create the comparer
        _comparer = culture == null || culture == CultureInfo.InvariantCulture ? Comparer.DefaultInvariant
            : culture == CultureInfo.CurrentCulture ? Comparer.Default
            : new Comparer(culture);
    }

    internal IComparer BaseComparer => _comparer;

    public int Compare(object o1, object o2)
    {
        var result = 0;

        // compare both objects by each of the properties until property values don't match
        for (var k = 0; k < _fields.Length; ++k)
        {
            var v1 = _fields[k].GetValue(o1);
            var v2 = _fields[k].GetValue(o2);

            result = _comparer.Compare(v1, v2);
            if (_fields[k].descending)
                result = -result;

            if (result != 0)
                break;
        }

        return result;
    }

    // Helper method for sorting an ArrayList.  If the comparer is a SortFieldComparer,
    // use the cached-value approach to avoid excessive reflection.  For other
    // comparers, sort the usual way
    internal static void SortHelper(ArrayList al, IComparer comparer)
    {
        if (comparer is not SortFieldComparer sfc)
        {
            // sort the usual way
            al.Sort(comparer);
        }
        else
        {
            // Sort with cached values.
            // Step 1.  Copy the items into a list augmented with slots for
            // the cached values.
            var n = al.Count;
            var nFields = sfc._fields.Length;
            var list = new CachedValueItem[n];
            for (var i = 0; i < n; ++i) list[i].Initialize(al[i], nFields);

            // Step 2. Sort the augmented list.  The SortFieldComparer will
            // fill in the slots as necessary to perform its comparisons.
            Array.Sort(list, sfc);

            // Step 3. Copy the items back into the original list, now in
            // sorted order
            for (var i = 0; i < n; ++i) al[i] = list[i].OriginalItem;
        }
    }

    // Private Methods
    private SortPropertyInfo[] CreatePropertyInfo(SortDescriptionCollection sortFields)
    {
        var fields = new SortPropertyInfo[sortFields.Count];
        for (var k = 0; k < sortFields.Count; ++k)
        {
            PropertyPath pp;
            if (string.IsNullOrEmpty(sortFields[k].PropertyName))
                // sort by the object itself (as opposed to a property)
                pp = null;
            else
                // sort by the value of a property path, to be applied to
                // the items in the list
                pp = new PropertyPath(sortFields[k].PropertyName);

            // remember PropertyPath and direction, used when actually sorting
            fields[k].index = k;
            fields[k].info = pp;
            fields[k].descending = sortFields[k].Direction == ListSortDirection.Descending;
        }

        return fields;
    }

    // private types
    private struct SortPropertyInfo
    {
        internal int index;
        internal PropertyPath info;
        internal bool descending;

        internal object GetValue(object o)
        {
            if (o is CachedValueItem) return GetValueFromCVI((CachedValueItem)o);

            return GetValueCore(o);
        }

        private object GetValueFromCVI(CachedValueItem cvi)
        {
            var value = cvi[index];

            if (value == DependencyProperty.UnsetValue)
                // first query for this value.  Compute it and cache it.
                value = cvi[index] = GetValueCore(cvi.OriginalItem);

            return value;
        }

        private object GetValueCore(object o)
        {
            object value;
            if (info == null)
                value = o;
            else
                using (info.SetContext(o))
                {
                    value = info.GetValue();
                }

            // comparers can deal with null, but not with UnsetValue or null-variants
            if (value == DependencyProperty.UnsetValue ||
                BindingExpressionBase.IsNullValue(value))
                value = null;

            return value;
        }
    }

    private struct CachedValueItem
    {
        public object OriginalItem { get; private set; }

        public void Initialize(object item, int nFields)
        {
            OriginalItem = item;
            _values = new object[nFields];
            _values[0] = DependencyProperty.UnsetValue; // sentinel - unknown value
        }

        public object this[int index]
        {
            get => _values[index];
            set
            {
                _values[index] = value;

                // set a sentinel into the next field, so we compute it on demand
                if (++index < _values.Length) _values[index] = DependencyProperty.UnsetValue;
            }
        }

        private object[] _values; // the cached values for each sort field
    }
}