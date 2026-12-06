// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: FamilyCollection font cache element class is responsible for
// storing the mapping between a folder and font families in it.
//
//

using System.Collections;
using System.IO;
using MS.Internal.FontFace;
using MS.Internal.Shaping;
using MS.Internal.Text.TextInterface;
using MS.Win32;
using FontStretch = System.Windows.FontStretch;
using FontStyle = System.Windows.FontStyle;
using FontWeight = System.Windows.FontWeight;
// for XmlLanguage

namespace MS.Internal.FontCache;

internal class FamilyCollection
{
    private static object _staticLock = new();
    private readonly Uri _folderUri;


    private readonly FontCollection _fontCollection;
    private List<CompositeFontFamily> _userCompositeFonts;


    private FamilyCollection(Uri folderUri, FontCollection fontCollection)
    {
        _folderUri = folderUri;
        _fontCollection = fontCollection;
    }


    internal static string SxSFontsResourcePrefix { get; } =
        $"/{Path.GetFileNameWithoutExtension(ExternDll.PresentationCore)};component/fonts/";

    private bool UseSystemFonts => _fontCollection == DWriteFactory.SystemFontCollection;

    private IList<CompositeFontFamily> UserCompositeFonts
    {
        get
        {
            _userCompositeFonts ??= GetCompositeFontList(new FontSourceCollection(_folderUri, true));
            return _userCompositeFonts;
        }
    }

    internal uint FamilyCount => _fontCollection.FamilyCount + (UseSystemFonts
        ? SystemCompositeFonts.NumOfSystemCompositeFonts
        : checked((uint)UserCompositeFonts.Count));

    private static List<CompositeFontFamily> GetCompositeFontList(FontSourceCollection fontSourceCollection)
    {
        List<CompositeFontFamily> compositeFonts = new();

        foreach (FontSource fontSource in fontSourceCollection)
            if (fontSource.IsComposite)
            {
                var fontInfo = CompositeFontParser.LoadXml(fontSource.GetStream());
                CompositeFontFamily compositeFamily = new(fontInfo);
                compositeFonts.Add(compositeFamily);
            }

        return compositeFonts;
    }

    internal static FamilyCollection FromUri(Uri folderUri)
    {
        return new FamilyCollection(folderUri, DWriteFactory.GetFontCollectionFromFolder(folderUri));
    }

    internal static FamilyCollection FromWindowsFonts(Uri folderUri)
    {
        return new FamilyCollection(folderUri, DWriteFactory.SystemFontCollection);
    }


    internal IFontFamily LookupFamily(
        string familyName,
        ref FontStyle fontStyle,
        ref FontWeight fontWeight,
        ref FontStretch fontStretch
    )
    {
        if (familyName == null || familyName.Length == 0)
            return null;

        familyName = familyName.Trim();

        // If we are referencing fonts from the system fonts, then it is cheap to lookup the 4 composite fonts
        // that ship with WPF. Also, it happens often that familyName is "Global User Interface".
        // So in this case we preceed looking into SystemComposite Fonts.
        if (UseSystemFonts)
        {
            var compositeFamily = SystemCompositeFonts.FindFamily(familyName);
            if (compositeFamily != null) return compositeFamily;
        }

        var fontFamilyDWrite = _fontCollection[familyName];

        // A font family was not found in DWrite's font collection.
        if (fontFamilyDWrite == null)
        {
            // Having user defined composite fonts is not very common. So we defer looking into them to looking DWrite 
            // (which is opposite to what we do for system fonts).
            if (!UseSystemFonts)
            {
                // The family name was not found in DWrite's font collection. It may possibly be the name of a composite font
                // since DWrite does not recognize composite fonts.
                var compositeFamily = LookUpUserCompositeFamily(familyName);
                if (compositeFamily != null) return compositeFamily;
            }

            // The family name cannot be found. This may possibly be because the family name contains styling info.
            // For example, "Arial Bold"
            // We will strip off the styling info (one word at a time from the end) and try to find the family name.
            var indexOfSpace = -1;
            var originalFamilyName = familyName;

            // Start removing off strings from the end hoping they are
            // style info so as to get down to the family name.
            do
            {
                indexOfSpace = familyName.LastIndexOf(' ');
                if (indexOfSpace < 0) break;

                // store the stripped off style names to look for the specific face later.
                familyName = familyName[..indexOfSpace];

                fontFamilyDWrite = _fontCollection[familyName];
            } while (fontFamilyDWrite == null);


            if (fontFamilyDWrite == null) return null;

            // If there was styling information.
            if (familyName.Length != originalFamilyName.Length)
            {
                // To obtain the face name, we remove the family name and the next char (A space) from the original family name.
                var faceNameIndex = familyName.Length + 1;
                var faceName = originalFamilyName.AsSpan(faceNameIndex);
                var font = GetFontFromFamily(fontFamilyDWrite, faceName);

                if (font != null)
                {
                    fontStyle = new FontStyle((int)font.Style);
                    fontWeight = new FontWeight((int)font.Weight);
                    fontStretch = new FontStretch((int)font.Stretch);
                }
            }
        }

        if (UseSystemFonts
            && LegacyArabicFonts.UsePrivateFontCollectionForLegacyArabicFonts
            // familyName will hold the family name without any face info.
            && LegacyArabicFonts.IsLegacyArabicFont(familyName))
        {
            fontFamilyDWrite = LegacyArabicFonts.LegacyArabicFontCollection[familyName];
            if (fontFamilyDWrite == null) return SystemCompositeFonts.GetFallbackFontForArabicLegacyFonts();
        }

        return new PhysicalFontFamily(fontFamilyDWrite);
    }

