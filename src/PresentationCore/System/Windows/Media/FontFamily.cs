// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.IO;
using System.Windows.Markup;
using MS.Internal;
using MS.Internal.FontCache;
using MS.Internal.FontFace;
using MS.Internal.Shaping;

namespace System.Windows.Media;

[TypeConverter(typeof(FontFamilyConverter))]
[ValueSerializer(typeof(FontFamilyValueSerializer))]
[Localizability(LocalizationCategory.Font)]
public class FontFamily
{
    internal const string GlobalUI = "#GLOBAL USER INTERFACE";

    internal static readonly CanonicalFontFamilyReference NullFontFamilyCanonicalName =
        CanonicalFontFamilyReference.Create(null, "#ARIAL");

    internal static FontFamily FontFamilyGlobalUI = new(GlobalUI);

    private static volatile FamilyCollection _defaultFamilyCollection = PreCreateDefaultFamilyCollection();

    private static FontFamilyMapCollection _emptyFamilyMaps;
    private FontFamilyIdentifier _familyIdentifier;

    private IFontFamily _firstFontFamily;


    public FontFamily(string familyName) : this(null, familyName)
    {
    }

    public FontFamily(Uri baseUri, string familyName)
    {
        ArgumentNullException.ThrowIfNull(familyName);

        if (baseUri != null && !baseUri.IsAbsoluteUri)
            throw new ArgumentException(SR.UriNotAbsolute, nameof(baseUri));

        _familyIdentifier = new FontFamilyIdentifier(familyName, baseUri);
    }

    internal FontFamily(FontFamilyIdentifier familyIdentifier)
    {
        _familyIdentifier = familyIdentifier;
    }

