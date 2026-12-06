// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//  Contents:  Composite font info parsed from composite font file

using System.Windows.Markup;
using System.Windows.Media;

namespace MS.Internal.FontFace;

internal sealed class CompositeFontInfo
{
    private const int InitialCultureCount = 1; // at least a familyMap for one locale available
    private const int InitialTargetFamilyCount = 1;
    private const int InitialFamilyMapRangesCapacity = 7; // count + 3 ranges
    internal const int FirstFamilyMapRange = 1;


    private static readonly ushort[] EmptyFamilyMapRanges = [0];
    private double _baseline;
    private ushort[] _defaultFamilyMapRanges;
    private Dictionary<XmlLanguage, ushort[]> _familyMapRangesByLanguage;
    private double _lineSpacing;


    internal CompositeFontInfo()
    {
        FamilyNames = new LanguageSpecificStringDictionary(new Dictionary<XmlLanguage, string>(InitialCultureCount));
        FamilyMaps = new FontFamilyMapCollection(this);
        _defaultFamilyMapRanges = EmptyFamilyMapRanges;
    }


    internal FamilyTypefaceCollection FamilyTypefaces { get; private set; }

    internal double Baseline
    {
        get => _baseline;
        set
        {
            CompositeFontParser.VerifyNonNegativeMultiplierOfEm(nameof(Baseline), ref value);
            _baseline = value;
        }
    }


    internal double LineSpacing
    {
        get => _lineSpacing;
        set
        {
            CompositeFontParser.VerifyPositiveMultiplierOfEm(nameof(LineSpacing), ref value);
            _lineSpacing = value;
        }
    }


    internal LanguageSpecificStringDictionary FamilyNames { get; }


    internal FontFamilyMapCollection FamilyMaps { get; }


    internal ICollection<XmlLanguage> FamilyMapLanguages
    {
        get
        {
            if (_familyMapRangesByLanguage != null)
                return _familyMapRangesByLanguage.Keys;
            return null;
        }
    }

    internal void PrepareToAddFamilyMap(FontFamilyMap familyMap)
    {
        // Validate parameters.
        ArgumentNullException.ThrowIfNull(familyMap);

        if (string.IsNullOrEmpty(familyMap.Target))
            throw new ArgumentException(SR.FamilyMap_TargetNotSet);

        // If it's culture-specific make sure it's in the hash table.
        if (familyMap.Language != null)
        {
            if (_familyMapRangesByLanguage == null)
            {
                _familyMapRangesByLanguage = new Dictionary<XmlLanguage, ushort[]>(InitialCultureCount);
                _familyMapRangesByLanguage.Add(familyMap.Language, EmptyFamilyMapRanges);
            }
            else if (!_familyMapRangesByLanguage.ContainsKey(familyMap.Language))
            {
                _familyMapRangesByLanguage.Add(familyMap.Language, EmptyFamilyMapRanges);
            }
        }
    }

    internal void InvalidateFamilyMapRanges()
    {
        _defaultFamilyMapRanges = EmptyFamilyMapRanges;

        if (_familyMapRangesByLanguage != null)
        {
            Dictionary<XmlLanguage, ushort[]> table = new(_familyMapRangesByLanguage.Count);
            foreach (var language in _familyMapRangesByLanguage.Keys) table.Add(language, EmptyFamilyMapRanges);
            _familyMapRangesByLanguage = table;
        }
    }

    internal ushort[] GetFamilyMapsOfLanguage(XmlLanguage language)
    {
        ushort[] ranges = null;

        // Look for a family map range for the specified language or one of its matching languages
        if (_familyMapRangesByLanguage != null && language != null)
            foreach (var matchingLanguage in language.MatchingLanguages)
            {
                // break out of loop to handle default list of ranges
                if (matchingLanguage.IetfLanguageTag.Length == 0)
                    break;

                if (_familyMapRangesByLanguage.TryGetValue(matchingLanguage, out ranges))
                {
                    // Recreate the list of ranges if we've added more family maps.
                    if (!IsFamilyMapRangesValid(ranges))
                    {
                        ranges = CreateFamilyMapRanges(matchingLanguage);
                        _familyMapRangesByLanguage[matchingLanguage] = ranges;
                    }

                    return ranges;
                }
            }

        // Use the default list of ranges (containing only family maps that match
        // any culture); recreate it if we've added more family maps.
        if (!IsFamilyMapRangesValid(_defaultFamilyMapRanges)) _defaultFamilyMapRanges = CreateFamilyMapRanges(null);

        return _defaultFamilyMapRanges;
    }

    internal FontFamilyMap GetFamilyMapOfChar(ushort[] familyMapRanges, int ch)
    {
        Debug.Assert(IsFamilyMapRangesValid(familyMapRanges));

        // Iterate over the ushort pairs in the skip list.
        for (var i = FirstFamilyMapRange; i < familyMapRanges.Length; i += 2)
        {
            // Each pair specifies a range in the family map list.
            int begin = familyMapRanges[i];
            int end = familyMapRanges[i + 1];
            Debug.Assert(begin < end && end <= FamilyMaps.Count);

            // Iterate over the family maps in the specified range.
            for (var j = begin; j < end; ++j)
            {
                var familyMap = FamilyMaps[j];
                Invariant.Assert(familyMap != null);
                if (familyMap.InRange(ch))
                    return familyMap;
            }
        }

        return FontFamilyMap.Default;
    }

    private bool IsFamilyMapRangesValid(ushort[] familyMapRanges)
    {
        return familyMapRanges[0] == FamilyMaps.Count;
    }

    private ushort[] CreateFamilyMapRanges(XmlLanguage language)
    {
        // We could use an ArrayList, but a ushort[] is not much more code
        // and requires many fewer boxed objects.
        var ranges = new ushort[InitialFamilyMapRangesCapacity];
        ranges[0] = (ushort)FamilyMaps.Count;
        var count = 1;

        Debug.Assert(count == FirstFamilyMapRange);

        for (var i = 0; i < FamilyMaps.Count; ++i)
            if (FontFamilyMap.MatchLanguage(FamilyMaps[i].Language, language))
            {
                // grow ranges if necessary.
                if (count + 2 > ranges.Length)
                {
                    var temp = new ushort[ranges.Length * 2 - FirstFamilyMapRange];
                    ranges.CopyTo(temp, 0);
                    ranges = temp;
                }

                // beginning of range
                ranges[count++] = (ushort)i;

                ++i;
                while (i < FamilyMaps.Count && FontFamilyMap.MatchLanguage(FamilyMaps[i].Language, language)) ++i;

                // end of range, i.e., last index + 1
                ranges[count++] = (ushort)i;
            }

        // reallocate ranges to the exact size required
        if (count < ranges.Length)
        {
            var temp = new ushort[count];
            Array.Copy(ranges, temp, count);
            ranges = temp;
        }

        return ranges;
    }

    internal FamilyTypefaceCollection GetFamilyTypefaceList()
    {
        FamilyTypefaces ??= new FamilyTypefaceCollection();

        return FamilyTypefaces;
    }
}