    private CompositeFontFamily LookUpUserCompositeFamily(string familyName)
    {
        if (UserCompositeFonts != null)
            foreach (var compositeFamily in UserCompositeFonts)
            foreach (var localizedFamilyName in compositeFamily.FamilyNames)
                if (string.Equals(localizedFamilyName.Value, familyName, StringComparison.OrdinalIgnoreCase))
                    return compositeFamily;

        return null;
    }

    private static Font GetFontFromFamily(FontFamily fontFamily, ReadOnlySpan<char> faceName)
    {
        // The search that DWrite supports is a linear search.
        // Look at every font face.
        foreach (var font in fontFamily)
            // and at every locale name this font face has.
        foreach (var name in font.FaceNames)
            if (faceName.Equals(name.Value, StringComparison.OrdinalIgnoreCase))
                return font;

        // This dictionary is used to store the faces (indexed by their names).
        // This dictionary will be used in case the exact string "faceName" was not found,
        // thus we will start again removing words (separated by ' ') from its end and looking
        // for the resulting faceName in that dictionary. So this dictionary is 
        // used to speed the search.
        Dictionary<string, Font> faces = new(StringComparer.OrdinalIgnoreCase);

        //We could have merged this loop with the one above. However this will degrade the performance 
        //of the scenario where the user entered  a correct face name (which is the common scenario).
        //Thus we adopt a pay for play approach, meaning that only whenever the face name does not
        //exactly correspond to an actual face name we will incure this overhead.
        foreach (var font in fontFamily)
        foreach (var name in font.FaceNames)
            faces.TryAdd(name.Value, font);

        // An exact match was not found and so we will start looking for the best match.
        Font matchingFont = null;
        var indexOfSpace = faceName.LastIndexOf(' ');
        var alternateLookup = faces.GetAlternateLookup<ReadOnlySpan<char>>();

        while (indexOfSpace > 0)
        {
            faceName = faceName[..indexOfSpace];
            if (alternateLookup.TryGetValue(faceName, out matchingFont)) return matchingFont;

            indexOfSpace = faceName.LastIndexOf(' ');
        }

        // No match was found.
        return null;
    }

    private IEnumerable<FontFamily> GetPhysicalFontFamilies()
    {
        return new FamilyEnumerator(_fontCollection);
    }

