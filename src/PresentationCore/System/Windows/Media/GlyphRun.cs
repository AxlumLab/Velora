// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: The GlyphRun object represents a sequence of glyphs from a single face of a single font at a single size,
// and with a single rendering style.
//
//              See specs at
// Glyphs%20element%20and%20GlyphRun%20object.htm
// Glyph%20Run%20hit%20testing%20and%20caret%20placement%20API.htm
//
//
//

using System.Collections;
using System.ComponentModel;
using System.Windows.Markup;
using System.Windows.Media.Composition;
using System.Windows.Media.Converters;
using System.Windows.Media.TextFormatting;
using MS.Internal;
using MS.Internal.FontCache;
using MS.Internal.Text.TextInterface;
using MS.Internal.TextFormatting;
using Wpf.Platform.Text;

namespace System.Windows.Media;

public class GlyphRun : DUCE.IResource, ISupportInitialize
{
    // the sine of 20 degrees
    private const double Sin20 = 0.34202014332566873304409961468226;

    // This is the precision that is used to decide that glyph metrics are equal,
    // for example when detecting blank glyphs.
    // The chosen value is greater than typical floating point precision loss
    // but smaller than typical design font unit (1/1024th or 1/2048th).
    private const double InkMetricsEpsilon = 0.0000001;

    // Dummy font hinting size
    private const double DefaultFontHintingSize = 12.0;

    // The constants that delimit glyph run size.
    internal const int MaxGlyphCount = 0xFFFF;
    internal const int MaxStackAlloc = 1024;

    // Tolerance for flattening Bezier curves when calling GetOutlinedPathGeometry.
    internal static double RelativeFlatteningTolerance = 0.01;
    private IList<double> _advanceWidths;


    private Point _baselineOrigin;
    private int _bidiLevel;
    private IList<bool> _caretStops;
    private IList<char> _characters;
    private IList<ushort> _clusterMap;
    private string _deviceFontName;

    private GlyphRunFlags _flags;
    private IList<ushort> _glyphIndices;
    private IList<Point> _glyphOffsets;
    private GlyphTypeface _glyphTypeface;
    private object _inkBoundingBox; // Used when CacheInkBounds is on
    private XmlLanguage _language;

    private DUCE.MultiChannelResource _mcr;
    private float _pixelsPerDip = Util.PixelsPerDip;
    private double _renderingEmSize;
    private TextFormattingMode _textFormattingMode;


    [Obsolete("Use the PixelsPerDip override", false)]
    public GlyphRun()
    {
    }

    public GlyphRun(float pixelsPerDip)
    {
        _pixelsPerDip = pixelsPerDip;
    }

    [CLSCompliant(false)]
    public GlyphRun(
        GlyphTypeface glyphTypeface,
        int bidiLevel,
        bool isSideways,
        double renderingEmSize,
        float pixelsPerDip,
        IList<ushort> glyphIndices,
        Point baselineOrigin,
        IList<double> advanceWidths,
        IList<Point> glyphOffsets,
        IList<char> characters,
        string deviceFontName,
        IList<ushort> clusterMap,
        IList<bool> caretStops,
        XmlLanguage language
    )
    {
        Initialize(
            glyphTypeface,
            bidiLevel,
            isSideways,
            renderingEmSize,
            pixelsPerDip,
            glyphIndices,
            baselineOrigin,
            advanceWidths,
            glyphOffsets,
            characters,
            deviceFontName,
            clusterMap,
            caretStops,
            language,
            TextFormattingMode.Ideal
        );

        // GlyphRunFlags.CacheInkBounds enanbles ink bounding box caching. Bounding box caching would cost
        // 32 bytes per GlyphRun. We do not want to enable it for all cases possible working set increase.

        // For Line layout, ink bounding box is only used a few times, so caching is disabled because it will
        // go through TryCreate below. Memory cost: 1 pointer.

        // For loading XPS in which bounding box calculation are called a lot in hit testing, Glyphs.cs will
        // call this constructor, which enables caching. Memory cost: 1 pointer + boxed Rect.

        // If we late decide it's worthwhile to cache for all, memory cost can be reduced to one Rect (32-bytes).
        // If we decide single precision is good enough, it can be reduced to 16 bytes.
        _flags |= GlyphRunFlags.CacheInkBounds;
    }

    [CLSCompliant(false)]
    [Obsolete("Use the PixelsPerDip override", false)]
    public GlyphRun(
        GlyphTypeface glyphTypeface,
        int bidiLevel,
        bool isSideways,
        double renderingEmSize,
        IList<ushort> glyphIndices,
        Point baselineOrigin,
        IList<double> advanceWidths,
        IList<Point> glyphOffsets,
        IList<char> characters,
        string deviceFontName,
        IList<ushort> clusterMap,
        IList<bool> caretStops,
        XmlLanguage language
    )
    {
        Initialize(
            glyphTypeface,
            bidiLevel,
            isSideways,
            renderingEmSize,
            Util.PixelsPerDip,
            glyphIndices,
            baselineOrigin,
            advanceWidths,
            glyphOffsets,
            characters,
            deviceFontName,
            clusterMap,
            caretStops,
            language,
            TextFormattingMode.Ideal
        );

        // GlyphRunFlags.CacheInkBounds enanbles ink bounding box caching. Bounding box caching would cost
        // 32 bytes per GlyphRun. We do not want to enable it for all cases possible working set increase.

        // For Line layout, ink bounding box is only used a few times, so caching is disabled because it will
        // go through TryCreate below. Memory cost: 1 pointer.

        // For loading XPS in which bounding box calculation are called a lot in hit testing, Glyphs.cs will
        // call this constructor, which enables caching. Memory cost: 1 pointer + boxed Rect.

        // If we late decide it's worthwhile to cache for all, memory cost can be reduced to one Rect (32-bytes).
        // If we decide single precision is good enough, it can be reduced to 16 bytes.
        _flags |= GlyphRunFlags.CacheInkBounds;
    }


    public float PixelsPerDip
    {
        get
        {
            CheckInitialized();
            return _pixelsPerDip;
        }
        set
        {
            CheckInitializing();
            _pixelsPerDip = value;
        }
    }

    private double AdvanceWidth
    {
        get
        {
            double advance = 0;
            if (_advanceWidths != null)
                foreach (var glyphAdvance in _advanceWidths)
                    advance += glyphAdvance;

            return advance;
        }
    }

    private double Ascent
    {
        get
        {
            // for sideways text, origin is in the middle of the character cell
            if (IsSideways)
                return _renderingEmSize * _glyphTypeface.Height / 2.0;
            return _glyphTypeface.Baseline * _renderingEmSize;
        }
    }

    private double Height => _glyphTypeface.Height * _renderingEmSize;

    public Point BaselineOrigin
    {
        get
        {
            CheckInitialized();
            return _baselineOrigin;
        }
        set
        {
            CheckInitializing(); // This can only be set during initialization.
            _baselineOrigin = value;
        }
    }

    public double FontRenderingEmSize
    {
        get
        {
            CheckInitialized();
            return _renderingEmSize;
        }
        set
        {
            CheckInitializing(); // This can only be set during initialization.
            _renderingEmSize = value;
        }
    }

    public GlyphTypeface GlyphTypeface
    {
        get
        {
            CheckInitialized();
            return _glyphTypeface;
        }

        set
        {
            CheckInitializing(); // This can only be set during initialization.

            ArgumentNullException.ThrowIfNull(value);

            _glyphTypeface = value;
        }
    }

    public int BidiLevel
    {
        get
        {
            CheckInitialized();
            return _bidiLevel;
        }
        set
        {
            CheckInitializing(); // This can only be set during initialization.
            _bidiLevel = value;
        }
    }

    private bool IsLeftToRight => (_bidiLevel & 1) == 0;