    public FontFamily()
    {
        _familyIdentifier = new FontFamilyIdentifier(null, null);
        _firstFontFamily = new CompositeFontFamily();
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public LanguageSpecificStringDictionary FamilyNames
    {
        get
        {
            if (FirstFontFamily is CompositeFontFamily compositeFont)
                // Return the read/write dictionary of family names.
                return compositeFont.FamilyNames;

            // Return a wrapper for the cached family's read-only dictionary.
            return new LanguageSpecificStringDictionary(FirstFontFamily.Names);
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public FamilyTypefaceCollection FamilyTypefaces
    {
        get
        {
            if (FirstFontFamily is CompositeFontFamily compositeFont)
                // Return the read/write list of typefaces for the font.
                return compositeFont.FamilyTypefaces;

            // Return a wrapper for the read-only collection of typefaces.
            return new FamilyTypefaceCollection(FirstFontFamily.GetTypefaces(_familyIdentifier));
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public FontFamilyMapCollection FamilyMaps
    {
        get
        {
            if (FirstFontFamily is CompositeFontFamily compositeFont)
                // Read the read/write list of family maps for the font.
                return compositeFont.FamilyMaps;

            // Return an empty, read-only collection of FamilyMaps.
            _emptyFamilyMaps ??= new FontFamilyMapCollection(null);
            return _emptyFamilyMaps;
        }
    }

    public string Source => _familyIdentifier.Source;

    public Uri BaseUri => _familyIdentifier.BaseUri;


    internal FontFamilyIdentifier FamilyIdentifier => _familyIdentifier;


    public double Baseline
    {
        get => FirstFontFamily.BaselineDesign;

        set => VerifyMutable().SetBaseline(value);
    }


    public double LineSpacing
    {
        get
        {
#if WPF_XPLAT
            var gt = new Typeface(this, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal)
                .VeloraResolveGlyphTypeface();
            if (gt != null && gt.VeloraFontMetrics.UnitsPerEm > 0)
            {
                var fm = gt.VeloraFontMetrics;
                var total = (Math.Abs(fm.Ascent) + Math.Abs(fm.Descent) + Math.Max(0, fm.LineGap)) /
                            (double)fm.UnitsPerEm;
                if (total > 0) return total;
            }

            return 1.2;
#else
            return FirstFontFamily.LineSpacingDesign;
#endif
        }

        set { VerifyMutable().SetLineSpacing(value); }
    }


    internal IFontFamily FirstFontFamily
    {
        get
        {
            var family = _firstFontFamily;

            if (family == null)
            {
                // Call Canonicalize() directly so it won't just be called on the boxed object.
                _familyIdentifier.Canonicalize();

                // Look up first font family from cache. If not found, construct a new one.
                family = TypefaceMetricsCache.ReadonlyLookup(FamilyIdentifier) as IFontFamily;

                if (family == null)
                {
                    var style = FontStyles.Normal;
                    var weight = FontWeights.Normal;
                    var stretch = FontStretches.Normal;
                    family = FindFirstFontFamilyAndFace(ref style, ref weight, ref stretch);

                    if (family == null)
                    {
                        // fall back to null font
                        family = LookupFontFamily(NullFontFamilyCanonicalName);
                        Invariant.Assert(family != null);
                    }

                    TypefaceMetricsCache.Add(FamilyIdentifier, family);
                }

                _firstFontFamily = family;
            }

            return family;
        }
    }

    public override string ToString()
    {
        var source = _familyIdentifier.Source;
        return source ?? string.Empty;
    }

    internal double GetLineSpacingForDisplayMode(double emSize, double pixelsPerDip)
    {
#if WPF_XPLAT
        return LineSpacing * emSize;
#else
        return FirstFontFamily.LineSpacing(emSize, 1, pixelsPerDip, TextFormattingMode.Display);
#endif
    }

    [CLSCompliant(false)]
    public ICollection<Typeface> GetTypefaces()
    {
        return FirstFontFamily.GetTypefaces(_familyIdentifier);
    }


    public override int GetHashCode()
    {
        if (_familyIdentifier.Source != null)
            // named font family: hash based on canonical name
            return _familyIdentifier.GetHashCode();

        // unnamed family: hash is based on object identity
        return base.GetHashCode();
    }


    public override bool Equals(object o)
    {
        if (o is not FontFamily f)
            // different types or o == null
            return false;

        if (_familyIdentifier.Source != null)
            // named font family; compare canonical names
            return _familyIdentifier.Equals(f._familyIdentifier);

        // unnamed font families are equal only if they're the same instance
        return base.Equals(o);
    }


    private CompositeFontFamily VerifyMutable()
    {
        if (_firstFontFamily is not CompositeFontFamily mutableFamily)
            throw new NotSupportedException(SR.FontFamily_ReadOnly);

        return mutableFamily;
    }


    internal static IFontFamily FindFontFamilyFromFriendlyNameList(string friendlyNameList)
    {
        IFontFamily firstFontFamily = null;

        // Split limits the number of tokens in a family name.
        FontFamilyIdentifier identifier = new(friendlyNameList, null);
        for (int i = 0, c = identifier.Count; firstFontFamily == null && i < c; i++)
            firstFontFamily = LookupFontFamily(identifier[i]);

        if (firstFontFamily == null)
        {
            // cannot find first font family, assume null font for first font family
            firstFontFamily = LookupFontFamily(NullFontFamilyCanonicalName);

            // null font family should always exist
            Invariant.Assert(firstFontFamily != null);
        }

        return firstFontFamily;
    }


    internal static IFontFamily SafeLookupFontFamily(
        CanonicalFontFamilyReference canonicalName,
        out bool nullFont
    )
    {
        nullFont = false;

        var fontFamily = LookupFontFamily(canonicalName);

        if (fontFamily == null)
        {
            nullFont = true;
            fontFamily = LookupFontFamily(NullFontFamilyCanonicalName);
            Invariant.Assert(fontFamily != null, "Unable to create null font family");
        }

        return fontFamily;
    }


    internal static IFontFamily LookupFontFamily(CanonicalFontFamilyReference canonicalName)
    {
        var style = FontStyles.Normal;
        var weight = FontWeights.Normal;
        var stretch = FontStretches.Normal;

        return LookupFontFamilyAndFace(canonicalName, ref style, ref weight, ref stretch);
    }


    private static FamilyCollection PreCreateDefaultFamilyCollection()
    {
        var familyCollection = FamilyCollection.FromWindowsFonts(Util.WindowsFontsUriObject);
        return familyCollection;
    }


    internal IFontFamily FindFirstFontFamilyAndFace(
        ref FontStyle style,
        ref FontWeight weight,
        ref FontStretch stretch
    )
    {
        if (_familyIdentifier.Source == null)
        {
            Invariant.Assert(_firstFontFamily != null, "Unnamed FontFamily should have a non-null first font family");
            return _firstFontFamily;
        }

        IFontFamily firstFontFamily = null;

        _familyIdentifier.Canonicalize();

        for (int i = 0, c = _familyIdentifier.Count; firstFontFamily == null && i < c; ++i)
            firstFontFamily = LookupFontFamilyAndFace(
                _familyIdentifier[i],
                ref style,
                ref weight,
                ref stretch);

        return firstFontFamily;
    }


    internal static IFontFamily LookupFontFamilyAndFace(
        CanonicalFontFamilyReference canonicalFamilyReference,
        ref FontStyle style,
        ref FontWeight weight,
        ref FontStretch stretch
    )
    {
        if (canonicalFamilyReference == null ||
            ReferenceEquals(canonicalFamilyReference, CanonicalFontFamilyReference.Unresolved))
            // no canonical name, e.g., because the friendly name was an empty string
            // or could not be canonicalized
            return null;

        try
        {
            FamilyCollection familyCollection;

            if (canonicalFamilyReference.LocationUri == null && canonicalFamilyReference.EscapedFileName == null)
            {
                // No explicit location; use the default family collection.
                familyCollection = _defaultFamilyCollection;
            }
            else if (canonicalFamilyReference.LocationUri != null)
            {
                // Look in the location specified by the font family reference.
                familyCollection = FamilyCollection.FromUri(canonicalFamilyReference.LocationUri);
            }
            else // canonicalFamilyReference.EscapedFileName != null
            {
                // Look in the specified file in the Windows Fonts folder
                // Note: CanonicalFamilyReference.EscapedFileName is safe to combine with Util.WindowsFontsUriObject because CanonicalFamilyReference guarantees that it will be a simple filename
                // without relative path or directory components.
                Uri locationUri = new(Util.WindowsFontsUriObject, canonicalFamilyReference.EscapedFileName);
                familyCollection = FamilyCollection.FromWindowsFonts(locationUri);
            }

            var fontFamily = familyCollection.LookupFamily(
                canonicalFamilyReference.FamilyName,
                ref style,
                ref weight,
                ref stretch
            );
            return fontFamily;
        }
        // The method returns null in case of malformed/non-existent fonts and we fall back to the next font.
        catch (FileFormatException)
        {
            // malformed font file
        }
        catch (IOException)
        {
            // canonical name points to a place that doesn't exist or can't be read for some reason
        }
        catch (UnauthorizedAccessException)
        {
            // canonical name points to a place caller doesn't have permission to access
        }
        catch (ArgumentException)
        {
            // canonical name points to a valid Uri that doesn't point to a well formed
            // OS local path
        }
        catch (NotSupportedException)
        {
            // canonical name points to a Uri that specifies an unregistered scheme
        }
        catch (UriFormatException)
        {
            // canonical name points to a malformed Uri
        }

        // we want to fall back to the default fallback font instead of crashing
        return null;
    }
}