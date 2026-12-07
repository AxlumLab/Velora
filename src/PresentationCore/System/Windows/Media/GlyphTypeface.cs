// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: GlyphTypeface implementation
//

using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Markup;
using System.Windows.Media.Composition;
using System.Windows.Media.TextFormatting;
using MS.Internal;
using MS.Internal.FontCache;
using MS.Internal.FontFace;
using MS.Internal.Text.TextInterface;
using MS.Internal.TextFormatting;
using Wpf.Platform.Text;
using FontMetrics = Wpf.Platform.Text.FontMetrics;
using UnsafeNativeMethods = MS.Win32.PresentationCore.UnsafeNativeMethods;


namespace System.Windows.Media;

public class GlyphTypeface : ITypefaceMetrics, ISupportInitialize
{
    private const double CFFConversionFactor = 1.0 / 65536.0;

    private Font _font;


    private FontFaceLayoutInfo _fontFace;

    private FontSource _fontSource;

    private InitializationState _initializationState;


    private Uri _originalUri;

    private StyleSimulations _styleSimulations;


    public GlyphTypeface()
    {
    }

    public GlyphTypeface(Uri typefaceSource) : this(typefaceSource, StyleSimulations.None)
    {
    }

    public GlyphTypeface(Uri typefaceSource, StyleSimulations styleSimulations)
    {
        Initialize(typefaceSource, styleSimulations);
    }

    internal GlyphTypeface(Font font)
    {
        var styleSimulations = (StyleSimulations)font.SimulationFlags;
        _font = font;

        string uriPath;

        var fontFaceDWrite = _font.GetFontFace();
        try
        {
            using (var fontFile = fontFaceDWrite.GetFileZero())
            {
                uriPath = fontFile.GetUriPath();
            }

            // store the original Uri that contains the face index
            _originalUri = Util.CombineUriWithFaceIndex(uriPath, checked((int)fontFaceDWrite.Index));
        }
        finally
        {
            fontFaceDWrite.Release();
        }

        Uri typefaceSource = new(uriPath);

        _fontFace = new FontFaceLayoutInfo(font);
        _fontSource = new FontSource(typefaceSource);

        Invariant.Assert(styleSimulations is StyleSimulations.None
            or StyleSimulations.ItalicSimulation
            or StyleSimulations.BoldSimulation
            or StyleSimulations.BoldItalicSimulation);

        _styleSimulations = styleSimulations;

        _initializationState = InitializationState.IsInitialized; // fully initialized
    }


    public Uri FontUri
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            return _originalUri;
        }
        set
        {
            CheckInitializing(); // This can only be called in initialization

            ArgumentNullException.ThrowIfNull(value);

            if (!value.IsAbsoluteUri)
                throw new ArgumentException(SR.UriNotAbsolute, nameof(value));

            _originalUri = value;
        }
    }

    public IDictionary<CultureInfo, string> FamilyNames
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            if (
                _font.GetInformationalStrings(InformationalStringID.PreferredFamilyNames, out var localizedStrings)
                ||
                _font.GetInformationalStrings(InformationalStringID.WIN32FamilyNames, out localizedStrings)
            )
                return localizedStrings;

            return null;
        }
    }

    public IDictionary<CultureInfo, string> FaceNames
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            if (
                _font.GetInformationalStrings(InformationalStringID.PreferredSubFamilyNames, out var localizedStrings)
                ||
                _font.GetInformationalStrings(InformationalStringID.Win32SubFamilyNames, out localizedStrings)
            )
                return localizedStrings;

            return null;
        }
    }

    public IDictionary<CultureInfo, string> Win32FamilyNames
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            return GetFontInfo(InformationalStringID.WIN32FamilyNames);
        }
    }

    public IDictionary<CultureInfo, string> Win32FaceNames
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            return GetFontInfo(InformationalStringID.Win32SubFamilyNames);
        }
    }

    public IDictionary<CultureInfo, string> VersionStrings
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            return GetFontInfo(InformationalStringID.VersionStrings);
        }
    }

    public IDictionary<CultureInfo, string> Copyrights
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            return GetFontInfo(InformationalStringID.CopyrightNotice);
        }
    }

    public IDictionary<CultureInfo, string> ManufacturerNames
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            return GetFontInfo(InformationalStringID.Manufacturer);
        }
    }

    public IDictionary<CultureInfo, string> Trademarks
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            return GetFontInfo(InformationalStringID.Trademark);
        }
    }

    public IDictionary<CultureInfo, string> DesignerNames
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            return GetFontInfo(InformationalStringID.Designer);
        }
    }

    public IDictionary<CultureInfo, string> Descriptions
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            return GetFontInfo(InformationalStringID.Description);
        }
    }

    public IDictionary<CultureInfo, string> VendorUrls
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            return GetFontInfo(InformationalStringID.FontVendorURL);
        }
    }

    public IDictionary<CultureInfo, string> DesignerUrls
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            return GetFontInfo(InformationalStringID.DesignerURL);
        }
    }

    public IDictionary<CultureInfo, string> LicenseDescriptions
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            return GetFontInfo(InformationalStringID.LicenseDescription);
        }
    }

    public IDictionary<CultureInfo, string> SampleTexts
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            return GetFontInfo(InformationalStringID.SampleText);
        }
    }

    public FontStyle Style
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
#if WPF_XPLAT
            if (_font == null) return FontStyles.Normal;