    public bool IsSideways
    {
        get
        {
            CheckInitialized();
            return (_flags & GlyphRunFlags.IsSideways) != 0;
        }
        set
        {
            CheckInitializing(); // This can only be set during initialization.
            if (value)
                _flags |= GlyphRunFlags.IsSideways;
            else
                _flags &= ~GlyphRunFlags.IsSideways;
        }
    }

    [CLSCompliant(false)]
    [TypeConverter(typeof(BoolIListConverter))]
    public IList<bool> CaretStops
    {
        get
        {
            CheckInitialized();
            return _caretStops;
        }
        set
        {
            CheckInitializing(); // This can only be set during initialization.

            // The list can be null, empty or non-empty list.
            // The consistency with other lists would be checked at EndInit() time.
            _caretStops = value;
        }
    }

    public bool IsHitTestable
    {
        get
        {
            CheckInitialized(); // This can only be called on fully initialized GlyphRun

            if (CaretStops == null || CaretStops.Count == 0)
                // When CaretStops property is omitted, there is a caret stop for every UTF16 code point.
                return true;

            foreach (var caretStop in CaretStops)
                if (caretStop)
                    return true;

            return false;
        }
    }

    [CLSCompliant(false)]
    [TypeConverter(typeof(UShortIListConverter))]
    public IList<ushort> ClusterMap
    {
        get
        {
            CheckInitialized();
            return _clusterMap;
        }
        set
        {
            CheckInitializing(); // This can only be set during initialization.

            // The list can be null, empty or non-empty list.
            // The consistency with other lists would be checked at EndInit() time.
            _clusterMap = value;
        }
    }

    [CLSCompliant(false)]
    [TypeConverter(typeof(CharIListConverter))]
    public IList<char> Characters
    {
        get
        {
            CheckInitialized();
            return _characters;
        }
        set
        {
            CheckInitializing(); // This can only be set during initialization.
            // The list can be null, empty or non-empty list.
            // The consistency with other lists would be checked at EndInit() time.
            _characters = value;
        }
    }

    [CLSCompliant(false)]
    [TypeConverter(typeof(UShortIListConverter))]
    public IList<ushort> GlyphIndices
    {
        get
        {
            CheckInitialized();
            return _glyphIndices;
        }
        set
        {
            CheckInitializing(); // This can only be set during initialization.

            // The list must be non-empty list.
            // The consistency with other lists would be checked at EndInit() time.
            ArgumentNullException.ThrowIfNull(value);

            if (value.Count <= 0)
                throw new ArgumentException(SR.CollectionNumberOfElementsMustBeGreaterThanZero, nameof(value));

            _glyphIndices = value;
        }
    }

    [CLSCompliant(false)]
    [TypeConverter(typeof(DoubleIListConverter))]
    public IList<double> AdvanceWidths
    {
        get
        {
            CheckInitialized();
            return _advanceWidths;
        }
        set
        {
            CheckInitializing(); // This can only be set during initialization.

            // The list must be non-empty list.
            // The consistency with other lists would be checked at EndInit() time.
            ArgumentNullException.ThrowIfNull(value);

            if (value.Count <= 0)
                throw new ArgumentException(SR.CollectionNumberOfElementsMustBeGreaterThanZero, nameof(value));

            _advanceWidths = value;
        }
    }

    [CLSCompliant(false)]
    [TypeConverter(typeof(PointIListConverter))]
    public IList<Point> GlyphOffsets
    {
        get
        {
            CheckInitialized();
            return _glyphOffsets;
        }
        set
        {
            CheckInitializing(); // This can only be set during initialization.
            // The list can be null, empty or non-empty list.
            // The consistency with other lists would be checked at EndInit() time.
            _glyphOffsets = value;
        }
    }

    public XmlLanguage Language
    {
        get
        {
            CheckInitialized();
            return _language;
        }
        set
        {
            CheckInitializing(); // This can only be set during initialization.
            _language = value;
        }
    }


    public string DeviceFontName
    {
        get
        {
            CheckInitialized();
            return _deviceFontName;
        }
        set
        {
            CheckInitializing(); // This can only be set during initialization.
            _deviceFontName = value;
        }
    }

    internal int GlyphCount => _glyphIndices.Count;


    internal int CodepointCount
    {
        get
        {
            if (_characters != null && _characters.Count != 0)
                return _characters.Count;
            if (_clusterMap != null && _clusterMap.Count != 0)
                return _clusterMap.Count;
            return _glyphIndices.Count;
        }
    }

    private bool IsInitializing
    {
        get => (_flags & GlyphRunFlags.IsInitializing) != 0;
        set
        {
            if (value)
                _flags |= GlyphRunFlags.IsInitializing;
            else
                _flags &= ~GlyphRunFlags.IsInitializing;
        }
    }

    private bool IsInitialized
    {
        get => (_flags & GlyphRunFlags.IsInitialized) != 0;
        set
        {
            if (value)
                _flags |= GlyphRunFlags.IsInitialized;
            else
                _flags &= ~GlyphRunFlags.IsInitialized;
        }
    }