    internal System.Windows.Media.FontFamily[] GetFontFamilies(Uri fontFamilyBaseUri,
        string fontFamilyLocationReference)
    {
        var fontFamilyList = new System.Windows.Media.FontFamily[FamilyCount];
        var i = 0;
        foreach (var family in GetPhysicalFontFamilies())
        {
            var fontFamilyReference = Util.ConvertFamilyNameAndLocationToFontFamilyReference(
                family.OrdinalName,
                fontFamilyLocationReference
            );

            var friendlyName = Util.ConvertFontFamilyReferenceToFriendlyName(fontFamilyReference);

            fontFamilyList[i++] = new System.Windows.Media.FontFamily(fontFamilyBaseUri, friendlyName);
        }

        System.Windows.Media.FontFamily fontFamily;
        if (UseSystemFonts)
            for (var j = 0; j < SystemCompositeFonts.NumOfSystemCompositeFonts; ++j)
            {
                fontFamily = CreateFontFamily(SystemCompositeFonts.GetCompositeFontFamilyAtIndex(j), fontFamilyBaseUri,
                    fontFamilyLocationReference);
                if (fontFamily != null) fontFamilyList[i++] = fontFamily;
            }
        else
            foreach (var compositeFontFamily in UserCompositeFonts)
            {
                fontFamily = CreateFontFamily(compositeFontFamily, fontFamilyBaseUri, fontFamilyLocationReference);
                if (fontFamily != null) fontFamilyList[i++] = fontFamily;
            }

        Debug.Assert(i == FamilyCount);

        return fontFamilyList;
    }

    private System.Windows.Media.FontFamily CreateFontFamily(CompositeFontFamily compositeFontFamily,
        Uri fontFamilyBaseUri, string fontFamilyLocationReference)
    {
        var fontFamily = (IFontFamily)compositeFontFamily;
        var familyNames = fontFamily.Names.Values.GetEnumerator();
        if (familyNames.MoveNext())
        {
            var ordinalName = familyNames.Current;
            var fontFamilyReference = Util.ConvertFamilyNameAndLocationToFontFamilyReference(
                ordinalName,
                fontFamilyLocationReference
            );

            var friendlyName = Util.ConvertFontFamilyReferenceToFriendlyName(fontFamilyReference);

            return new System.Windows.Media.FontFamily(fontFamilyBaseUri, friendlyName);
        }

        return null;
    }

    private static class LegacyArabicFonts
    {
        private static bool _usePrivateFontCollectionIsInitialized;
        private static readonly object _staticLock = new();
        private static bool _usePrivateFontCollectionForLegacyArabicFonts;
        private static readonly string[] _legacyArabicFonts;
        private static FontCollection _legacyArabicFontCollection;


        static LegacyArabicFonts()
        {
            _legacyArabicFonts =
            [
                "Traditional Arabic",
                "Andalus",
                "Simplified Arabic",
                "Simplified Arabic Fixed"
            ];
        }

        internal static FontCollection LegacyArabicFontCollection
        {
            get
            {
                if (_legacyArabicFontCollection == null)
                    lock (_staticLock)
                    {
                        if (_legacyArabicFontCollection == null)
                        {
                            Uri criticalSxSFontsLocation = new(SxSFontsResourcePrefix);
                            _legacyArabicFontCollection =
                                DWriteFactory.GetFontCollectionFromFolder(criticalSxSFontsLocation);
                        }
                    }

                return _legacyArabicFontCollection;
            }
        }

        internal static bool UsePrivateFontCollectionForLegacyArabicFonts
        {
            get
            {
                if (!_usePrivateFontCollectionIsInitialized)
                    lock (_staticLock)
                    {
                        if (!_usePrivateFontCollectionIsInitialized)
                        {
                            try
                            {
                                var osInfo = Environment.OSVersion;
                                // The version of Win7 is 6.1
                                _usePrivateFontCollectionForLegacyArabicFonts = osInfo.Version.Major < 6
                                    || (osInfo.Version.Major == 6
                                        &&
                                        osInfo.Version.Minor == 0);
                            }
                            //Environment.OSVersion was unable to obtain the system version.
                            //-or- 
                            //The obtained platform identifier is not a member of PlatformID.
                            catch (InvalidOperationException)
                            {
                                // We do not want to bubble this exception up to the user since the user
                                // has nothing to do about it.
                                // Instead we will silently fallback to using the private fonts collection 
                                // so that we guarantee that the text shows properly.
                                _usePrivateFontCollectionForLegacyArabicFonts = true;
                            }

                            _usePrivateFontCollectionIsInitialized = true;
                        }
                    }

                return _usePrivateFontCollectionForLegacyArabicFonts;
            }
        }