#endif
            return new FontStyle((int)_font.Style);
        }
    }

    public FontWeight Weight
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
#if WPF_XPLAT
            if (_font == null) return FontWeights.Normal;
#endif
            return new FontWeight((int)_font.Weight);
        }
    }

    public FontStretch Stretch
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
#if WPF_XPLAT
            if (_font == null) return FontStretches.Normal;
#endif
            return new FontStretch((int)_font.Stretch);
        }
    }

    public double Version
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
#if WPF_XPLAT
            if (_font == null) return 1.0;
#endif
            return _font.Version;
        }
    }

    public double Height
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
#if WPF_XPLAT
            if (_font == null)
            {
                var em = DesignEmHeight;
                return (double)(VeloraFontMetrics.Ascent + VeloraFontMetrics.Descent) / em;
            }
#endif
            return (double)(_font.Metrics.Ascent + _font.Metrics.Descent) / _font.Metrics.DesignUnitsPerEm;
        }
    }

    public double Baseline
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
#if WPF_XPLAT
            if (_font == null)
            {
                var em = DesignEmHeight;
                return (double)VeloraFontMetrics.Ascent / em;
            }
#endif
            return (double)_font.Metrics.Ascent / _font.Metrics.DesignUnitsPerEm;
        }
    }

    public double CapsHeight
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
#if WPF_XPLAT
            if (_font == null) return (double)VeloraFontMetrics.CapHeight / DesignEmHeight;
#endif
            return (double)_font.Metrics.CapHeight / _font.Metrics.DesignUnitsPerEm;
        }
    }

    public double XHeight
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
#if WPF_XPLAT
            if (_font == null) return (double)VeloraFontMetrics.XHeight / DesignEmHeight;
#endif
            return (double)_font.Metrics.XHeight / _font.Metrics.DesignUnitsPerEm;
        }
    }

    public bool Symbol
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
#if WPF_XPLAT
            if (_font == null) return false;
#endif
            return _font.IsSymbolFont;
        }
    }

    public double UnderlinePosition
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
#if WPF_XPLAT
            if (_font == null) return -0.1;
#endif
            return (double)_font.Metrics.UnderlinePosition / _font.Metrics.DesignUnitsPerEm;
        }
    }

    public double UnderlineThickness
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
#if WPF_XPLAT
            if (_font == null) return 0.05;
#endif
            return (double)_font.Metrics.UnderlineThickness / _font.Metrics.DesignUnitsPerEm;
        }
    }

    public double StrikethroughPosition
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
#if WPF_XPLAT
            if (_font == null) return 0.25;
#endif
            return (double)_font.Metrics.StrikethroughPosition / _font.Metrics.DesignUnitsPerEm;
        }
    }

    public double StrikethroughThickness
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
#if WPF_XPLAT
            if (_font == null) return 0.05;
#endif
            return (double)_font.Metrics.StrikethroughThickness / _font.Metrics.DesignUnitsPerEm;
        }
    }

    public FontEmbeddingRight EmbeddingRights
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
#if WPF_XPLAT
            if (_fontFace == null) return FontEmbeddingRight.Installable;
#endif
            return _fontFace.EmbeddingRights;
        }
    }

    public int GlyphCount
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            int glyphCount;

            var fontFaceDWrite = _font.GetFontFace();
            try
            {
                glyphCount = fontFaceDWrite.GlyphCount;
            }
            finally
            {
                fontFaceDWrite.Release();
            }

            return glyphCount;
        }
    }

    internal Font FontDWrite
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            return _font;
        }
    }


    internal FontSource FontSource
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            return _fontSource;
        }
    }

    internal int FaceIndex
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            int faceIndex;

            var fontFaceDWrite = _font.GetFontFace();
            try
            {
                faceIndex = checked((int)fontFaceDWrite.Index);
            }
            finally
            {
                fontFaceDWrite.Release();
            }

            return faceIndex;
        }
    }

    internal FontFaceLayoutInfo FontFaceLayoutInfo
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            return _fontFace;
        }
    }

    internal ushort BlankGlyphIndex
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
#if WPF_XPLAT
            if (_fontFace == null) return 1;
#endif
            return _fontFace.BlankGlyph;
        }
    }

    internal FontTechnology FontTechnology
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
#if WPF_XPLAT
            if (_fontFace == null) return FontTechnology.TrueType;
#endif
            return _fontFace.FontTechnology;
        }
    }

    internal ushort DesignEmHeight
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
#if WPF_XPLAT
            if (_font == null) return VeloraFontMetrics.UnitsPerEm > 0 ? VeloraFontMetrics.UnitsPerEm : (ushort)1000;
