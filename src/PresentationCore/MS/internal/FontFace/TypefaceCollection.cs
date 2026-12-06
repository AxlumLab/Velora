// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//  Contents:  Collection of typefaces

using System.Collections;
using System.Windows.Media;
using MS.Internal.Text.TextInterface;
using FontFamily = System.Windows.Media.FontFamily;
using FontStretch = System.Windows.FontStretch;
using FontStyle = System.Windows.FontStyle;
using FontWeight = System.Windows.FontWeight;

namespace MS.Internal.FontFace;

internal struct TypefaceCollection : ICollection<Typeface>
{
    private readonly FontFamily _fontFamily;

    // setting _family and _familyTypefaceCollection are mutually exclusive.
    private readonly Text.TextInterface.FontFamily _family;
    private readonly FamilyTypefaceCollection _familyTypefaceCollection;

    public TypefaceCollection(FontFamily fontFamily, Text.TextInterface.FontFamily family)
    {
        _fontFamily = fontFamily;
        _family = family;
        _familyTypefaceCollection = null;
    }

    public TypefaceCollection(FontFamily fontFamily, FamilyTypefaceCollection familyTypefaceCollection)
    {
        _fontFamily = fontFamily;
        _familyTypefaceCollection = familyTypefaceCollection;
        _family = null;
    }


    public void Add(Typeface item)
    {
        throw new NotSupportedException();
    }

    public void Clear()
    {
        throw new NotSupportedException();
    }

    public bool Contains(Typeface item)
    {
        foreach (var t in this)
            if (t.Equals(item))
                return true;
        return false;
    }

    public void CopyTo(Typeface[] array, int arrayIndex)
    {
        ArgumentNullException.ThrowIfNull(array);

        if (array.Rank != 1) throw new ArgumentException(SR.Collection_BadRank);

        // The extra "arrayIndex >= array.Length" check in because even if _collection.Count
        // is 0 the index is not allowed to be equal or greater than the length
        // (from the MSDN ICollection docs)
        ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(arrayIndex, array.Length);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(arrayIndex, array.Length - Count);

        foreach (var t in this) array[arrayIndex++] = t;
    }

    public int Count
    {
        get
        {
            Debug.Assert((_family != null && _familyTypefaceCollection == null) ||
                         (_familyTypefaceCollection != null && _family == null));
            if (_family != null) return checked((int)_family.Count);

            return _familyTypefaceCollection.Count;
        }
    }

    public bool IsReadOnly => true;

    public bool Remove(Typeface item)
    {
        throw new NotSupportedException();
    }


    public IEnumerator<Typeface> GetEnumerator()
    {
        return new Enumerator(this);
    }


    IEnumerator IEnumerable.GetEnumerator()
    {
        return new Enumerator(this);
    }


    private struct Enumerator : IEnumerator<Typeface>
    {
        public Enumerator(TypefaceCollection typefaceCollection)
        {
            _typefaceCollection = typefaceCollection;

            Debug.Assert((typefaceCollection._family != null && typefaceCollection._familyTypefaceCollection == null)
                         || (typefaceCollection._familyTypefaceCollection != null &&
                             typefaceCollection._family == null));
            if (typefaceCollection._family != null)
            {
                _familyEnumerator = typefaceCollection._family.GetEnumerator();
                _familyTypefaceEnumerator = null;
            }
            else
            {
                _familyTypefaceEnumerator = typefaceCollection._familyTypefaceCollection.GetEnumerator();
                _familyEnumerator = null;
            }
        }


        public Typeface Current
        {
            get
            {
                if (_typefaceCollection._family != null)
                {
                    var face = _familyEnumerator.Current;
                    return new Typeface(_typefaceCollection._fontFamily, new FontStyle((int)face.Style),
                        new FontWeight((int)face.Weight), new FontStretch((int)face.Stretch));
                }

                var familyTypeface = _familyTypefaceEnumerator.Current;
                return new Typeface(_typefaceCollection._fontFamily, familyTypeface.Style, familyTypeface.Weight,
                    familyTypeface.Stretch);
            }
        }


        public void Dispose()
        {
        }


        object IEnumerator.Current => this.Current;

        public bool MoveNext()
        {
            if (_familyEnumerator != null) return _familyEnumerator.MoveNext();

            return _familyTypefaceEnumerator.MoveNext();
        }

        public void Reset()
        {
            if (_typefaceCollection._family != null)
            {
                _familyEnumerator = _typefaceCollection._family.GetEnumerator();
                _familyTypefaceEnumerator = null;
            }
            else
            {
                _familyTypefaceEnumerator = _typefaceCollection._familyTypefaceCollection.GetEnumerator();
                _familyEnumerator = null;
            }
        }


        // setting _familyEnumerator and _familyTypefaceEnumerator are mutually exclusive.
        private IEnumerator<Font> _familyEnumerator;
        private IEnumerator<FamilyTypeface> _familyTypefaceEnumerator;
        private readonly TypefaceCollection _typefaceCollection;
    }
}