        internal static bool IsLegacyArabicFont(string familyName)
        {
            for (var i = 0; i < _legacyArabicFonts.Length; ++i)
                if (string.Equals(familyName, _legacyArabicFonts[i], StringComparison.OrdinalIgnoreCase))
                    return true;

            return false;
        }
    }

    private static class SystemCompositeFonts
    {
        internal const int NumOfSystemCompositeFonts = 4;

        private static readonly object _systemCompositeFontsLock = new();
        private static readonly string[] _systemCompositeFontsNames;
        private static readonly string[] _systemCompositeFontsFileNames;
        private static readonly CompositeFontFamily[] _systemCompositeFonts;

        static SystemCompositeFonts()
        {
            _systemCompositeFontsNames =
                ["Global User Interface", "Global Monospace", "Global Sans Serif", "Global Serif"];
            _systemCompositeFontsFileNames =
                ["GlobalUserInterface", "GlobalMonospace", "GlobalSansSerif", "GlobalSerif"];
            _systemCompositeFonts = new CompositeFontFamily[NumOfSystemCompositeFonts];
        }

        internal static CompositeFontFamily GetFallbackFontForArabicLegacyFonts()
        {
            return GetCompositeFontFamilyAtIndex(1);
        }

        internal static CompositeFontFamily FindFamily(string familyName)
        {
            var index = GetIndexOfFamily(familyName);
            if (index >= 0) return GetCompositeFontFamilyAtIndex(index);
            return null;
        }

        internal static CompositeFontFamily GetCompositeFontFamilyAtIndex(int index)
        {
            if (_systemCompositeFonts[index] == null)
                lock (_systemCompositeFontsLock)
                {
                    if (_systemCompositeFonts[index] == null)
                    {
                        FontSource fontSource = new(
                            new Uri(
                                Path.Combine(SxSFontsResourcePrefix,
                                    _systemCompositeFontsFileNames[index] + Util.CompositeFontExtension),
                                UriKind.RelativeOrAbsolute),
                            true,
                            true);

                        var fontInfo = CompositeFontParser.LoadXml(fontSource.GetStream());
                        _systemCompositeFonts[index] = new CompositeFontFamily(fontInfo);
                    }
                }

            return _systemCompositeFonts[index];
        }

        private static int GetIndexOfFamily(string familyName)
        {
            for (var i = 0; i < _systemCompositeFontsNames.Length; ++i)
                if (string.Equals(_systemCompositeFontsNames[i], familyName, StringComparison.OrdinalIgnoreCase))
                    return i;

            return -1;
        }
    }

    private struct FamilyEnumerator : IEnumerator<FontFamily>, IEnumerable<FontFamily>
    {
        private readonly uint _familyCount;
        private readonly FontCollection _fontCollection;
        private bool _firstEnumeration;
        private uint _currentFamily;

        internal FamilyEnumerator(FontCollection fontCollection)
        {
            _fontCollection = fontCollection;
            _currentFamily = 0;
            _firstEnumeration = true;
            _familyCount = fontCollection.FamilyCount;
        }


        public bool MoveNext()
        {
            if (_firstEnumeration)
                _firstEnumeration = false;
            else
                ++_currentFamily;
            if (_currentFamily >= _familyCount)
            {
                // prevent cycling
                _currentFamily = _familyCount;
                return false;
            }

            return true;
        }

        FontFamily IEnumerator<FontFamily>.Current
        {
            get
            {
                if (_currentFamily < 0 || _currentFamily >= _familyCount) throw new InvalidOperationException();

                return _fontCollection[_currentFamily];
            }
        }


        object IEnumerator.Current => ((IEnumerator<FontFamily>)this).Current;

        public void Reset()
        {
            _currentFamily = 0;
            _firstEnumeration = true;
        }


        public void Dispose()
        {
        }


        IEnumerator<FontFamily> IEnumerable<FontFamily>.GetEnumerator()
        {
            return this;
        }


        IEnumerator IEnumerable.GetEnumerator()
        {
            return ((IEnumerable<FontFamily>)this).GetEnumerator();
        }
    }
}