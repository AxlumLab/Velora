// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Glyphs element for fixed text rendering.
//
// Spec: Glyphs element and GlyphRun object.htm
//

using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Navigation;
using MS.Internal;
using MS.Internal.PresentationFramework;
using MS.Internal.Utility;

namespace System.Windows.Documents;

public sealed class Glyphs : FrameworkElement, IUriContext
{
    private const double EmMultiplier = 100.0;

    public static readonly DependencyProperty FillProperty
        = DependencyProperty.Register(
            "Fill",
            typeof(Brush),
            typeof(Glyphs),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.None,
                FillChanged,
                null)
        );

    public static readonly DependencyProperty IndicesProperty =
        DependencyProperty.Register("Indices", typeof(string), typeof(Glyphs),
            new FrameworkPropertyMetadata(string.Empty,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                GlyphRunPropertyChanged));

    public static readonly DependencyProperty UnicodeStringProperty =
        DependencyProperty.Register("UnicodeString", typeof(string), typeof(Glyphs),
            new FrameworkPropertyMetadata(string.Empty,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                GlyphRunPropertyChanged));

    public static readonly DependencyProperty CaretStopsProperty =
        DependencyProperty.Register("CaretStops", typeof(string), typeof(Glyphs),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender,
                GlyphRunPropertyChanged));

    public static readonly DependencyProperty FontRenderingEmSizeProperty =
        DependencyProperty.Register("FontRenderingEmSize", typeof(double), typeof(Glyphs),
            new FrameworkPropertyMetadata(0.0,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                GlyphRunPropertyChanged));

    public static readonly DependencyProperty OriginXProperty =
        DependencyProperty.Register("OriginX", typeof(double), typeof(Glyphs),
            new FrameworkPropertyMetadata(double.NaN,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OriginPropertyChanged));

    public static readonly DependencyProperty OriginYProperty =
        DependencyProperty.Register("OriginY", typeof(double), typeof(Glyphs),
            new FrameworkPropertyMetadata(double.NaN,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OriginPropertyChanged));

    public static readonly DependencyProperty FontUriProperty =
        DependencyProperty.Register("FontUri", typeof(Uri), typeof(Glyphs),
            new FrameworkPropertyMetadata(null,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                GlyphRunPropertyChanged));

    public static readonly DependencyProperty StyleSimulationsProperty =
        DependencyProperty.Register("StyleSimulations", typeof(StyleSimulations), typeof(Glyphs),
            new FrameworkPropertyMetadata(StyleSimulations.None,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                GlyphRunPropertyChanged));

    public static readonly DependencyProperty IsSidewaysProperty =
        DependencyProperty.Register("IsSideways", typeof(bool), typeof(Glyphs),
            new FrameworkPropertyMetadata(false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                GlyphRunPropertyChanged));

    public static readonly DependencyProperty BidiLevelProperty =
        DependencyProperty.Register("BidiLevel", typeof(int), typeof(Glyphs),
            new FrameworkPropertyMetadata(0,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                GlyphRunPropertyChanged));

    public static readonly DependencyProperty DeviceFontNameProperty =
        DependencyProperty.Register("DeviceFontName", typeof(string), typeof(Glyphs),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender,
                GlyphRunPropertyChanged));

    private Point _glyphRunOrigin;


    private LayoutDependentGlyphRunProperties _glyphRunProperties;

    private GlyphRun _measurementGlyphRun;

    public Brush Fill
    {
        get => (Brush)GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    public string Indices
    {
        get => (string)GetValue(IndicesProperty);
        set => SetValue(IndicesProperty, value);
    }

    public string UnicodeString
    {
        get => (string)GetValue(UnicodeStringProperty);
        set => SetValue(UnicodeStringProperty, value);
    }

    public string CaretStops
    {
        get => (string)GetValue(CaretStopsProperty);
        set => SetValue(CaretStopsProperty, value);
    }

    [TypeConverter(
        $"System.Windows.FontSizeConverter, PresentationFramework, Version={BuildInfo.WCP_VERSION}, Culture=neutral, PublicKeyToken={BuildInfo.WCP_PUBLIC_KEY_TOKEN}, Custom=null")]
    public double FontRenderingEmSize
    {
        get => (double)GetValue(FontRenderingEmSizeProperty);
        set => SetValue(FontRenderingEmSizeProperty, value);
    }

    [TypeConverter(
        $"System.Windows.LengthConverter, PresentationFramework, Version={BuildInfo.WCP_VERSION}, Culture=neutral, PublicKeyToken={BuildInfo.WCP_PUBLIC_KEY_TOKEN}, Custom=null")]
    public double OriginX
    {
        get => (double)GetValue(OriginXProperty);
        set => SetValue(OriginXProperty, value);
    }

    [TypeConverter(
        $"System.Windows.LengthConverter, PresentationFramework, Version={BuildInfo.WCP_VERSION}, Culture=neutral, PublicKeyToken={BuildInfo.WCP_PUBLIC_KEY_TOKEN}, Custom=null")]
    public double OriginY
    {
        get => (double)GetValue(OriginYProperty);
        set => SetValue(OriginYProperty, value);
    }

    public Uri FontUri
    {
        get => (Uri)GetValue(FontUriProperty);
        set => SetValue(FontUriProperty, value);
    }

    public StyleSimulations StyleSimulations
    {
        get => (StyleSimulations)GetValue(StyleSimulationsProperty);
        set => SetValue(StyleSimulationsProperty, value);
    }

    public bool IsSideways
    {
        get => (bool)GetValue(IsSidewaysProperty);
        set => SetValue(IsSidewaysProperty, value);
    }

    public int BidiLevel
    {
        get => (int)GetValue(BidiLevelProperty);
        set => SetValue(BidiLevelProperty, value);
    }

    public string DeviceFontName
    {
        get => (string)GetValue(DeviceFontNameProperty);
        set => SetValue(DeviceFontNameProperty, value);
    }


    internal GlyphRun MeasurementGlyphRun
    {
        get
        {
            if (_glyphRunProperties == null || _measurementGlyphRun == null) ComputeMeasurementGlyphRunAndOrigin();
            return _measurementGlyphRun;
        }
    }


    Uri IUriContext.BaseUri
    {
        get => (Uri)GetValue(BaseUriHelper.BaseUriProperty);
        set => SetValue(BaseUriHelper.BaseUriProperty, value);
    }

    public GlyphRun ToGlyphRun()
    {
        ComputeMeasurementGlyphRunAndOrigin();
        if (_measurementGlyphRun == null)
            return null;
        Debug.Assert(_glyphRunProperties != null);

        return _measurementGlyphRun;
    }


    protected override Size ArrangeOverride(Size finalSize)
    {
        base.ArrangeOverride(finalSize);

        _measurementGlyphRun?.ComputeInkBoundingBox();

        return finalSize;
    }

    protected override void OnRender(DrawingContext context)
    {
        if (_glyphRunProperties == null || _measurementGlyphRun == null)
            return;

        context.PushGuidelineY1(_glyphRunOrigin.Y);
        try
        {
            context.DrawGlyphRun(Fill, _measurementGlyphRun);
        }
        finally
        {
            context.Pop();
        }
    }

    protected override Size MeasureOverride(Size constraint)
    {
        ComputeMeasurementGlyphRunAndOrigin();

        if (_measurementGlyphRun == null)
            return new Size();

        var designRect = _measurementGlyphRun.ComputeAlignmentBox();

        designRect.Offset(_glyphRunOrigin.X, _glyphRunOrigin.Y);

        return new Size(
            Math.Max(0, designRect.Right),
            Math.Max(0, designRect.Bottom)
        );
    }


    private void ComputeMeasurementGlyphRunAndOrigin()
    {
        if (_glyphRunProperties == null)
        {
            _measurementGlyphRun = null;
            ParseGlyphRunProperties();

            if (_glyphRunProperties == null) return;
        }
        else if (_measurementGlyphRun != null)
        {
            return;
        }

        var leftToRight = (BidiLevel & 1) == 0;

        var haveOriginX = !double.IsNaN(OriginX);
        var haveOriginY = !double.IsNaN(OriginY);

        var measurementGlyphRunOriginValid = false;

        Rect alignmentRect = new();
        if (haveOriginX && haveOriginY && leftToRight)
        {
            _measurementGlyphRun = _glyphRunProperties.CreateGlyphRun(new Point(OriginX, OriginY), Language);
            measurementGlyphRunOriginValid = true;
        }
        else
        {
            _measurementGlyphRun = _glyphRunProperties.CreateGlyphRun(new Point(), Language);
            // compute alignment box for origins
            alignmentRect = _measurementGlyphRun.ComputeAlignmentBox();
        }

        if (haveOriginX)
            _glyphRunOrigin.X = OriginX;
        else
            _glyphRunOrigin.X = leftToRight ? 0 : alignmentRect.Width;

        if (haveOriginY)
            _glyphRunOrigin.Y = OriginY;
        else
            _glyphRunOrigin.Y = -alignmentRect.Y;

        if (!measurementGlyphRunOriginValid)
            _measurementGlyphRun = _glyphRunProperties.CreateGlyphRun(_glyphRunOrigin, Language);
    }

    private void ParseCaretStops(LayoutDependentGlyphRunProperties glyphRunProperties)
    {
        var caretStopsString = CaretStops;
        if (string.IsNullOrEmpty(caretStopsString))
        {
            glyphRunProperties.caretStops = null;
            return;
        }

        // Caret stop count should be equal to the number of UTF16 code points in the glyph run plus one.
        // Logic below is similar to GlyphRun.CodepointCount property.

        int caretStopCount;

        if (!string.IsNullOrEmpty(glyphRunProperties.unicodeString))
        {
            caretStopCount = glyphRunProperties.unicodeString.Length + 1;
        }
        else
        {
            if (glyphRunProperties.clusterMap != null && glyphRunProperties.clusterMap.Length != 0)
            {
                caretStopCount = glyphRunProperties.clusterMap.Length + 1;
            }
            else
            {
                Debug.Assert(glyphRunProperties.glyphIndices != null);
                caretStopCount = glyphRunProperties.glyphIndices.Length + 1;
            }
        }

        var caretStops = new bool[caretStopCount];

        var i = 0;
        foreach (var c in caretStopsString)
        {
            if (char.IsWhiteSpace(c))
                continue;

            int nibble;

            if (c is >= '0' and <= '9')
                nibble = c - '0';
            else if (c is >= 'a' and <= 'f')
                nibble = c - 'a' + 10;
            else if (c is >= 'A' and <= 'F')
                nibble = c - 'A' + 10;
            else
                throw new ArgumentException(SR.GlyphsCaretStopsContainsHexDigits, "CaretStops");

            Debug.Assert(nibble is >= 0 and <= 15);

            if ((nibble & 8) != 0)
            {
                if (i >= caretStops.Length)
                    throw new ArgumentException(SR.GlyphsCaretStopsLengthCorrespondsToUnicodeString, "CaretStops");
                caretStops[i] = true;
            }

            ++i;
            if ((nibble & 4) != 0)
            {
                if (i >= caretStops.Length)
                    throw new ArgumentException(SR.GlyphsCaretStopsLengthCorrespondsToUnicodeString, "CaretStops");
                caretStops[i] = true;
            }

            ++i;
            if ((nibble & 2) != 0)
            {
                if (i >= caretStops.Length)
                    throw new ArgumentException(SR.GlyphsCaretStopsLengthCorrespondsToUnicodeString, "CaretStops");
                caretStops[i] = true;
            }

            ++i;
            if ((nibble & 1) != 0)
            {
                if (i >= caretStops.Length)
                    throw new ArgumentException(SR.GlyphsCaretStopsLengthCorrespondsToUnicodeString, "CaretStops");
                caretStops[i] = true;
            }

            ++i;
        }

        // If the number of entries in the caret stop specification string is less than the number of code points,
        // set the remaining caret stop values to true.
        while (i < caretStops.Length) caretStops[i++] = true;
        glyphRunProperties.caretStops = caretStops;
    }

    private void ParseGlyphRunProperties()
    {
        LayoutDependentGlyphRunProperties glyphRunProperties = null;
        var uri = FontUri;

        if (uri != null)
        {
            // Indices and UnicodeString cannot both be empty.
            if (string.IsNullOrEmpty(UnicodeString) && string.IsNullOrEmpty(Indices))
                throw new ArgumentException(SR.GlyphsUnicodeStringAndIndicesCannotBothBeEmpty);

            glyphRunProperties = new LayoutDependentGlyphRunProperties(GetDpi().PixelsPerDip);

            if (!uri.IsAbsoluteUri) uri = BindUriHelper.GetResolvedUri(BaseUriHelper.GetBaseUri(this), uri);

            // Package-boundary guard. When this Glyphs element is loaded
            // inside an XPS package context, reject any FontUri that
            // escapes the package. This ensures that font resources
            // referenced within XPS documents remain contained within the
            // same package, consistent with the XPS specification.
            XpsLoadingContext.EnforcePackageRelativeUri(BaseUriHelper.GetBaseUri(this), uri);
            glyphRunProperties.glyphTypeface = new GlyphTypeface(uri, StyleSimulations);

            glyphRunProperties.unicodeString = UnicodeString;
            glyphRunProperties.sideways = IsSideways;
            glyphRunProperties.deviceFontName = DeviceFontName;

            // parse the Indices property
            var glyphCount = ParseGlyphsProperty(
                glyphRunProperties.glyphTypeface,
                glyphRunProperties.unicodeString,
                glyphRunProperties.sideways,
                out var parsedGlyphs,
                out glyphRunProperties.clusterMap);

            Debug.Assert(parsedGlyphs.Count == glyphCount);

            glyphRunProperties.glyphIndices = new ushort[glyphCount];
            glyphRunProperties.advanceWidths = new double[glyphCount];

            ParseCaretStops(glyphRunProperties);

            // Delay creating glyphOffsets array because in many common cases it will contain only zeroed entries.
            glyphRunProperties.glyphOffsets = null;

            var i = 0;

            glyphRunProperties.fontRenderingSize = FontRenderingEmSize;
            glyphRunProperties.bidiLevel = BidiLevel;

            var fromEmToMil = glyphRunProperties.fontRenderingSize / EmMultiplier;

            foreach (var parsedGlyphData in parsedGlyphs)
            {
                glyphRunProperties.glyphIndices[i] = parsedGlyphData.glyphIndex;

                // convert advances and offsets from integers in em space to doubles coordinates in MIL space
                glyphRunProperties.advanceWidths[i] = parsedGlyphData.advanceWidth * fromEmToMil;

                if (parsedGlyphData.offsetX != 0 || parsedGlyphData.offsetY != 0)
                {
                    // Lazily create glyph offset array. Previous entries will be correctly set to zero
                    // by the default Point ctor.
                    glyphRunProperties.glyphOffsets ??= new Point[glyphCount];

                    glyphRunProperties.glyphOffsets[i].X = parsedGlyphData.offsetX * fromEmToMil;
                    glyphRunProperties.glyphOffsets[i].Y = parsedGlyphData.offsetY * fromEmToMil;
                }

                ++i;
            }
        }

        _glyphRunProperties = glyphRunProperties;
    }

    private static bool IsEmpty(ReadOnlySpan<char> s)
    {
        foreach (var c in s)
            if (!char.IsWhiteSpace(c))
                return false;
        return true;
    }

    private bool ReadGlyphIndex(
        ReadOnlySpan<char> valueSpec,
        ref bool inCluster,
        ref int glyphClusterSize,
        ref int characterClusterSize,
        ref ushort glyphIndex)
    {
        // the format is ... [(CharacterClusterSize[:GlyphClusterSize])] GlyphIndex ...
        var glyphIndexString = valueSpec;

        var firstBracket = valueSpec.IndexOf('(');
        if (firstBracket != -1)
        {
            // Only spaces are allowed before the bracket
            for (var i = 0; i < firstBracket; i++)
                if (!char.IsWhiteSpace(valueSpec[i]))
                    throw new ArgumentException(SR.GlyphsClusterBadCharactersBeforeBracket);

            if (inCluster)
                throw new ArgumentException(SR.GlyphsClusterNoNestedClusters);

            var secondBracket = valueSpec.IndexOf(')');
            if (secondBracket == -1 || secondBracket <= firstBracket + 1)
                throw new ArgumentException(SR.GlyphsClusterNoMatchingBracket);

            // look for colon separator
            var colon = valueSpec.IndexOf(':');
            if (colon == -1)
            {
                // parse glyph cluster size
                var characterClusterSpec = valueSpec[(firstBracket + 1)..secondBracket];
                characterClusterSize = int.Parse(characterClusterSpec, CultureInfo.InvariantCulture);
                glyphClusterSize = 1;
            }
            else
            {
                if (colon <= firstBracket + 1 || colon >= secondBracket - 1)
                    throw new ArgumentException(SR.GlyphsClusterMisplacedSeparator);
                var characterClusterSpec = valueSpec[(firstBracket + 1)..colon];
                characterClusterSize = int.Parse(characterClusterSpec, CultureInfo.InvariantCulture);
                var glyphClusterSpec = valueSpec[(colon + 1)..secondBracket];
                glyphClusterSize = int.Parse(glyphClusterSpec, CultureInfo.InvariantCulture);
            }

            inCluster = true;
            glyphIndexString = valueSpec[(secondBracket + 1)..];
        }

        if (IsEmpty(glyphIndexString))
            return false;

        glyphIndex = ushort.Parse(glyphIndexString, CultureInfo.InvariantCulture);
        return true;
    }

    private static double GetAdvanceWidth(GlyphTypeface glyphTypeface, ushort glyphIndex, bool sideways)
    {
        var advance = sideways ? glyphTypeface.AdvanceHeights[glyphIndex] : glyphTypeface.AdvanceWidths[glyphIndex];
        return advance * EmMultiplier;
    }

    private ushort GetGlyphFromCharacter(GlyphTypeface glyphTypeface, char character)
    {
        // TryGetValue will return zero glyph index for missing code points,
        // which is the right thing to display per http://www.microsoft.com/typography/otspec/cmap.htm
        glyphTypeface.CharacterToGlyphMap.TryGetValue(character, out var glyphIndex);
        return glyphIndex;
    }

    private static void SetClusterMapEntry(ushort[] clusterMap, int index, ushort value)
    {
        if (index < 0 || index >= clusterMap.Length)
            throw new ArgumentException(SR.GlyphsUnicodeStringIsTooShort);
        clusterMap[index] = value;
    }

    // Parses a semicolon-delimited list of glyph specifiers, each of which consists
    // of up to 4 comma-delimited values:
    //   - glyph index (ushort)
    //   - glyph advance (double)
    //   - glyph offset X (double)
    //   - glyph offset Y (double)
    // A glyph entry can be have a cluster size prefix (int or pair of ints separated by a colon)
    // Whitespace adjacent to a delimiter (comma or semicolon) is ignored.
    // Returns the number of glyph specs parsed (number of semicolons plus 1).

    // Need to confirm the treatment of missing specifiers - the following code takes ""
    // to mean one glyph of all default values; ";" to mean two glyphs of all defaults;
    // "77,231;" to mean two glyphs, the second one all defaults. Right?
    private int ParseGlyphsProperty(
        GlyphTypeface fontFace,
        string unicodeString,
        bool sideways,
        out List<ParsedGlyphData> parsedGlyphs,
        out ushort[] clusterMap)
    {
        var glyphsProp = Indices;

        // init for the whole parse, including the result arrays
        var parsedGlyphCount = 0;
        var parsedCharacterCount = 0;

        var characterClusterSize = 1;
        var glyphClusterSize = 1;

        var inCluster = false;

        // make reasonable capacity guess on how many glyphs we can expect
        int estimatedNumberOfGlyphs;

        if (!string.IsNullOrEmpty(unicodeString))
        {
            clusterMap = new ushort[unicodeString.Length];
            estimatedNumberOfGlyphs = unicodeString.Length;
        }
        else
        {
            clusterMap = null;
            estimatedNumberOfGlyphs = 8;
        }

        if (!string.IsNullOrEmpty(glyphsProp))
            estimatedNumberOfGlyphs = Math.Max(estimatedNumberOfGlyphs, glyphsProp.Length / 5);

        parsedGlyphs = new List<ParsedGlyphData>(estimatedNumberOfGlyphs);

        ParsedGlyphData parsedGlyphData = new();

        if (!string.IsNullOrEmpty(glyphsProp))
        {
            // init per-glyph values for the first glyph/position
            var valueWithinGlyph = 0; // which value we're on (how many commas have we seen in this glyph)?
            var valueStartIndex = 0; // where (what index of Glyphs prop string) did this value start?

            // iterate and parse the characters of the Indices property
            for (var i = 0; i <= glyphsProp.Length; i++)
            {
                // get next char or pseudo-terminator
                var c = i < glyphsProp.Length ? glyphsProp[i] : '\0';

                // finished scanning the current per-glyph value?
                if (c == ',' || c == ';' || i == glyphsProp.Length)
                {
                    var len = i - valueStartIndex;

                    var valueSpec = glyphsProp.AsSpan(valueStartIndex, len);


                    switch (valueWithinGlyph)
                    {
                        case 0:
                            var wasInCluster = inCluster;
                            // interpret cluster size and glyph index spec
                            if (!ReadGlyphIndex(
                                    valueSpec,
                                    ref inCluster,
                                    ref glyphClusterSize,
                                    ref characterClusterSize,
                                    ref parsedGlyphData.glyphIndex))
                            {
                                if (string.IsNullOrEmpty(unicodeString))
                                    throw new ArgumentException(SR.GlyphsIndexRequiredIfNoUnicode);

                                if (unicodeString.Length <= parsedCharacterCount)
                                    throw new ArgumentException(SR.GlyphsUnicodeStringIsTooShort);

                                parsedGlyphData.glyphIndex =
                                    GetGlyphFromCharacter(fontFace, unicodeString[parsedCharacterCount]);
                            }

                            if (!wasInCluster && clusterMap != null)
                            {
                                // fill out cluster map at the start of each cluster
                                if (inCluster)
                                    for (var ch = parsedCharacterCount;
                                         ch < parsedCharacterCount + characterClusterSize;
                                         ++ch)
                                        SetClusterMapEntry(clusterMap, ch, (ushort)parsedGlyphCount);
                                else
                                    SetClusterMapEntry(clusterMap, parsedCharacterCount, (ushort)parsedGlyphCount);
                            }

                            parsedGlyphData.advanceWidth =
                                GetAdvanceWidth(fontFace, parsedGlyphData.glyphIndex, sideways);
                            break;

                        case 1:
                            // interpret glyph advance spec
                            if (!IsEmpty(valueSpec))
                            {
                                parsedGlyphData.advanceWidth = double.Parse(valueSpec, CultureInfo.InvariantCulture);
                                if (parsedGlyphData.advanceWidth < 0)
                                    throw new ArgumentException(SR.GlyphsAdvanceWidthCannotBeNegative);
                            }

                            break;

                        case 2:
                            // interpret glyph offset X
                            if (!IsEmpty(valueSpec))
                                parsedGlyphData.offsetX = double.Parse(valueSpec, CultureInfo.InvariantCulture);
                            break;

                        case 3:
                            // interpret glyph offset Y
                            if (!IsEmpty(valueSpec))
                                parsedGlyphData.offsetY = double.Parse(valueSpec, CultureInfo.InvariantCulture);
                            break;

                        default:
                            // too many commas; can't interpret
                            throw new ArgumentException(SR.GlyphsTooManyCommas);
                    }

                    // prepare to scan next value (if any)
                    valueWithinGlyph++;
                    valueStartIndex = i + 1;
                }

                // finished processing the current glyph?
                if (c == ';' || i == glyphsProp.Length)
                {
                    parsedGlyphs.Add(parsedGlyphData);
                    parsedGlyphData = new ParsedGlyphData();

                    if (inCluster)
                    {
                        --glyphClusterSize;
                        // when we reach the end of a glyph cluster, increment character index
                        if (glyphClusterSize == 0)
                        {
                            parsedCharacterCount += characterClusterSize;
                            inCluster = false;
                        }
                    }
                    else
                    {
                        ++parsedCharacterCount;
                    }

                    parsedGlyphCount++;

                    // initalize new per-glyph values
                    valueWithinGlyph = 0; // which value we're on (how many commas have we seen in this glyph)?
                    valueStartIndex = i + 1; // where (what index of Glyphs prop string) did this value start?
                }
            }
        }

        // fill the remaining glyphs with defaults, assuming 1:1 mapping
        if (unicodeString != null)
            while (parsedCharacterCount < unicodeString.Length)
            {
                if (inCluster)
                    throw new ArgumentException(SR.GlyphsIndexRequiredWithinCluster);

                if (unicodeString.Length <= parsedCharacterCount)
                    throw new ArgumentException(SR.GlyphsUnicodeStringIsTooShort);

                parsedGlyphData.glyphIndex = GetGlyphFromCharacter(fontFace, unicodeString[parsedCharacterCount]);
                parsedGlyphData.advanceWidth = GetAdvanceWidth(fontFace, parsedGlyphData.glyphIndex, sideways);
                parsedGlyphs.Add(parsedGlyphData);
                parsedGlyphData = new ParsedGlyphData();
                SetClusterMapEntry(clusterMap, parsedCharacterCount, (ushort)parsedGlyphCount);
                ++parsedCharacterCount;
                ++parsedGlyphCount;
            }

        // return number of glyphs actually specified
        return parsedGlyphCount;
    }


    private static void FillChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Called when Fill is changed.
        // If a SubPropertyInvalidatin is in progress this means a Freezable
        // has changed and we don't need to invalidate layout.  Otherwise
        // we have to invalidate

        ((UIElement)d).InvalidateVisual();
    }

    private static void GlyphRunPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Called when any property is changed that would require a new call to ParseGlyphRunProperties

        ((Glyphs)d)._glyphRunProperties = null;
    }

    private static void OriginPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Called when OriginX or OriginY is changed that would require recreation of the positioned GlyphRun
        // The _measurementGlyphRun will get updated as a result of layout
        ((Glyphs)d)._measurementGlyphRun = null;
    }

    private class ParsedGlyphData
    {
        public double advanceWidth;
        public ushort glyphIndex;
        public double offsetX;
        public double offsetY;
    }


    private class LayoutDependentGlyphRunProperties
    {
        private readonly float _pixelsPerDip;
        public double[] advanceWidths;
        public int bidiLevel;
        public IList<bool> caretStops;
        public ushort[] clusterMap;
        public string deviceFontName;
        public double fontRenderingSize;
        public ushort[] glyphIndices;
        public Point[] glyphOffsets;
        public GlyphTypeface glyphTypeface;
        public bool sideways;
        public string unicodeString;

        public LayoutDependentGlyphRunProperties(double pixelsPerDip)
        {
            _pixelsPerDip = (float)pixelsPerDip;
        }

        public GlyphRun CreateGlyphRun(Point origin, XmlLanguage language)
        {
            return new GlyphRun(
                glyphTypeface, // GlyphTypeface
                bidiLevel, // Bidi level
                sideways, // sideways flag
                fontRenderingSize, // rendering em size in MIL units
                _pixelsPerDip,
                glyphIndices, // glyph indices
                origin, // origin of glyph-drawing space
                advanceWidths, // glyph advances
                glyphOffsets, // glyph offsets
                unicodeString.ToCharArray(), // unicode characters
                deviceFontName, // device font
                clusterMap, // cluster map
                caretStops, // caret stops
                language // language
            );
        }
    }
}