#endif
            return _font.Metrics.DesignUnitsPerEm;
        }
    }

    //
    // Need ability to add ref and get pointer to the DWrite font face for the rendering
    // thread to access
    //
    internal IntPtr GetDWriteFontAddRef
    {
        get
        {
            CheckInitialized();
            return _font.DWriteFontAddRef;
        }
    }


    void ISupportInitialize.BeginInit()
    {
        if (_initializationState == InitializationState.IsInitialized)
            // Cannot initialize a GlyphRun this is completely initialized.
            throw new InvalidOperationException(SR.OnlyOneInitialization);

        if (_initializationState == InitializationState.IsInitializing)
            // Cannot initialize a GlyphRun this already being initialized.
            throw new InvalidOperationException(SR.InInitialization);

        _initializationState = InitializationState.IsInitializing;
    }

    void ISupportInitialize.EndInit()
    {
        if (_initializationState != InitializationState.IsInitializing)
            // Cannot EndInit a GlyphRun that is not being initialized.
            throw new InvalidOperationException(SR.NotInInitialization);

        Initialize(_originalUri, _styleSimulations);
    }

    IDictionary<XmlLanguage, string> ITypefaceMetrics.AdjustedFaceNames
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface

            IDictionary<CultureInfo, string> adjustedFaceNames = _font.FaceNames;
            IDictionary<XmlLanguage, string> adjustedLanguageFaceNames =
                new Dictionary<XmlLanguage, string>(adjustedFaceNames.Count);

            foreach (var pair in adjustedFaceNames)
                adjustedLanguageFaceNames[XmlLanguage.GetLanguage(pair.Key.IetfLanguageTag)] = pair.Value;

            return adjustedLanguageFaceNames;
        }
    }


    double ITypefaceMetrics.CapsHeight => CapsHeight;

    double ITypefaceMetrics.XHeight => XHeight;

    bool ITypefaceMetrics.Symbol => Symbol;

    double ITypefaceMetrics.UnderlinePosition => UnderlinePosition;

    double ITypefaceMetrics.UnderlineThickness => UnderlineThickness;

    double ITypefaceMetrics.StrikethroughPosition => StrikethroughPosition;

    double ITypefaceMetrics.StrikethroughThickness => StrikethroughThickness;

    public StyleSimulations StyleSimulations
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            return _styleSimulations;
        }
        set
        {
            CheckInitializing();
            _styleSimulations = value;
        }
    }

    private void Initialize(Uri typefaceSource, StyleSimulations styleSimulations)
    {
        ArgumentNullException.ThrowIfNull(typefaceSource);

        if (!typefaceSource.IsAbsoluteUri)
            throw new ArgumentException(SR.UriNotAbsolute, nameof(typefaceSource));

        // remember the original Uri that contains face index
        _originalUri = typefaceSource;

        // split the Uri into the font source Uri and face index
        Util.SplitFontFaceIndex(typefaceSource, out var fontSourceUri, out var faceIndex);

        if (styleSimulations is not StyleSimulations.None
            and not StyleSimulations.ItalicSimulation
            and not StyleSimulations.BoldSimulation
            and not StyleSimulations.BoldItalicSimulation)
            throw new InvalidEnumArgumentException("styleSimulations", (int)styleSimulations, typeof(StyleSimulations));

        _styleSimulations = styleSimulations;

        var fontCollection = DWriteFactory.GetFontCollectionFromFile(fontSourceUri);
        using (var fontFaceDWrite = DWriteFactory.Instance.CreateFontFace(fontSourceUri,
                   (uint)faceIndex,
                   (FontSimulations)styleSimulations))
        {
            // This is the same behavior as 3.*. If we pass, for example, a path to a composite font file then a 
            // FileFormatException will be thrown!
            if (fontFaceDWrite == null) throw new FileFormatException(typefaceSource);
            _font = fontCollection.GetFontFromFontFace(fontFaceDWrite);
        }

        _fontFace = new FontFaceLayoutInfo(_font);

        _fontSource = new FontSource(fontSourceUri);


        _initializationState = InitializationState.IsInitialized; // fully initialized
    }


    public override int GetHashCode()
    {
        CheckInitialized();
        return _originalUri.GetHashCode() ^ (int)StyleSimulations;
    }

    public override bool Equals(object o)
    {
        CheckInitialized();
        if (o is not GlyphTypeface t)
            return false;

        return StyleSimulations == t.StyleSimulations
               && _originalUri == t._originalUri;
    }

    [CLSCompliant(false)]
    public Geometry GetGlyphOutline(ushort glyphIndex, double renderingEmSize, double hintingEmSize)
    {
        CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
        // NOTE: This parameter is unused, and should be deleted. Not worth a breaking change just for this though.
        return ComputeGlyphOutline(glyphIndex, false, renderingEmSize);
    }

    [CLSCompliant(false)]
    public byte[] ComputeSubset(ICollection<ushort> glyphs)
    {
        CheckInitialized(); // This can only be called on fully initialized GlyphTypeface

        ArgumentNullException.ThrowIfNull(glyphs);

        if (glyphs.Count <= 0)
            throw new ArgumentException(SR.CollectionNumberOfElementsMustBeGreaterThanZero, nameof(glyphs));

        if (glyphs.Count > ushort.MaxValue)
            throw new ArgumentException(SR.Format(SR.CollectionNumberOfElementsMustBeLessOrEqualTo, ushort.MaxValue),
                nameof(glyphs));

        var pinnedFontSource = FontSource.GetUnmanagedStream();

        try
        {
            TrueTypeFontDriver trueTypeDriver = new(pinnedFontSource, _originalUri);
            trueTypeDriver.SetFace(FaceIndex);

            return trueTypeDriver.ComputeFontSubset(glyphs);
        }
        catch (SEHException e)
        {
            throw Util.ConvertInPageException(FontSource, e);
        }
        finally
        {
            pinnedFontSource.Close();
        }
    }

    public Stream GetFontStream()
    {
        CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
        return FontSource.GetStream();
    }


    internal bool HasCharacter(uint unicodeValue)
    {
        return FontDWrite.HasCharacter(unicodeValue);
    }

    internal double GetAdvanceWidth(ushort glyph,
        float pixelsPerDip,
        TextFormattingMode textFormattingMode,
        bool isSideways)
    {
        CheckInitialized(); // This can only be called on fully initialized GlyphTypeface

        // We manually expand GetGlyphMetrics call because GetAdvanceWidth is a very frequently used function.
        // When we get to using GetAdvanceHeight for vertical writing, we need to consider doing the same optimization there.
        var glyphMetrics = GlyphMetrics(glyph, DesignEmHeight, pixelsPerDip, textFormattingMode, isSideways);

        return (double)glyphMetrics.AdvanceWidth / DesignEmHeight;
    }

    private double GetAdvanceHeight(ushort glyph,
        float pixelsPerDip,
        TextFormattingMode textFormattingMode,
        bool isSideways)
    {
        GetGlyphMetrics(
            glyph,
            1.0,
            1.0,
            pixelsPerDip,
            textFormattingMode,
            isSideways,
            out var aw,
            out var ah,
            out var lsb,
            out var rsb,
            out var tsb,
            out var bsb,
            out var baseline
        );
        return ah;
    }

    private unsafe GlyphMetrics GlyphMetrics(ushort glyphIndex,
        double emSize,
        float pixelsPerDip,
        TextFormattingMode textFormattingMode,
        bool isSideways)
    {
#if WPF_XPLAT
        if (_font == null) return CreateVeloraGlyphMetrics();
#endif
        GlyphMetrics glyphMetrics;

        var fontFaceDWrite = _font.GetFontFace();
        try
        {
            if (glyphIndex >= fontFaceDWrite.GlyphCount)
                throw new ArgumentOutOfRangeException(nameof(glyphIndex),
                    SR.Format(SR.GlyphIndexOutOfRange, glyphIndex));

            glyphMetrics = new GlyphMetrics();

            if (textFormattingMode == TextFormattingMode.Ideal)
                // We can safely pass pointers to glyphIndex and glyphMetrics since both are value types and are allocated on the stack.
                fontFaceDWrite.GetDesignGlyphMetrics(&glyphIndex, 1, &glyphMetrics);
            else
                // We can safely pass pointers to glyphIndex and glyphMetrics since both are value types and are allocated on the stack.
                fontFaceDWrite.GetDisplayGlyphMetrics(&glyphIndex, 1, &glyphMetrics, checked((float)emSize),
                    textFormattingMode != TextFormattingMode.Display, isSideways, pixelsPerDip);
        }
        finally
        {
            fontFaceDWrite.Release();
        }

        return glyphMetrics;
    }

    private unsafe void GlyphMetrics(ushort* pGlyphIndices, int characterCount, GlyphMetrics* pGlyphMetrics,
        double emSize,
        float pixelsPerDip, TextFormattingMode textFormattingMode, bool isSideways)
    {
#if WPF_XPLAT
        if (_font == null)
        {
            var fallback = CreateVeloraGlyphMetrics();
            for (var i = 0; i < characterCount; i++) pGlyphMetrics[i] = fallback;
            return;
        }
#endif
        var fontFaceDWrite = _font.GetFontFace();
        try
        {
            if (textFormattingMode == TextFormattingMode.Ideal)
                fontFaceDWrite.GetDesignGlyphMetrics(pGlyphIndices, checked((uint)characterCount), pGlyphMetrics);
            else
                fontFaceDWrite.GetDisplayGlyphMetrics(pGlyphIndices, checked((uint)characterCount), pGlyphMetrics,
                    checked((float)emSize), textFormattingMode != TextFormattingMode.Display, isSideways, pixelsPerDip);
        }
        finally
        {
            fontFaceDWrite.Release();
        }
    }

    private double GetLeftSidebearing(ushort glyph,
        float pixelsPerDip,
        TextFormattingMode textFormattingMode,
        bool isSideways)
    {
        return (double)GlyphMetrics(glyph, DesignEmHeight, pixelsPerDip, textFormattingMode, isSideways)
            .LeftSideBearing / DesignEmHeight;
    }

    private double GetRightSidebearing(ushort glyph,
        float pixelsPerDip,
        TextFormattingMode textFormattingMode,
        bool isSideways)
    {
        return (double)GlyphMetrics(glyph, DesignEmHeight, pixelsPerDip, textFormattingMode, isSideways)
            .RightSideBearing / DesignEmHeight;
    }

    private double GetTopSidebearing(ushort glyph,
        float pixelsPerDip,
        TextFormattingMode textFormattingMode,
        bool isSideways)
    {
        return (double)GlyphMetrics(glyph, DesignEmHeight, pixelsPerDip, textFormattingMode, isSideways)
            .TopSideBearing / DesignEmHeight;
    }

    private double GetBottomSidebearing(ushort glyph,
        float pixelsPerDip,
        TextFormattingMode textFormattingMode,
        bool isSideways)
    {
        return (double)GlyphMetrics(glyph, DesignEmHeight, pixelsPerDip, textFormattingMode, isSideways)
            .BottomSideBearing / DesignEmHeight;
    }

    private double GetBaseline(ushort glyph,
        float pixelsPerDip,
        TextFormattingMode textFormattingMode,
        bool isSideways)
    {
        var glyphMetrics = GlyphMetrics(glyph, DesignEmHeight, pixelsPerDip, textFormattingMode, isSideways);
        return BaselineHelper(glyphMetrics) / DesignEmHeight;
    }

    internal static double BaselineHelper(GlyphMetrics metrics)
    {
        return -1 * ((double)metrics.BottomSideBearing + metrics.VerticalOriginY - metrics.AdvanceHeight);
    }

    internal void GetGlyphMetrics(
        ushort glyph,
        double renderingEmSize,
        double scalingFactor,
        float pixelsPerDip,
        TextFormattingMode textFormattingMode,
        bool isSideways,
        out double aw,
        out double ah,
        out double lsb,
        out double rsb,
        out double tsb,
        out double bsb,
        out double baseline
    )
    {
        CheckInitialized(); // This can only be called on fully initialized GlyphTypeface

        var glyphMetrics = GlyphMetrics(glyph, renderingEmSize, pixelsPerDip, textFormattingMode, isSideways);

        var designToEm = renderingEmSize / DesignEmHeight;

        if (TextFormattingMode.Display == textFormattingMode)
        {
            aw = TextFormatterImp.RoundDipForDisplayMode(designToEm * glyphMetrics.AdvanceWidth, pixelsPerDip) *
                 scalingFactor;
            ah = TextFormatterImp.RoundDipForDisplayMode(designToEm * glyphMetrics.AdvanceHeight, pixelsPerDip) *
                 scalingFactor;
            lsb = TextFormatterImp.RoundDipForDisplayMode(designToEm * glyphMetrics.LeftSideBearing, pixelsPerDip) *
                  scalingFactor;
            rsb = TextFormatterImp.RoundDipForDisplayMode(designToEm * glyphMetrics.RightSideBearing, pixelsPerDip) *
                  scalingFactor;
            tsb = TextFormatterImp.RoundDipForDisplayMode(designToEm * glyphMetrics.TopSideBearing, pixelsPerDip) *
                  scalingFactor;
            bsb = TextFormatterImp.RoundDipForDisplayMode(designToEm * glyphMetrics.BottomSideBearing, pixelsPerDip) *
                  scalingFactor;
            baseline =
                TextFormatterImp.RoundDipForDisplayMode(designToEm * BaselineHelper(glyphMetrics), pixelsPerDip) *
                scalingFactor;
        }
        else
        {
            aw = designToEm * glyphMetrics.AdvanceWidth * scalingFactor;
            ah = designToEm * glyphMetrics.AdvanceHeight * scalingFactor;
            lsb = designToEm * glyphMetrics.LeftSideBearing * scalingFactor;
            rsb = designToEm * glyphMetrics.RightSideBearing * scalingFactor;
            tsb = designToEm * glyphMetrics.TopSideBearing * scalingFactor;
            bsb = designToEm * glyphMetrics.BottomSideBearing * scalingFactor;
            baseline = designToEm * BaselineHelper(glyphMetrics) * scalingFactor;
        }
    }

    internal void GetGlyphMetrics(
        ushort[] glyphs,
        int glyphsLength,
        double renderingEmSize,
        float pixelsPerDip,
        TextFormattingMode textFormattingMode,
        bool isSideways,
        GlyphMetrics[] glyphMetrics
    )
    {
        CheckInitialized(); // This can only be called on fully initialized GlyphTypeface

        Invariant.Assert(glyphsLength <= glyphs.Length);

        unsafe
        {
            fixed (GlyphMetrics* pGlyphMetrics = glyphMetrics)
            {
                fixed (ushort* pGlyphs = &glyphs[0])
                {
                    GlyphMetrics(pGlyphs, glyphsLength, pGlyphMetrics, renderingEmSize, pixelsPerDip,
                        textFormattingMode, isSideways);
                }
            }
        }
    }

    internal Geometry ComputeGlyphOutline(ushort glyphIndex,
        bool sideways,
        double renderingEmSize)
    {
        CheckInitialized();

        unsafe
        {
            byte* pMilPathGeometry;
            uint size;
            FillRule fillRule;

            var fontFaceDWrite = _font.GetFontFace();
            try
            {
                HRESULT.Check(UnsafeNativeMethods.MilCoreApi.MilGlyphRun_GetGlyphOutline(
                    fontFaceDWrite.DWriteFontFaceAddRef, // Released in this native code function
                    glyphIndex,
                    sideways,
                    renderingEmSize,
                    out pMilPathGeometry,
                    out size,
                    out fillRule
                ));
            }
            finally
            {
                fontFaceDWrite.Release();
            }

            Geometry.PathGeometryData pathGeoData = new();
            var data = new byte[size];
            Marshal.Copy(new IntPtr(pMilPathGeometry), data, 0, checked((int)size));

            // Delete the memory we allocated in native code.
            HRESULT.Check(UnsafeNativeMethods.MilCoreApi.MilGlyphRun_ReleasePathGeometryData(
                pMilPathGeometry
            ));

            pathGeoData.SerializedData = data;
            pathGeoData.FillRule = fillRule;
            pathGeoData.Matrix = CompositionResourceManager.MatrixToMilMatrix3x2D(Matrix.Identity);

            PathStreamGeometryContext ctx = new(fillRule, null);
            PathGeometry.ParsePathGeometryData(pathGeoData, ctx);

            return ctx.GetPathGeometry();
        }
    }

    internal unsafe void GetAdvanceWidthsUnshaped(
        char* unsafeCharString,
        int stringLength,
        double emSize,
        float pixelsPerDip,
        double scalingFactor,
        int* advanceWidthsUnshaped,
        bool nullFont,
        TextFormattingMode textFormattingMode,
        bool isSideways
    )
    {
        CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
        Invariant.Assert(stringLength > 0);

        if (!nullFont)
        {
            CharacterBufferRange charBufferRange = new(unsafeCharString, stringLength);
            var glyphMetrics = BufferCache.GetGlyphMetrics(stringLength);

            GetGlyphMetricsOptimized(charBufferRange,
                emSize,
                pixelsPerDip,
                textFormattingMode,
                isSideways,
                glyphMetrics
            );

            if (TextFormattingMode.Display == textFormattingMode)
            {
                var designToEm = emSize / DesignEmHeight;
                for (var i = 0; i < stringLength; i++)
                    advanceWidthsUnshaped[i] =
                        (int)Math.Round(
                            TextFormatterImp.RoundDipForDisplayMode(glyphMetrics[i].AdvanceWidth * designToEm,
                                pixelsPerDip) * scalingFactor);
            }
            else
            {
                var designToEm = emSize * scalingFactor / DesignEmHeight;
                for (var i = 0; i < stringLength; i++)
                    advanceWidthsUnshaped[i] = (int)Math.Round(glyphMetrics[i].AdvanceWidth * designToEm);
            }

            BufferCache.ReleaseGlyphMetrics(glyphMetrics);
        }
        else
        {
            var missingGlyphWidth =
                (int)Math.Round(
                    TextFormatterImp.RoundDip(emSize * GetAdvanceWidth(0, pixelsPerDip, textFormattingMode, isSideways),
                        pixelsPerDip, textFormattingMode) * scalingFactor);
            for (var i = 0; i < stringLength; i++) advanceWidthsUnshaped[i] = missingGlyphWidth;
        }
    }

    internal GlyphRun ComputeUnshapedGlyphRun(
        Point origin,
        CharacterBufferRange charBufferRange,
        IList<double> charWidths,
        double emSize,
        float pixelsPerDip,
        double emHintingSize,
        bool nullGlyph,
        CultureInfo cultureInfo,
        string deviceFontName,
        TextFormattingMode textFormattingMode
    )
    {
        Debug.Assert(charBufferRange.Length > 0);

        CheckInitialized(); // This can only be called on fully initialized GlyphTypeface

        var nominalGlyphs = new ushort[charBufferRange.Length];

        // compute glyph positions

        if (nullGlyph)
            for (var i = 0; i < charBufferRange.Length; i++)
                nominalGlyphs[i] = 0;
        else
            GetGlyphIndicesOptimized(charBufferRange, nominalGlyphs, pixelsPerDip);

        return GlyphRun.TryCreate(
            this,
            0, // bidiLevel
            false, // sideway
            emSize,
            pixelsPerDip,
            nominalGlyphs,
            origin,
            charWidths,
            null, // glyphOffsets
            new PartialList<char>(charBufferRange.CharacterBuffer, charBufferRange.OffsetToFirstChar,
                charBufferRange.Length),
            deviceFontName, // device font
            null, // 1:1 mapping
            null, // caret stops at every codepoint
            XmlLanguage.GetLanguage(cultureInfo.IetfLanguageTag),
            textFormattingMode
        );
    }

    internal void GetGlyphIndicesOptimized(CharacterBufferRange characters, ushort[] glyphIndices, float pixelsPerDip)
    {
        // We don't need to pass real emSize, widths, TextFormattingMode and isSideways parameters, because 
        // they only matter for advance widths and we're only interested in getting glyph indices
        GetGlyphMetricsOptimized(characters, 0.0f, pixelsPerDip, glyphIndices, null, TextFormattingMode.Ideal, false);
    }

    internal void GetGlyphMetricsOptimized(CharacterBufferRange characters,
        double emSize,
        float pixelsPerDip,
        TextFormattingMode textFormattingMode,
        bool isSideways,
        GlyphMetrics[] glyphMetrics)
    {
        GetGlyphMetricsOptimized(characters, emSize, pixelsPerDip, null, glyphMetrics, textFormattingMode, isSideways);
    }

    internal void GetGlyphMetricsOptimized(CharacterBufferRange characters,
        double emSize,
        float pixelsPerDip,
        ushort[] glyphIndices,
        GlyphMetrics[] glyphMetrics,
        TextFormattingMode textFormattingMode,
        bool isSideways)
    {
        Debug.Assert(glyphIndices != null || glyphMetrics != null);

        if (characters.Length * sizeof(uint) < GlyphRun.MaxStackAlloc)
        {
            unsafe
            {
                var pCodepoints = stackalloc uint[characters.Length];
                for (var i = 0; i < characters.Length; i++) pCodepoints[i] = characters[i];
                GetGlyphMetricsAndIndicesOptimized(pCodepoints, characters.Length, emSize, pixelsPerDip, glyphIndices,
                    glyphMetrics, textFormattingMode, isSideways);
            }
        }
        else
        {
            var codepoints = new uint[characters.Length];
            for (var i = 0; i < characters.Length; i++) codepoints[i] = characters[i];
            unsafe
            {
                fixed (uint* pCodepoints = &codepoints[0])
                {
                    GetGlyphMetricsAndIndicesOptimized(pCodepoints, characters.Length, emSize, pixelsPerDip,
                        glyphIndices, glyphMetrics, textFormattingMode, isSideways);
                }
            }
        }
    }

    private unsafe void GetGlyphMetricsAndIndicesOptimized(uint* pCodepoints,
        int characterCount,
        double emSize,
        float pixelsPerDip,
        ushort[] glyphIndices,
        GlyphMetrics[] glyphMetrics,
        TextFormattingMode textFormattingMode,
        bool isSideways)
    {
        var releaseIndices = false;

        if (glyphIndices == null)
        {
            glyphIndices = BufferCache.GetUShorts(characterCount);
            releaseIndices = true;
        }

        fixed (ushort* pGlyphIndices = &glyphIndices[0])
        {
#if WPF_XPLAT
            if (_fontFace == null)
                for (var i = 0; i < characterCount; i++)
                {
                    var cp = pCodepoints[i];
                    pGlyphIndices[i] = (ushort)(cp == ' ' ? 1 : cp is > 0 and < ushort.MaxValue ? cp : 1);
                }
            else
#endif
                _fontFace.CharacterMap.TryGetValues(pCodepoints, checked((uint)characterCount), pGlyphIndices);

            if (glyphMetrics != null)
                fixed (GlyphMetrics* pGlyphMetrics = &glyphMetrics[0])
                {
                    GlyphMetrics(pGlyphIndices, characterCount, pGlyphMetrics, emSize, pixelsPerDip, textFormattingMode,
                        isSideways);
                }
        }

        if (releaseIndices) BufferCache.ReleaseUShorts(glyphIndices);
    }