    DUCE.ResourceHandle DUCE.IResource.AddRefOnChannel(DUCE.Channel channel)
    {
        CheckInitialized(); // This can only be called on fully initialized GlyphRun
        using (CompositionEngineLock.Acquire())
        {
            if (_mcr.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_GLYPHRUN)) CreateOnChannel(channel);

            return _mcr.GetHandle(channel);
        }
    }

    void DUCE.IResource.ReleaseOnChannel(DUCE.Channel channel)
    {
        CheckInitialized(); // This can only be called on fully initialized GlyphRun
        using (CompositionEngineLock.Acquire())
        {
            _mcr.ReleaseOnChannel(channel);
        }
    }

    void DUCE.IResource.RemoveChildFromParent(DUCE.IResource parent, DUCE.Channel channel)
    {
        throw new NotImplementedException();
    }

    DUCE.ResourceHandle DUCE.IResource.Get3DHandle(DUCE.Channel channel)
    {
        throw new NotImplementedException();
    }

    DUCE.ResourceHandle DUCE.IResource.GetHandle(DUCE.Channel channel)
    {
        CheckInitialized(); // This can only be called on fully initialized GlyphRun
        return _mcr.GetHandle(channel);
    }

    int DUCE.IResource.GetChannelCount()
    {
        return _mcr.GetChannelCount();
    }

    DUCE.Channel DUCE.IResource.GetChannel(int index)
    {
        return _mcr.GetChannel(index);
    }


    void ISupportInitialize.BeginInit()
    {
        if (IsInitialized)
            // Cannot initialize a GlyphRun that is completely initialized.
            throw new InvalidOperationException(SR.OnlyOneInitialization);

        if (IsInitializing)
            // Cannot initialize a GlyphRun that is already being initialized.
            throw new InvalidOperationException(SR.InInitialization);

        IsInitializing = true;
    }

    void ISupportInitialize.EndInit()
    {
        if (!IsInitializing)
            // Cannot EndInit a GlyphRun that is not being initialized.
            throw new InvalidOperationException(SR.NotInInitialization);

        //
        // Fully initilize the GlyphRun. The method will check for consistency
        // between all the properties.
        //
        Initialize(
            _glyphTypeface,
            _bidiLevel,
            (_flags & GlyphRunFlags.IsSideways) != 0,
            _renderingEmSize,
            _pixelsPerDip,
            _glyphIndices,
            _baselineOrigin,
            // In case the layout mode is not Ideal then we cannot use ThousandthOfEmReal* since ThousandthOfEmReal* internally stores doubles as integers and hence there is some lost percision
            // that can result in glyphs that were pixel aligned be not so. This is not important for ideal layout but is of great importance for compatible with layout.
            _advanceWidths == null ? null :
            _textFormattingMode != TextFormattingMode.Ideal ? new List<double>() :
            new ThousandthOfEmRealDoubles(_renderingEmSize, _advanceWidths),
            _glyphOffsets == null ? null :
            _textFormattingMode != TextFormattingMode.Ideal ? new List<Point>() :
            new ThousandthOfEmRealPoints(_renderingEmSize, _glyphOffsets),
            _characters,
            _deviceFontName,
            _clusterMap,
            _caretStops,
            _language,
            TextFormattingMode.Ideal
        );

        // User should be able to fix errors that are only caught at EndInit() time. So set Initializing flag to
        // false after Initialization succeeds.
        IsInitializing = false;
    }

    internal static GlyphRun TryCreate(
        GlyphTypeface glyphTypeface,
        int bidiLevel,
        bool isSideways,
        double renderingEmSize,
        float pixelsPerDip,
        IList<ushort> glyphIndices,
        Point baselineOrigin,
        IList<double> advanceWidths,
        IList<Point> glyphOffsets,
        IList<char> characters,
        string deviceFontName,
        IList<ushort> clusterMap,
        IList<bool> caretStops,
        XmlLanguage language,
        TextFormattingMode textLayout
    )
    {
        GlyphRun glyphRun = new(pixelsPerDip);

        glyphRun.Initialize(
            glyphTypeface,
            bidiLevel,
            isSideways,
            renderingEmSize,
            pixelsPerDip,
            glyphIndices,
            baselineOrigin,
            advanceWidths,
            glyphOffsets,
            characters,
            deviceFontName,
            clusterMap,
            caretStops,
            language,
            textLayout
        );

        // Cached GlyphRun bounds are needed to pass to the render thread
        glyphRun._flags |= GlyphRunFlags.CacheInkBounds;

        if (glyphRun.IsInitialized)
            return glyphRun;
        return null;
    }

    private void Initialize(
        GlyphTypeface glyphTypeface,
        int bidiLevel,
        bool isSideways,
        double renderingEmSize,
        float pixelsPerDip,
        IList<ushort> glyphIndices,
        Point baselineOrigin,
        IList<double> advanceWidths,
        IList<Point> glyphOffsets,
        IList<char> characters,
        string deviceFontName,
        IList<ushort> clusterMap,
        IList<bool> caretStops,
        XmlLanguage language,
        TextFormattingMode textFormattingMode
    )
    {
        // The default branch prediction rules for modern processors specify that forward branches
        // are not to be taken. If the branch is in fact taken, all of the speculatively executed code
        // must be discarded, the processor pipeline flushed, and then reloaded. This results in a
        // processor stall of at least 42 cycles for the P4 Northwood for each mis-predicted branch.
        // The deeper the processor pipeline the higher the cost, i.e. Prescott processors.
        // Checking for multiple incorrect parameters in a method with high call count like this one can
        // easily add significant overhead for no reason. Note that the C# compiler should be able to make
        // reasonable assumptions about branches that throw exceptions, but the current whidbey
        // implemenation is weak in this regard. Also the current IBC tools are unable to add branch
        // prediction hints to improve behavior based on run time information. Also note that adding
        // branch prediction hints increases code size by a byte per branch and doing this in every
        // method that is coded without default branch prediction behavior in mind would add an
        // unacceptable amount of working set.
        if (glyphTypeface != null &&
            glyphIndices != null &&
            advanceWidths != null &&
            renderingEmSize >= 0.0 &&
            glyphIndices.Count > 0 &&
            glyphIndices.Count <= MaxGlyphCount &&
            advanceWidths.Count == glyphIndices.Count &&
            (glyphOffsets == null || (glyphOffsets != null && glyphOffsets.Count != 0 &&
                                      glyphOffsets.Count == glyphIndices.Count)))
        {
            _textFormattingMode = textFormattingMode;
            // Set member variables here,
            // so that GlyphRun properties can be calculated in advanced validation code.
            _glyphIndices = glyphIndices;
            _characters = characters;
            _clusterMap = clusterMap;
            _baselineOrigin = baselineOrigin;
            _renderingEmSize = renderingEmSize;
            _advanceWidths = advanceWidths;
            _glyphOffsets = glyphOffsets;
            _glyphTypeface = glyphTypeface;
            _flags = isSideways ? GlyphRunFlags.IsSideways : GlyphRunFlags.None;
            _bidiLevel = bidiLevel;
            _caretStops = caretStops;
            _language = language;
            _deviceFontName = deviceFontName;
            _pixelsPerDip = pixelsPerDip;

            if (characters != null && characters.Count != 0)
            {
                if (clusterMap != null && clusterMap.Count != 0)
                {
                    if (clusterMap.Count == characters.Count)
                    {
                        // Perform some simple cluster map validation.
                        // First entry should be zero, the entries should be monotonic and shouldn't point outside of the glyph indices range.
                        if (clusterMap[0] == 0)
                        {
                            var glyphCount = GlyphCount;
                            var mapCount = clusterMap.Count;
                            var previous = clusterMap[0];

                            for (var i = 1; i < mapCount; ++i)
                            {
                                var current = clusterMap[i];
                                if (current >= previous && current < glyphCount)
                                {
                                    previous = current;
                                }
                                else
                                {
                                    if (clusterMap[i] < clusterMap[i - 1])
                                        throw new ArgumentException(SR.ClusterMapEntriesShouldNotDecrease,
                                            nameof(clusterMap));

                                    if (clusterMap[i] >= GlyphCount)
                                        throw new ArgumentException(SR.ClusterMapEntryShouldPointWithinGlyphIndices,
                                            nameof(clusterMap));
                                }
                            }
                        }
                        else
                        {
                            throw new ArgumentException(SR.ClusterMapFirstEntryMustBeZero, nameof(clusterMap));
                        }
                    }
                    else
                    {
                        throw new ArgumentException(
                            SR.Format(SR.CollectionNumberOfElementsShouldBeEqualTo, characters.Count),
                            nameof(clusterMap));
                    }
                }
                else
                {
                    if (GlyphCount != characters.Count)
                        throw new ArgumentException(SR.Format(SR.CollectionNumberOfElementsShouldBeEqualTo, GlyphCount),
                            nameof(clusterMap));
                }
            }

            if (caretStops != null && caretStops.Count != 0)
                if (caretStops.Count != CodepointCount + 1)
                    throw new ArgumentException(
                        SR.Format(SR.CollectionNumberOfElementsShouldBeEqualTo, CodepointCount + 1),
                        nameof(caretStops));

            if (isSideways && (bidiLevel & 1) != 0)
                throw new ArgumentException(SR.SidewaysRTLTextIsNotSupported);

            // NOTE:  In previous versions this function would estimate the size
            // of this glyph run's bitmaps and compare it against the theoretical
            // maximum size allowed before rendering falls back to using geometry.
            // This was done in order to produce a managed exception where we might
            // hit overflow or memory allocation issues in native code.
            // We no longer own the code the produces these bitmaps so we can't reliably
            // avoid the issue here any longer.
        }
        else
        {
            ArgumentOutOfRangeException.ThrowIfEqual(renderingEmSize, double.NaN);
            ArgumentOutOfRangeException.ThrowIfNegative(renderingEmSize);
            ArgumentNullException.ThrowIfNull(glyphTypeface);
            ArgumentNullException.ThrowIfNull(glyphIndices);

            if (glyphIndices.Count <= 0)
                throw new ArgumentException(SR.CollectionNumberOfElementsMustBeGreaterThanZero, nameof(glyphIndices));

            if (glyphIndices.Count > MaxGlyphCount)
                throw new ArgumentException(SR.Format(SR.CollectionNumberOfElementsMustBeLessOrEqualTo, MaxGlyphCount),
                    nameof(glyphIndices));

            ArgumentNullException.ThrowIfNull(advanceWidths);

            if (advanceWidths.Count != glyphIndices.Count)
                throw new ArgumentException(SR.Format(SR.CollectionNumberOfElementsShouldBeEqualTo, glyphIndices.Count),
                    nameof(advanceWidths));

            if (glyphOffsets != null && glyphOffsets.Count != 0 && glyphOffsets.Count != glyphIndices.Count)
                throw new ArgumentException(SR.Format(SR.CollectionNumberOfElementsShouldBeEqualTo, glyphIndices.Count),
                    nameof(glyphOffsets));

            // We should've caught all invalid cases above and thrown appropriate exceptions.
            Invariant.Assert(false);
        }

        IsInitialized = true; // The glyphrun is completely initialized
    }


    public double GetDistanceFromCaretCharacterHit(CharacterHit characterHit)
    {
        CheckInitialized(); // This can only be called on fully initialized GlyphRun

        var caretStops = CaretStops != null && CaretStops.Count != 0
            ? CaretStops
            : new DefaultCaretStopList(CodepointCount);
        if (characterHit.FirstCharacterIndex < 0 || characterHit.FirstCharacterIndex > CodepointCount)
            throw new ArgumentOutOfRangeException(nameof(characterHit));

        FindNearestCaretStop(
            characterHit.FirstCharacterIndex,
            caretStops,
            out var caretStopIndex,
            out var codePointsUntilNextStop);

        // Not a hit testable glyph run.
        if (caretStopIndex == -1)
            return 0.0;

        // Trailing edge of a caret stop that doesn't have a corresponding valid next caret stop.
        if (codePointsUntilNextStop == -1 && characterHit.TrailingLength != 0) return 0.0;

        // Code point we are measuring the distance to.
        var caretCodePoint =
            characterHit.TrailingLength == 0 ? caretStopIndex : caretStopIndex + codePointsUntilNextStop;

        var distance = 0.0;

        // Sum up glyph advance widths until the caret code point.

        var clusterMap = ClusterMap;
        clusterMap ??= new DefaultClusterMap(CodepointCount);

        var clusterCodepointStart = 0;
        var currentCodepoint = clusterCodepointStart;

        var advances = AdvanceWidths;
        for (;;)
        {
            ++currentCodepoint;

            if (currentCodepoint >= clusterMap.Count ||
                clusterMap[currentCodepoint] != clusterMap[clusterCodepointStart])
            {
                // We reached the beginning of the next cluster or the end of the glyph run.
                // If the codepoint is within the cluster, calculate the partial width and abort the loop.
                // If the codepoint is past the cluster, accumulate the whole cluster advance width and move on.

                double clusterWidth = 0;
                int clusterGlyphEnd;
                if (currentCodepoint >= clusterMap.Count)
                    clusterGlyphEnd = advances.Count;
                else
                    clusterGlyphEnd = clusterMap[currentCodepoint];

                for (int i = clusterMap[clusterCodepointStart]; i < clusterGlyphEnd; ++i)
                    clusterWidth += advances[i];

                if (caretCodePoint < currentCodepoint || currentCodepoint >= clusterMap.Count)
                {
                    // The caret code point is within a cluster or we are past the end of the run,
                    // sum all glyph advance widths in the cluster
                    // and multiply the result by (caretCodePoint / number of codepoints in the cluster).
                    clusterWidth *= (double)(caretCodePoint - clusterCodepointStart) /
                                    (currentCodepoint - clusterCodepointStart);
                    distance += clusterWidth;
                    break;
                }

                // The codepoint is past the cluster, accumulate the whole cluster advance width and move on.
                distance += clusterWidth;
                clusterCodepointStart = currentCodepoint;
            }
        }

        return distance;
    }

    public CharacterHit GetCaretCharacterHitFromDistance(double distance, out bool isInside)
    {
        CheckInitialized(); // This can only be called on fully initialized GlyphRun

        // Navigate the caret stop array and find a pair of caret stops that contains the distance.

        var advances = AdvanceWidths;
        var caretStops = CaretStops != null && CaretStops.Count != 0
            ? CaretStops
            : new DefaultCaretStopList(CodepointCount);
        var clusterMap = ClusterMap;
        clusterMap ??= new DefaultClusterMap(CodepointCount);

        // The following two variables describe the closest caret stop to the left of the input distance.
        var firstStopIndex = -1;
        var firstStopAdvance = 0.0;

        // The following variable describes the closest caret stop to the right of the input distance.
        var secondStopIndex = -1;

        // Accumulated advance width just before the current cluster.
        var currentAdvance = 0.0;

        // Start index of the cluster we're in.
        var currentClusterStart = 0;

        // Since the caretStops array contains clusterMap.Count + 1 elements,
        // we need to be careful before dereferencing i in the loop body.
        for (var i = 1; i < caretStops.Count; ++i)
        {
            if (i < clusterMap.Count && clusterMap[i] == clusterMap[currentClusterStart])
                continue;

            // We reached the end of an (n:m) cluster.
            // First, accumulate the overall cluster advance width by summing m glyph advances.

            var lastGlyphInCluster = i < clusterMap.Count ? clusterMap[i] : (ushort)advances.Count;

            Debug.Assert(clusterMap[currentClusterStart] < lastGlyphInCluster);

            var clusterAdvance = 0.0;
            for (int j = clusterMap[currentClusterStart]; j < lastGlyphInCluster; ++j)
                clusterAdvance += advances[j];

            // The overall advance is divided evenly by n code points.
            clusterAdvance /= i - currentClusterStart;

            // Go through the individual caret stops and compare them against the input distance
            for (var j = currentClusterStart; j < i; ++j)
            {
                if (caretStops[j])
                {
                    if (currentAdvance <= distance)
                    {
                        firstStopIndex = j;
                        firstStopAdvance = currentAdvance;
                    }
                    else
                    {
                        // We found a caret stop to the right of the input distance,
                        // so we're done with enumerating.
                        secondStopIndex = j;
                        goto SecondStopFound;
                    }
                }

                currentAdvance += clusterAdvance;
            }

            currentClusterStart = i;
        }

        // The last iteration is interesting. Because inside the above loop we only look at the caret stops up until i-1,
        // and there may or may not be a caret stop at the end of a glyph run,
        // we need to check the last caret stop value and the distance.
        // The code before SecondStopFound is essentially the reduced version of the loop body above when i == caretStops.Count.
        // We could modify the loop, but this would result in additional special cases.
        if (caretStops[caretStops.Count - 1])
            if (currentAdvance > distance)
                secondStopIndex = caretStops.Count - 1;

        SecondStopFound:
        // First stop is described by firstStopIndex, firstStopAdvance.
        // Second stop is described by secondStopIndex, currentAdvance.

        // If both indices are equal to -1, then all caret stop entries except the very last one are set to false.
        // If the last one is also set to false, the glyph run is not hit testable at all.
        // If the last one is set to true, we return CharacterHit corresponding to that last caret stop.
        if (firstStopIndex == -1 && secondStopIndex == -1)
        {
            isInside = false;
            if (caretStops[caretStops.Count - 1])
                return new CharacterHit(caretStops.Count - 1, 0);
            return new CharacterHit(0, 0);
        }

        // Check for case when the first stop is not valid.
        // This happens when the hit is to the left of the first caret stop.
        if (firstStopIndex == -1)
        {
            isInside = false;

            // Leading edge of the second stop.
            return new CharacterHit(secondStopIndex, 0);
        }

        // Check for case when the second stop is not valid.
        // This happens when the hit is to the right of the last caret stop.
        if (secondStopIndex == -1)
        {
            isInside = false;

            // Trailing edge of the first stop.
            return new CharacterHit(firstStopIndex, caretStops.Count - 1 - firstStopIndex);
        }

        isInside = true;

        if (distance <= (firstStopAdvance + currentAdvance) / 2.0)
            // Leading edge of the first stop.
            return new CharacterHit(firstStopIndex, 0);

        // Trailing edge of the first stop.
        return new CharacterHit(firstStopIndex, secondStopIndex - firstStopIndex);
    }

    public CharacterHit GetNextCaretCharacterHit(CharacterHit characterHit)
    {
        CheckInitialized(); // This can only be called on fully initialized GlyphRun

        var caretStops = CaretStops != null && CaretStops.Count != 0
            ? CaretStops
            : new DefaultCaretStopList(CodepointCount);
        if (characterHit.FirstCharacterIndex < 0 || characterHit.FirstCharacterIndex > CodepointCount)
            throw new ArgumentOutOfRangeException(nameof(characterHit));

        FindNearestCaretStop(
            characterHit.FirstCharacterIndex,
            caretStops,
            out var caretStopIndex,
            out var codePointsUntilNextStop);

        // Not a hit testable run, or no next caret code point.
        if (caretStopIndex == -1 || codePointsUntilNextStop == -1)
            return characterHit;

        // If we are at the leading edge, move to the trailing edge of the same code point.
        if (characterHit.TrailingLength == 0)
            return new CharacterHit(caretStopIndex, codePointsUntilNextStop);

        // If the next caret stop is within the glyph run,
        // move to the trailing edge of it.
        FindNearestCaretStop(
            caretStopIndex + codePointsUntilNextStop,
            caretStops,
            out var nextCaretStopIndex,
            out var nextCodePointsUntilNextStop);

        // See if the next caret stop is within the glyph run.
        // If not, no navigation is possible.
        if (nextCodePointsUntilNextStop == -1)
            return characterHit;

        return new CharacterHit(nextCaretStopIndex, nextCodePointsUntilNextStop);
    }

    public CharacterHit GetPreviousCaretCharacterHit(CharacterHit characterHit)
    {
        CheckInitialized(); // This can only be called on fully initialized GlyphRun

        var caretStops = CaretStops != null && CaretStops.Count != 0
            ? CaretStops
            : new DefaultCaretStopList(CodepointCount);
        if (characterHit.FirstCharacterIndex < 0 || characterHit.FirstCharacterIndex > CodepointCount)
            throw new ArgumentOutOfRangeException(nameof(characterHit));

        FindNearestCaretStop(
            characterHit.FirstCharacterIndex,
            caretStops,
            out var caretStopIndex,
            out var codePointsUntilNextStop);

        if (caretStopIndex == -1)
            return characterHit;

        // If we are at the trailing edge, move to the leading edge of the same code point.
        if (characterHit.TrailingLength != 0)
            return new CharacterHit(caretStopIndex, 0);

        // Find the previous caret stop.
        FindNearestCaretStop(
            caretStopIndex - 1,
            caretStops,
            out var previousCaretStopIndex,
            out codePointsUntilNextStop);

        // No previous hit, return the original one.
        if (previousCaretStopIndex == -1 || previousCaretStopIndex == caretStopIndex)
            return characterHit;

        return new CharacterHit(previousCaretStopIndex, 0);
    }


    internal Point GetGlyphOffset(int i)
    {
        if (_glyphOffsets == null || _glyphOffsets.Count == 0)
            return new Point(0, 0);
        return _glyphOffsets[i];
    }


    public Rect ComputeInkBoundingBox()
    {
        CheckInitialized(); // This can only be called on fully initialized GlyphRun

        if ((_flags & GlyphRunFlags.CacheInkBounds) != 0)
            if (_inkBoundingBox != null)
                return (Rect)_inkBoundingBox;

        var glyphIndicesCount = _glyphIndices.Count;

        var glyphIndices = BufferCache.GetUShorts(glyphIndicesCount);
        _glyphIndices.CopyTo(glyphIndices, 0);

        var glyphMetrics = BufferCache.GetGlyphMetrics(glyphIndicesCount);

        _glyphTypeface.GetGlyphMetrics(glyphIndices,
            glyphIndicesCount,
            _renderingEmSize,
            _pixelsPerDip,
            _textFormattingMode,
            IsSideways,
            glyphMetrics);

        BufferCache.ReleaseUShorts(glyphIndices);
        glyphIndices = null;

        Rect bounds;

        // Special casing Left to Right layout with no italics allows an implementation that is
        // 12 times faster than the general case. Other combinations of Left to Right and
        // sideways layout also presents optimization opportunities that need to be implemented.
        // Italics is used infrequently, so adding the additional 8 routines necessary to handle italics
        // in combination with the other 4 routines is not justified.

        if (IsLeftToRight && !IsSideways)
        {
            bounds = ComputeInkBoundingBoxLtoR(glyphMetrics);
        }
        else
        {
            double accAdvance = 0;

            // We don't use Rect and Rect.Union to accumulate the bounding box
            // because this function is a hot spot and Rect methods perform extra checks that we don't need.

            var accLeft = double.PositiveInfinity;
            var accTop = double.PositiveInfinity;
            var accRight = double.NegativeInfinity;
            var accBottom = double.NegativeInfinity;

            var designToEm = _renderingEmSize / _glyphTypeface.DesignEmHeight;

            for (var i = 0; i < GlyphCount; ++i)
            {
                EmGlyphMetrics emGlyphMetrics = new(glyphMetrics[i], designToEm, _pixelsPerDip, _textFormattingMode);

                if (TextFormattingMode.Display == _textFormattingMode)
                {
                    // Workaround for short or narrow glyphs - see comment in
                    // AdjustAdvanceForDisplayLayout
                    emGlyphMetrics.AdvanceHeight = AdjustAdvanceForDisplayLayout(
                        emGlyphMetrics.AdvanceHeight,
                        emGlyphMetrics.TopSideBearing,
                        emGlyphMetrics.BottomSideBearing);
                    emGlyphMetrics.AdvanceWidth = AdjustAdvanceForDisplayLayout(
                        emGlyphMetrics.AdvanceWidth,
                        emGlyphMetrics.LeftSideBearing,
                        emGlyphMetrics.RightSideBearing);
                }

                var glyphOffset = GetGlyphOffset(i);
                double originX;
                if (IsLeftToRight)
                {
                    originX = accAdvance + glyphOffset.X;
                }
                else
                {
                    // no languages support sideways and right to left in the same run
                    Debug.Assert(!IsSideways);

                    originX = -accAdvance - (emGlyphMetrics.AdvanceWidth + glyphOffset.X);
                }

                accAdvance += _advanceWidths[i];

                var horBaselineOriginY = -glyphOffset.Y;

                double left, right, bottom, top;

                if (IsSideways)
                {
                    horBaselineOriginY += emGlyphMetrics.AdvanceWidth / 2.0;

                    bottom = horBaselineOriginY - emGlyphMetrics.LeftSideBearing;
                    top = horBaselineOriginY - emGlyphMetrics.AdvanceWidth + emGlyphMetrics.RightSideBearing;
                    left = originX + emGlyphMetrics.TopSideBearing;
                    right = left + emGlyphMetrics.AdvanceHeight - emGlyphMetrics.TopSideBearing -
                            emGlyphMetrics.BottomSideBearing;
                }
                else
                {
                    left = originX + emGlyphMetrics.LeftSideBearing;
                    right = originX + emGlyphMetrics.AdvanceWidth - emGlyphMetrics.RightSideBearing;
                    bottom = horBaselineOriginY + emGlyphMetrics.Baseline;
                    top = bottom - emGlyphMetrics.AdvanceHeight + emGlyphMetrics.TopSideBearing +
                          emGlyphMetrics.BottomSideBearing;
                }

                // skip blank glyphs, as they don't contain ink
                if (left + InkMetricsEpsilon >= right ||
                    top + InkMetricsEpsilon >= bottom)
                    continue;

                if (accLeft > left)
                    accLeft = left;

                if (accTop > top)
                    accTop = top;

                if (accRight < right)
                    accRight = right;

                if (accBottom < bottom)
                    accBottom = bottom;
            }

            if (accLeft > accRight)
                bounds = Rect.Empty;
            else
                bounds = new Rect(
                    accLeft,
                    accTop,
                    accRight - accLeft,
                    accBottom - accTop
                );
        }

        BufferCache.ReleaseGlyphMetrics(glyphMetrics);

        //
        // GlyphRun.ComputeInkBoundingBox() does not produce a large enough rectangle
        // for Display formatted text
        // For some reason the assumptions
        // we make here about calculating the ink bounding box are not true for
        // display mode text as they are for ideal mode text. The bounding box
        // calculated using Display metrics for a Display formatted text run are
        // not large enough. This results in artifacts in rendering, and (slightly)
        // inaccurate hit testing. Inflate the bounds for now as a work around
        //
        // This also occurs for Ideal mode, for certain font/fontsize combinations.
        //
        // The amount of inflation depends on the fontsize, so that scaling
        // the result doesn't cause false hit-testing far away from the text
        // But inflate by at most 1px.
        if (CoreCompatibilityPreferences.GetIncludeAllInkInBoundingBox())
        {
            if (!bounds.IsEmpty)
            {
                // Inflate bounds
                var inflation = Math.Min(_renderingEmSize / 7.0, 1.0);
                bounds.Inflate(inflation, inflation);
            }
        }
        else // user opted out of the fix - this is the 4.0 code
        {
            if (TextFormattingMode.Display == _textFormattingMode && !bounds.IsEmpty)
                // Inflate bounds
                bounds.Inflate(1.0, 1.0);
        }

        if ((_flags & GlyphRunFlags.CacheInkBounds) != 0) _inkBoundingBox = bounds;

        return bounds;
    }

    private double AdjustAdvanceForDisplayLayout(double advance,
        double oneSideBearing,
        double otherSideBearing)
    {
        // AdvanceHeight is used to compute the bounding box. In some case, eg. the dash
        // character '-', the bounding box is computed to be empty in Display
        // TextFormattingMode (because the metrics are rounded to be pixel aligned) and so the
        // dash is not rendered!
        //
        // Thus we coerce ah to be at least 1 pixel greater than tsb + bsb to gurantee that all
        // glyphs will be rendered (with non-zero bounding box).
        //
        // Note: A side effect to this is that spaces will now be processed when rendering.
        // That is, if the bounding box was empty the rendering engine will not process the
        // text for rendering. But now even spaces will be processed but will be rendered as
        // empty space.

        // This problem also applies to the width of some characters, such as '.', ':', and 'l'
        // The fix is the same: coerce AdvanceWidth to be at least
        // LeftSideBearing + RightSideBearing + 1 pixels.

        return Math.Max(advance, oneSideBearing + otherSideBearing + 1);
    }

    private Rect ComputeInkBoundingBoxLtoR(GlyphMetrics[] glyphMetrics)
    {
        // We don't use Rect and Rect.Union to accumulate the bounding box
        // because this function is a hot spot and Rect methods perform extra checks that we don't need.

        var accLeft = double.PositiveInfinity;
        var accTop = double.PositiveInfinity;
        var accRight = double.NegativeInfinity;
        var accBottom = double.NegativeInfinity;
        double accAdvance = 0;

        var designToEm = _renderingEmSize / _glyphTypeface.DesignEmHeight;

        var glyphCount = GlyphCount;

        for (var i = 0; i < glyphCount; ++i)
        {
            EmGlyphMetrics emGlyphMetrics = new(glyphMetrics[i], designToEm, _pixelsPerDip, _textFormattingMode);

            if (TextFormattingMode.Display == _textFormattingMode)
            {
                // Workaround for short or narrow glyphs - see comment in
                // AdjustAdvanceForDisplayLayout
                emGlyphMetrics.AdvanceHeight = AdjustAdvanceForDisplayLayout(
                    emGlyphMetrics.AdvanceHeight,
                    emGlyphMetrics.TopSideBearing,
                    emGlyphMetrics.BottomSideBearing);
                emGlyphMetrics.AdvanceWidth = AdjustAdvanceForDisplayLayout(
                    emGlyphMetrics.AdvanceWidth,
                    emGlyphMetrics.LeftSideBearing,
                    emGlyphMetrics.RightSideBearing);
            }

            if (GlyphOffsets != null)
            {
                var glyphOffset = GetGlyphOffset(i);

                var originX = accAdvance + glyphOffset.X;

                accAdvance += _advanceWidths[i];

                var horBaselineOriginY = -glyphOffset.Y;

                double left, right, bottom, top;

                left = originX + emGlyphMetrics.LeftSideBearing;
                right = originX + emGlyphMetrics.AdvanceWidth - emGlyphMetrics.RightSideBearing;
                bottom = horBaselineOriginY + emGlyphMetrics.Baseline;
                top = bottom - emGlyphMetrics.AdvanceHeight + emGlyphMetrics.TopSideBearing +
                      emGlyphMetrics.BottomSideBearing;

                // skip blank glyphs, as they don't contain ink
                if (left + InkMetricsEpsilon >= right ||
                    top + InkMetricsEpsilon >= bottom)
                    continue;

                if (accLeft > left)
                    accLeft = left;

                if (accTop > top)
                    accTop = top;

                if (accRight < right)
                    accRight = right;

                if (accBottom < bottom)
                    accBottom = bottom;
            }
            else
            {
                double left, right, top;

                left = accAdvance + emGlyphMetrics.LeftSideBearing;
                right = accAdvance + emGlyphMetrics.AdvanceWidth - emGlyphMetrics.RightSideBearing;
                top = emGlyphMetrics.Baseline - emGlyphMetrics.AdvanceHeight + emGlyphMetrics.TopSideBearing +
                      emGlyphMetrics.BottomSideBearing;

                accAdvance += _advanceWidths[i];

                // skip blank glyphs, as they don't contain ink
                if (left + InkMetricsEpsilon >= right ||
                    top + InkMetricsEpsilon >= emGlyphMetrics.Baseline)
                    continue;

                if (accLeft > left)
                    accLeft = left;

                if (accTop > top)
                    accTop = top;

                if (accRight < right)
                    accRight = right;

                if (accBottom < emGlyphMetrics.Baseline)
                    accBottom = emGlyphMetrics.Baseline;
            }
        }

        if (accLeft > accRight)
            return Rect.Empty;

        return new Rect(
            accLeft,
            accTop,
            accRight - accLeft,
            accBottom - accTop
        );
    }

    public Geometry BuildGeometry()
    {
        CheckInitialized(); // This can only be called on fully initialized GlyphRun

        GeometryGroup accumulatedGeometry = null;
        double accAdvance = 0;
        for (var i = 0; i < GlyphCount; ++i)
        {
            var glyphIndex = _glyphIndices[i];

            double originX;
            if (IsLeftToRight)
            {
                originX = accAdvance;
                originX += GetGlyphOffset(i).X;
            }
            else
            {
                // no languages support sideways and right to left in the same run
                Debug.Assert(!IsSideways);

                var nominalAdvance = TextFormatterImp.RoundDip(
                    _glyphTypeface.GetAdvanceWidth(glyphIndex, _pixelsPerDip, _textFormattingMode, IsSideways) *
                    _renderingEmSize,
                    _pixelsPerDip, _textFormattingMode);

                originX = -accAdvance;
                originX -= nominalAdvance + GetGlyphOffset(i).X;
            }

            accAdvance += _advanceWidths[i];

            var originY = -GetGlyphOffset(i).Y;

            var glyphGeometry = _glyphTypeface.ComputeGlyphOutline(glyphIndex, IsSideways, _renderingEmSize);
            if (glyphGeometry.IsEmpty())
                continue;

            // transform glyphGeometry to the glyph origin
            glyphGeometry.Transform = new TranslateTransform(originX + _baselineOrigin.X, originY + _baselineOrigin.Y);

            accumulatedGeometry ??= new GeometryGroup
            {
                FillRule = FillRule.Nonzero
            };

            accumulatedGeometry.Children.Add(
                glyphGeometry.GetOutlinedPathGeometry(RelativeFlatteningTolerance, ToleranceType.Relative));
        }

        // Make sure to always return Geometry.Empty from public methods for empty geometries.
        if (accumulatedGeometry == null || accumulatedGeometry.IsEmpty())
            return Geometry.Empty;
        return accumulatedGeometry;
    }

    public Rect ComputeAlignmentBox()
    {
        CheckInitialized(); // This can only be called on fully initialized GlyphRun

        // cache AdvanceWidth value in a local variable because it involves a loop
        var advanceWidth = AdvanceWidth;

        // AdvanceWidth could be negative, but Rect.Width cannot
        // be negative. 
        var extendToRight = IsLeftToRight;
        if (advanceWidth < 0.0)
        {
            extendToRight = !extendToRight;
            advanceWidth = -advanceWidth;
        }

        if (extendToRight)
            return new Rect(
                0,
                -Ascent,
                advanceWidth,
                Height
            );

        return new Rect(
            -advanceWidth,
            -Ascent,
            advanceWidth,
            Height
        );
    }

    internal void EmitBackground(DrawingContext dc, Brush backgroundBrush)
    {
        double advanceWidth;

        // AdvanceWidth could be negative, but Rect.Width cannot
        // be negative. Don't paint the
        // background - it would paint over earlier glyphs.
        if (backgroundBrush != null && (advanceWidth = AdvanceWidth) > 0.0)
        {
            Rect backgroundRect;

            if (IsLeftToRight)
                backgroundRect = new Rect(
                    _baselineOrigin.X,
                    _baselineOrigin.Y - Ascent,
                    advanceWidth,
                    Height
                );
            else
                backgroundRect = new Rect(
                    _baselineOrigin.X - advanceWidth,
                    _baselineOrigin.Y - Ascent,
                    advanceWidth,
                    Height
                );

            dc.DrawRectangle(
                backgroundBrush,
                null,
                backgroundRect
            );
        }
    }

    private void CreateOnChannel(DUCE.Channel channel)
    {
        Debug.Assert(_glyphTypeface != null);

        var glyphCount = GlyphCount;

        //
        // The InkBoundingBox + the Origin produce the true InkBoundingBox.
        //
        // Not sure why the bounding box code doesn't adjust for this when you
        // ask for the bounding box, instead everything
        // that is interested in the bounding box has to do this calculation.
        //


        var adjustedInkBoundingBox = ComputeInkBoundingBox();

        if (!adjustedInkBoundingBox.IsEmpty) adjustedInkBoundingBox.Offset((Vector)BaselineOrigin);

        DUCE.MILCMD_GLYPHRUN_CREATE command;
        command.Type = MILCMD.MilCmdGlyphRunCreate;
        command.Handle = _mcr.GetHandle(channel);
        command.GlyphRunFlags = ComposeFlags();
        command.Origin.X = (float)_baselineOrigin.X;
        command.Origin.Y = (float)_baselineOrigin.Y;
        command.MuSize = (float)_renderingEmSize;
        command.ManagedBounds = adjustedInkBoundingBox;
        command.GlyphCount = checked((ushort)glyphCount);
        command.BidiLevel = checked((ushort)_bidiLevel);
        command.pIDWriteFont = (ulong)_glyphTypeface.GetDWriteFontAddRef;
        command.DWriteTextMeasuringMethod = DWriteTypeConverter.Convert(_textFormattingMode);

        // Advances
        // Offsets
        // Change HasYPositions to HasOffsets

        // BidiLevel
        // Fix font file name (remove first 4 characters)

        unsafe
        {
            // calculate variable data size

            // glyph indices
            var varDataSize = glyphCount * sizeof(ushort);

            // advance widths
            varDataSize += glyphCount * sizeof(float);

            // offsets
            if (_glyphOffsets != null && _glyphOffsets.Count != 0) varDataSize += glyphCount * 2 * sizeof(float);

            channel.BeginCommand(
                (byte*)&command,
                sizeof(DUCE.MILCMD_GLYPHRUN_CREATE),
                varDataSize
            );

            // Send indices
            // Send advances
            // [optional] Send offsets

            {
                // transmit glyph indices
                {
                    if (glyphCount <= MaxStackAlloc / sizeof(ushort))
                    {
                        // glyph count small enough, send all data at once
                        var pGlyphIndices = stackalloc ushort[glyphCount];

                        for (var i = 0; i < glyphCount; ++i) pGlyphIndices[i] = _glyphIndices[i];
                        channel.AppendCommandData((byte*)pGlyphIndices, glyphCount * sizeof(ushort));
                    }
                    else
                    {
                        // glyph count is not small, use per-glyph transmitting
                        for (var i = 0; i < glyphCount; ++i)
                        {
                            var glyphIndex = _glyphIndices[i];
                            channel.AppendCommandData((byte*)&glyphIndex, sizeof(ushort));
                        }
                    }
                }

                // transmit advance widths
                {
                    if (glyphCount <= MaxStackAlloc / sizeof(float))
                    {
                        var pAdvanceWidths = stackalloc float[glyphCount];

                        for (var i = 0; i < glyphCount; i++) pAdvanceWidths[i] = (float)_advanceWidths[i];
                        channel.AppendCommandData((byte*)pAdvanceWidths, glyphCount * sizeof(float));
                    }
                    else
                    {
                        for (var i = 0; i < glyphCount; i++)
                        {
                            var advanceWidth = (float)_advanceWidths[i];
                            channel.AppendCommandData((byte*)&advanceWidth, sizeof(float));
                        }
                    }
                }

                // offsets
                {
                    if (_glyphOffsets != null && _glyphOffsets.Count != 0)
                    {
                        if (glyphCount <= MaxStackAlloc / (2 * sizeof(float)))
                        {
                            var pOffsets = stackalloc float[2 * glyphCount];

                            for (var i = 0; i < glyphCount; i++)
                            {
                                pOffsets[2 * i] = (float)_glyphOffsets[i].X;
                                pOffsets[2 * i + 1] = (float)_glyphOffsets[i].Y;
                            }

                            channel.AppendCommandData((byte*)pOffsets, 2 * glyphCount * sizeof(float));
                        }
                        else
                        {
                            for (var i = 0; i < glyphCount; i++)
                            {
                                var x = (float)_glyphOffsets[i].X;
                                var y = (float)_glyphOffsets[i].Y;
                                channel.AppendCommandData((byte*)&x, sizeof(float));
                                channel.AppendCommandData((byte*)&y, sizeof(float));
                            }
                        }
                    }
                }
            }
            channel.EndCommand();
        }
    }


    private ushort ComposeFlags()
    {
        ushort flags = 0;

        if (IsSideways)
            flags |= MilGlyphRun.Sideways;

        if (_glyphOffsets != null && _glyphOffsets.Count != 0)
            flags |= MilGlyphRun.HasOffsets;

        return flags;
    }


    private void FindNearestCaretStop(
        int characterIndex,
        IList<bool> caretStops,
        out int caretStopIndex,
        out int codePointsUntilNextStop)
    {
        caretStopIndex = -1;
        codePointsUntilNextStop = -1;

        if (characterIndex < 0 || characterIndex >= caretStops.Count)
            return;

        // Find the closest caret stop at the character index or to the left of it.
        for (var i = characterIndex; i >= 0; --i)
            if (caretStops[i])
            {
                caretStopIndex = i;
                break;
            }

        // Couldn't find a caret stop at the character index or to the left of it.
        // Search to the right.
        if (caretStopIndex == -1)
            for (var i = characterIndex + 1; i < caretStops.Count; ++i)
                if (caretStops[i])
                {
                    caretStopIndex = i;
                    break;
                }

        // No caret stops found, the glyph run is not hit testable.
        if (caretStopIndex == -1) return;

        for (var lastStop = caretStopIndex + 1; lastStop < caretStops.Count; ++lastStop)
            if (caretStops[lastStop])
            {
                // There is a next caret stop.
                codePointsUntilNextStop = lastStop - caretStopIndex;
                return;
            }

        // There is no next caret stop.
    }

    private void CheckInitialized()
    {
        if (!IsInitialized) throw new InvalidOperationException(SR.InitializationIncomplete);

        // Ensure the bits are set consistently. The object cannot be in both states.
        Debug.Assert(!IsInitializing);
    }

    private void CheckInitializing()
    {
        if (!IsInitializing) throw new InvalidOperationException(SR.NotInInitialization);

        // Ensure the bits are set consistently. The object cannot be in both states.
        Debug.Assert(!IsInitialized);
    }

    private struct EmGlyphMetrics
    {
        internal EmGlyphMetrics(GlyphMetrics glyphMetrics, double designToEm, double pixelsPerDip,
            TextFormattingMode textFormattingMode)
        {
            if (TextFormattingMode.Display == textFormattingMode)
            {
                AdvanceWidth =
                    TextFormatterImp.RoundDipForDisplayMode(designToEm * glyphMetrics.AdvanceWidth, pixelsPerDip);
                AdvanceHeight =
                    TextFormatterImp.RoundDipForDisplayMode(designToEm * glyphMetrics.AdvanceHeight, pixelsPerDip);
                LeftSideBearing =
                    TextFormatterImp.RoundDipForDisplayMode(designToEm * glyphMetrics.LeftSideBearing, pixelsPerDip);
                RightSideBearing =
                    TextFormatterImp.RoundDipForDisplayMode(designToEm * glyphMetrics.RightSideBearing, pixelsPerDip);
                TopSideBearing =
                    TextFormatterImp.RoundDipForDisplayMode(designToEm * glyphMetrics.TopSideBearing, pixelsPerDip);
                BottomSideBearing =
                    TextFormatterImp.RoundDipForDisplayMode(designToEm * glyphMetrics.BottomSideBearing, pixelsPerDip);
                Baseline = TextFormatterImp.RoundDipForDisplayMode(
                    designToEm * GlyphTypeface.BaselineHelper(glyphMetrics), pixelsPerDip);
            }
            else
            {
                AdvanceWidth = designToEm * glyphMetrics.AdvanceWidth;
                AdvanceHeight = designToEm * glyphMetrics.AdvanceHeight;
                LeftSideBearing = designToEm * glyphMetrics.LeftSideBearing;
                RightSideBearing = designToEm * glyphMetrics.RightSideBearing;
                TopSideBearing = designToEm * glyphMetrics.TopSideBearing;
                BottomSideBearing = designToEm * glyphMetrics.BottomSideBearing;
                Baseline = designToEm * GlyphTypeface.BaselineHelper(glyphMetrics);
            }
        }

        internal readonly double LeftSideBearing;
        internal double AdvanceWidth;
        internal readonly double RightSideBearing;
        internal readonly double TopSideBearing;
        internal double AdvanceHeight;
        internal readonly double BottomSideBearing;
        internal readonly double Baseline;
    }


    internal struct Scale
    {
        internal Scale(ref Matrix matrix)
        {
            var m11 = matrix.M11;
            var m12 = matrix.M12;
            var m21 = matrix.M21;
            var m22 = matrix.M22;

            // Calculate redundant data.
            _baseVectorX = Math.Sqrt(m11 * m11 + m12 * m12);

            // Check for wrong matrix.
            if (double.IsNaN(_baseVectorX))
                _baseVectorX = 0;

            _baseVectorY = _baseVectorX == 0 ? 0 : Math.Abs(m11 * m22 - m12 * m21) / _baseVectorX;
            if (double.IsNaN(_baseVectorY))
                _baseVectorY = 0;
        }

        internal bool IsValid => _baseVectorX != 0 && _baseVectorY != 0;

        internal bool IsSame(ref Scale scale)
        {
            //
            // allow some imprecision that can appear because
            // of matrix computations.
            //
            return _baseVectorX * 0.999999999 <= scale._baseVectorX &&
                   _baseVectorX * 1.000000001 >= scale._baseVectorX &&
                   _baseVectorY * 0.999999999 <= scale._baseVectorY &&
                   _baseVectorY * 1.000000001 >= scale._baseVectorY;
        }

        internal double _baseVectorX, _baseVectorY;
    }


    private class DefaultCaretStopList : IList<bool>
    {
        public DefaultCaretStopList(int codePointCount)
        {
            Count = codePointCount + 1;
        }


        public int IndexOf(bool item)
        {
            throw new NotSupportedException();
        }

        public void Insert(int index, bool item)
        {
            throw new NotSupportedException();
        }

        public bool this[int index]
        {
            get => true;
            set => throw new NotSupportedException();
        }

        public void RemoveAt(int index)
        {
            throw new NotSupportedException();
        }


        public void Add(bool item)
        {
            throw new NotSupportedException();
        }

        public void Clear()
        {
            throw new NotSupportedException();
        }

        public bool Contains(bool item)
        {
            throw new NotSupportedException();
        }

        public void CopyTo(bool[] array, int arrayIndex)
        {
            throw new NotSupportedException();
        }

        public int Count { get; }

        public bool IsReadOnly => true;

        public bool Remove(bool item)
        {
            throw new NotSupportedException();
        }


        IEnumerator<bool> IEnumerable<bool>.GetEnumerator()
        {
            throw new NotSupportedException();
        }


        IEnumerator IEnumerable.GetEnumerator()
        {
            throw new NotSupportedException();
        }
    }

    private class DefaultClusterMap : IList<ushort>
    {
        public DefaultClusterMap(int count)
        {
            Count = count;
        }


        public int IndexOf(ushort item)
        {
            throw new NotSupportedException();
        }

        public void Insert(int index, ushort item)
        {
            throw new NotSupportedException();
        }

        public ushort this[int index]
        {
            get => (ushort)index;
            set => throw new NotSupportedException();
        }

        public void RemoveAt(int index)
        {
            throw new NotSupportedException();
        }


        public void Add(ushort item)
        {
            throw new NotSupportedException();
        }

        public void Clear()
        {
            throw new NotSupportedException();
        }

        public bool Contains(ushort item)
        {
            throw new NotSupportedException();
        }

        public void CopyTo(ushort[] array, int arrayIndex)
        {
            throw new NotSupportedException();
        }

        public int Count { get; }

        public bool IsReadOnly => true;

        public bool Remove(ushort item)
        {
            throw new NotSupportedException();
        }


        IEnumerator<ushort> IEnumerable<ushort>.GetEnumerator()
        {
            throw new NotSupportedException();
        }


        IEnumerator IEnumerable.GetEnumerator()
        {
            throw new NotSupportedException();
        }
    }


    [Flags]
    private enum GlyphRunFlags : byte
    {
        None = 0x00,

        IsSideways = 0x01,

        IsInitialized = 0x08,

        IsInitializing = 0x10,

        CacheInkBounds = 0x20
    }

#if WPF_XPLAT
    internal FontFaceId VeloraFontFaceId { get; set; }
    internal PositionedGlyph[] VeloraPositionedGlyphs { get; set; }
#endif
}