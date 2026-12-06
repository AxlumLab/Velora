// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: The Fonts class provides font enumeration APIs.
//              See spec at http://avalon/text/DesignDocsAndSpecs/Font%20Enumeration%20API.htm
// 
//
//

using System.Collections;
using MS.Internal.FontCache;

namespace System.Windows.Media;

public static class Fonts
{
    public static ICollection<FontFamily> SystemFontFamilies { get; } = CreateDefaultFamilyCollection();

    public static ICollection<Typeface> SystemTypefaces => new TypefaceCollection(SystemFontFamilies);


    public static ICollection<FontFamily> GetFontFamilies(string location)
    {
        ArgumentNullException.ThrowIfNull(location);

        return GetFontFamilies(null, location);
    }

    public static ICollection<FontFamily> GetFontFamilies(Uri baseUri)
    {
        ArgumentNullException.ThrowIfNull(baseUri);

        return GetFontFamilies(baseUri, null);
    }


    public static ICollection<FontFamily> GetFontFamilies(Uri baseUri, string location)
    {
        // Both Uri parameters are optional but neither can be relative.
        if (baseUri != null && !baseUri.IsAbsoluteUri)
            throw new ArgumentException(SR.UriNotAbsolute, nameof(baseUri));

        // Determine the font location from the base URI and location string.
        if (!string.IsNullOrEmpty(location) && Uri.TryCreate(location, UriKind.Absolute, out var fontLocation))
        {
            // absolute location; make sure we support absolute font family references for this scheme
            if (!Util.IsSupportedSchemeForAbsoluteFontFamilyUri(fontLocation))
                throw new ArgumentException(SR.InvalidAbsoluteUriInFontFamilyName, nameof(location));

            // make sure the absolute location is a valid URI reference rather than a Win32 path as
            // we don't support the latter in a font family reference
            location = fontLocation.GetComponents(UriComponents.AbsoluteUri, UriFormat.SafeUnescaped);
        }
        else
        {
            // relative location; we need a base URI
            if (baseUri == null)
                throw new ArgumentNullException(nameof(baseUri), SR.Format(SR.NullBaseUriParam, "baseUri", "location"));

            // the location part must include a path component, otherwise we'll look in windows fonts and ignore the base URI
            if (string.IsNullOrEmpty(location))
                location = "./";
            else if (Util.IsReferenceToWindowsFonts(location))
                location = "./" + location;

            fontLocation = new Uri(baseUri, location);
        }

        // Create the font families.
        return CreateFamilyCollection(
            fontLocation, // fontLocation
            baseUri, // fontFamilyBaseUri
            location // fontFamilyLocationReference
        );
    }


    public static ICollection<Typeface> GetTypefaces(string location)
    {
        ArgumentNullException.ThrowIfNull(location);

        return new TypefaceCollection(GetFontFamilies(null, location));
    }

    public static ICollection<Typeface> GetTypefaces(Uri baseUri)
    {
        ArgumentNullException.ThrowIfNull(baseUri);

        return new TypefaceCollection(GetFontFamilies(baseUri, null));
    }

    public static ICollection<Typeface> GetTypefaces(Uri baseUri, string location)
    {
        return new TypefaceCollection(GetFontFamilies(baseUri, location));
    }


    private static ICollection<FontFamily> CreateFamilyCollection(
        Uri fontLocation,
        Uri fontFamilyBaseUri,
        string fontFamilyLocationReference
    )
    {
        // Use reference comparison to determine the critical isWindowsFonts value. We want this
        // to be true ONLY if we're called internally to enumerate the default family collection.
        // See the SecurityNote for the FamilyCollection constructor.
        var familyCollection =
            ReferenceEquals(fontLocation, Util.WindowsFontsUriObject)
                ? FamilyCollection.FromWindowsFonts(fontLocation)
                : FamilyCollection.FromUri(fontLocation);

        var fontFamilyList = familyCollection.GetFontFamilies(fontFamilyBaseUri, fontFamilyLocationReference);

        return Array.AsReadOnly(fontFamilyList);
    }


    private static ICollection<FontFamily> CreateDefaultFamilyCollection()
    {
        return CreateFamilyCollection(
            Util.WindowsFontsUriObject, // fontLocation
            null, // fontFamilyBaseUri,
            null // fontFamilyLocationReference
        );
    }


    private struct TypefaceCollection : ICollection<Typeface>
    {
        private readonly IEnumerable<FontFamily> _families;

        public TypefaceCollection(IEnumerable<FontFamily> families)
        {
            _families = families;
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
                var count = 0;
                foreach (var t in this) ++count;
                return count;
            }
        }

        public bool IsReadOnly => true;

        public bool Remove(Typeface item)
        {
            throw new NotSupportedException();
        }


        public IEnumerator<Typeface> GetEnumerator()
        {
            foreach (var family in _families)
            foreach (var typeface in family.GetTypefaces())
                yield return typeface;
        }


        IEnumerator IEnumerable.GetEnumerator()
        {
            return this.GetEnumerator();
        }
    }
}