#if WPF_XPLAT
    private GlyphMetrics CreateVeloraGlyphMetrics()
    {
        var em = VeloraFontMetrics.UnitsPerEm > 0 ? VeloraFontMetrics.UnitsPerEm : (ushort)1000;
        var ascent = VeloraFontMetrics.Ascent > 0 ? VeloraFontMetrics.Ascent : em * 0.8f;
        var descent = VeloraFontMetrics.Descent >= 0 ? VeloraFontMetrics.Descent : em * 0.2f;
        return new GlyphMetrics
        {
            LeftSideBearing = 0,
            AdvanceWidth = em,
            RightSideBearing = 0,
            TopSideBearing = 0,
            AdvanceHeight = (uint)Math.Max(1, (int)Math.Round(ascent + descent)),
            BottomSideBearing = 0,
            VerticalOriginY = (int)Math.Round(ascent)
        };
    }
#endif


    private IDictionary<CultureInfo, string> GetFontInfo(InformationalStringID informationalStringID)
    {
        if (_font.GetInformationalStrings(informationalStringID, out var localizedStrings)) return localizedStrings;

        return new LocalizedStrings();
    }

    private void CheckInitialized()
    {
        if (_initializationState != InitializationState.IsInitialized)
            throw new InvalidOperationException(SR.InitializationIncomplete);
    }

    private void CheckInitializing()
    {
        if (_initializationState != InitializationState.IsInitializing)
            throw new InvalidOperationException(SR.NotInInitialization);
    }

    private GlyphIndexer CreateGlyphIndexer(GlyphAccessor accessor)
    {
        GlyphIndexer indexer;

        var fontFaceDWrite = _font.GetFontFace();
        try
        {
            indexer = new GlyphIndexer(accessor, fontFaceDWrite.GlyphCount);
        }
        finally
        {
            fontFaceDWrite.Release();
        }

        return indexer;
    }


    private delegate double GlyphAccessor(ushort glyphIndex, float pixelsPerDip, TextFormattingMode textFormattingMode,
        bool isSideways);

    private class GlyphIndexer : IDictionary<ushort, double>
    {
        private readonly GlyphAccessor _accessor;
        private readonly ushort _numberOfGlyphs;

        internal GlyphIndexer(GlyphAccessor accessor, ushort numberOfGlyphs)
        {
            _accessor = accessor;
            _numberOfGlyphs = numberOfGlyphs;
        }


        public void Add(ushort key, double value)
        {
            throw new NotSupportedException();
        }

        public bool ContainsKey(ushort key)
        {
            return key < _numberOfGlyphs;
        }

        public ICollection<ushort> Keys => new SequentialUshortCollection(_numberOfGlyphs);

        public bool Remove(ushort key)
        {
            throw new NotSupportedException();
        }

        public bool TryGetValue(ushort key, out double value)
        {
            if (ContainsKey(key))
            {
                value = this[key];
                return true;
            }

            value = new double();
            return false;
        }

        public ICollection<double> Values => new ValueCollection(this);

        public double this[ushort key]
        {
            get =>
                // ?????? hardcoded 1.0 as pixelsPerDip, as this is for Ideal Mode, and therefore will not be needed.
                // Discuss implications.
                _accessor(key, (float)1.0, TextFormattingMode.Ideal, false);
            set => throw new NotSupportedException();
        }


        public void Add(KeyValuePair<ushort, double> item)
        {
            throw new NotSupportedException();
        }

        public void Clear()
        {
            throw new NotSupportedException();
        }

        public bool Contains(KeyValuePair<ushort, double> item)
        {
            return ContainsKey(item.Key);
        }

        public void CopyTo(KeyValuePair<ushort, double>[] array, int arrayIndex)
        {
            ArgumentNullException.ThrowIfNull(array);

            if (array.Rank != 1) throw new ArgumentException(SR.Collection_BadRank);

            // The extra "arrayIndex >= array.Length" check in because even if _collection.Count
            // is 0 the index is not allowed to be equal or greater than the length
            // (from the MSDN ICollection docs)
            ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(arrayIndex, array.Length);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(arrayIndex, array.Length - Count);

            for (ushort i = 0; i < Count; ++i)
                array[arrayIndex + i] = new KeyValuePair<ushort, double>(i, this[i]);
        }

        public int Count => _numberOfGlyphs;

        public bool IsReadOnly => true;

        public bool Remove(KeyValuePair<ushort, double> item)
        {
            throw new NotSupportedException();
        }


        public IEnumerator<KeyValuePair<ushort, double>> GetEnumerator()
        {
            for (ushort i = 0; i < Count; ++i)
                yield return new KeyValuePair<ushort, double>(i, this[i]);
        }


        IEnumerator IEnumerable.GetEnumerator()
        {
            return this.GetEnumerator();
        }


        private class ValueCollection : ICollection<double>
        {
            private readonly GlyphIndexer _glyphIndexer;

            public ValueCollection(GlyphIndexer glyphIndexer)
            {
                _glyphIndexer = glyphIndexer;
            }


            public void Add(double item)
            {
                throw new NotSupportedException();
            }

            public void Clear()
            {
                throw new NotSupportedException();
            }

            public bool Contains(double item)
            {
                foreach (var d in this)
                    if (d == item)
                        return true;
                return false;
            }

            public void CopyTo(double[] array, int arrayIndex)
            {
                ArgumentNullException.ThrowIfNull(array);

                if (array.Rank != 1) throw new ArgumentException(SR.Collection_BadRank);

                // The extra "arrayIndex >= array.Length" check in because even if _collection.Count
                // is 0 the index is not allowed to be equal or greater than the length
                // (from the MSDN ICollection docs)
                ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);
                ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(arrayIndex, array.Length);
                ArgumentOutOfRangeException.ThrowIfGreaterThan(arrayIndex, array.Length - Count);

                for (ushort i = 0; i < Count; ++i)
                    array[arrayIndex + i] = _glyphIndexer[i];
            }

            public int Count => _glyphIndexer._numberOfGlyphs;

            public bool IsReadOnly => true;

            public bool Remove(double item)
            {
                throw new NotSupportedException();
            }


            public IEnumerator<double> GetEnumerator()
            {
                for (ushort i = 0; i < Count; ++i)
                    yield return _glyphIndexer[i];
            }


            IEnumerator IEnumerable.GetEnumerator()
            {
                return this.GetEnumerator();
            }
        }
    }

    private enum InitializationState
    {
        Uninitialized,

        IsInitializing,

        IsInitialized
    }

#if WPF_XPLAT
    internal FontFaceId VeloraFontFaceId { get; }
    internal FontMetrics VeloraFontMetrics { get; }

    internal GlyphTypeface(
        FontFaceId fontFaceId,
        FontMetrics metrics,
        Uri typefaceSource = null,
        StyleSimulations styleSimulations = StyleSimulations.None)
    {
        VeloraFontFaceId = fontFaceId;
        VeloraFontMetrics = metrics;
        _originalUri = typefaceSource ?? new Uri("xplat://font");
        _styleSimulations = styleSimulations;
        _initializationState = InitializationState.IsInitialized;
    }
#endif


    // The next several properties return non CLS-compliant types.
    // For now, suppress the compiler warning.

#pragma warning disable 3003

    public IDictionary<ushort, double> AdvanceWidths
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            return CreateGlyphIndexer(GetAdvanceWidth);
        }
    }

    public IDictionary<ushort, double> AdvanceHeights
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            return CreateGlyphIndexer(GetAdvanceHeight);
        }
    }

    public IDictionary<ushort, double> LeftSideBearings
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            return CreateGlyphIndexer(GetLeftSidebearing);
        }
    }

    public IDictionary<ushort, double> RightSideBearings
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            return CreateGlyphIndexer(GetRightSidebearing);
        }
    }

    public IDictionary<ushort, double> TopSideBearings
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            return CreateGlyphIndexer(GetTopSidebearing);
        }
    }

    public IDictionary<ushort, double> BottomSideBearings
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            return CreateGlyphIndexer(GetBottomSidebearing);
        }
    }

    public IDictionary<ushort, double> DistancesFromHorizontalBaselineToBlackBoxBottom
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
            return CreateGlyphIndexer(GetBaseline);
        }
    }

    public IDictionary<int, ushort> CharacterToGlyphMap
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphTypeface
#if WPF_XPLAT
            if (_fontFace == null) return new Dictionary<int, ushort>();
#endif
            return _fontFace.CharacterMap;
        }
    }

#pragma warning restore 3003
}