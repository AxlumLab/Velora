// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if WPF_XPLAT
#nullable enable

using System.Collections;
using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;
using System.Diagnostics.Tracing;
using System.Formats.Nrbf;
using System.Globalization;
using System.IO;
using System.Private.Windows.Nrbf;
using System.Reflection.Metadata;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Windows;
using System.Windows.Media;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;
using MS.Internal.Text.TextInterface.Native;
using DATADIR = System.Runtime.InteropServices.ComTypes.DATADIR;
using IAdviseSink = Windows.Win32.System.Com.IAdviseSink;
using IEnumFORMATETC = Windows.Win32.System.Com.IEnumFORMATETC;
using IEnumSTATDATA = Windows.Win32.System.Com.IEnumSTATDATA;

namespace System
{
    internal static class XplatArgumentExtensions
    {
        public static T OrThrowIfNull<T>([NotNull] this T? value,
            [CallerArgumentExpression(nameof(value))] string? paramName = null)
        {
            if (value is null) throw new ArgumentNullException(paramName);
            return value;
        }
    }
}

namespace MS.Internal
{
    internal sealed class Span(object element, int length)
    {
        public object Element = element;
        public int Length = length;
    }

    internal static unsafe class TrueTypeSubsetter
    {
        public static byte[] ComputeSubset(void* fontData, int fileSize, Uri sourceUri, int directoryOffset,
            ushort[] glyphArray)
        {
            return [];
        }
    }
}

namespace MS.Internal.Composition
{
    internal static class Version
    {
        public const uint MilSdkVersion = 0x20090801;
    }
}

namespace MS.Internal.Telemetry.PresentationCore
{
    internal static class TelemetryEventSource
    {
        public static EventSourceOptions MeasuresOptions()
        {
            return default;
        }
    }

    internal static class ControlsTraceLogger
    {
        public static void LogUsedControlsDetails()
        {
        }
    }

    internal sealed class TraceLoggingProvider
    {
        public static EventSource? GetProvider()
        {
            return null;
        }
    }
}

namespace MS.Internal.Text.TextInterface
{
    namespace Interfaces
    {
    }

    namespace Native
    {
        internal struct IDWriteFactory
        {
        }

        internal struct IDWriteTextAnalyzer
        {
        }
    }

    internal static class LocalizedErrorMsgs
    {
        internal static string? EnumeratorNotStarted { get; set; }
        internal static string? EnumeratorReachedEnd { get; set; }
    }

    internal static class DWriteTypeConverter
    {
        public static FontWeight Convert(System.Windows.FontWeight weight)
        {
            return (FontWeight)weight.ToOpenTypeWeight();
        }

        public static FontStretch Convert(System.Windows.FontStretch stretch)
        {
            return (FontStretch)stretch.ToOpenTypeStretch();
        }

        public static FontStyle Convert(System.Windows.FontStyle style)
        {
            return style == FontStyles.Italic ? FontStyle.Italic :
                style == FontStyles.Oblique ? FontStyle.Oblique : FontStyle.Normal;
        }

        public static ushort Convert(TextFormattingMode mode)
        {
            return (ushort)mode;
        }
    }

    internal struct GlyphOffset
    {
        public float du;
        public float dv;
    }

    internal enum DWriteFontFeatureTag : uint
    {
        AlternateAnnotationForms,
        AlternateHalfWidth,
        AlternativeFractions,
        CapitalSpacing,
        CaseSensitiveForms,
        ContextualAlternates,
        ContextualLigatures,
        ContextualSwash,
        DiscretionaryLigatures,
        ExpertForms,
        Fractions,
        FullWidth,
        HalfWidth,
        HistoricalForms,
        HistoricalLigatures,
        HojoKanjiForms,
        JIS04Forms,
        JIS78Forms,
        JIS83Forms,
        JIS90Forms,
        Kerning,
        LiningFigures,
        MathematicalGreek,
        NLCKanjiForms,
        OldStyleFigures,
        Ordinals,
        PetiteCapitals,
        PetiteCapitalsFromCapitals,
        ProportionalAlternateWidth,
        ProportionalFigures,
        ProportionalWidths,
        QuarterWidths,
        RubyNotationForms,
        ScientificInferiors,
        SimplifiedForms,
        SlashedZero,
        SmallCapitals,
        SmallCapitalsFromCapitals,
        StandardLigatures,
        StylisticAlternates,
        StylisticSet1,
        StylisticSet2,
        StylisticSet3,
        StylisticSet4,
        StylisticSet5,
        StylisticSet6,
        StylisticSet7,
        StylisticSet8,
        StylisticSet9,
        StylisticSet10,
        StylisticSet11,
        StylisticSet12,
        StylisticSet13,
        StylisticSet14,
        StylisticSet15,
        StylisticSet16,
        StylisticSet17,
        StylisticSet18,
        StylisticSet19,
        StylisticSet20,
        Subscript,
        Superscript,
        Swash,
        TabularFigures,
        ThirdWidths,
        Titling,
        TraditionalForms,
        TraditionalNameForms,
        Unicase
    }

    internal struct DWriteFontFeature(DWriteFontFeatureTag tag, uint param)
    {
        public DWriteFontFeatureTag NameTag = tag;
        public uint Parameter = param;
    }

    internal struct GlyphMetrics
    {
        public int LeftSideBearing;
        public uint AdvanceWidth;
        public int RightSideBearing;
        public int TopSideBearing;
        public uint AdvanceHeight;
        public int BottomSideBearing;
        public int VerticalOriginY;
    }

    internal struct FontMetrics
    {
        public ushort DesignUnitsPerEm;
        public ushort Ascent;
        public ushort Descent;
        public short LineGap;
        public ushort CapHeight;
        public ushort XHeight;
        public short UnderlinePosition;
        public ushort UnderlineThickness;
        public short StrikethroughPosition;
        public ushort StrikethroughThickness;
        public double Baseline => DesignUnitsPerEm > 0 ? (double)Ascent / DesignUnitsPerEm : 0.8;

        public double LineSpacing =>
            DesignUnitsPerEm > 0 ? (double)(Ascent + Descent + LineGap) / DesignUnitsPerEm : 1.2;
    }

    internal interface IFontSource
    {
        Uri Uri { get; }
        bool IsComposite { get; }
        DateTime GetLastWriteTimeUtc();
        UnmanagedMemoryStream GetUnmanagedStream();
        void TestFileOpenable();
    }

    internal interface IFontSourceFactory
    {
        IFontSource Create(string uriString);
    }

    internal interface IClassification
    {
        void GetCharAttribute(int unicodeScalar, out bool isCombining, out bool needsCaretInfo, out bool isIndic,
            out bool isDigit, out bool isLatin, out bool isStrong);
    }

    internal sealed class ItemProps
    {
        public CultureInfo? DigitCulture;
        public bool HasCombiningMark;
        public bool HasExtendedCharacter;
        public bool IsIndic;
        public bool IsLatin;
        public bool IsStrong;
        public bool NeedsCaretInfo;
        public object? NumberSubstitution;
        public object? ScriptAnalysis;

        public bool CanShapeTogether(ItemProps other)
        {
            return false;
        }
    }

    internal sealed unsafe class TextAnalyzer
    {
        public const char CharHyphen = '-';

        public static IList<Span> Itemize(
            char* text,
            uint length,
            CultureInfo culture,
            IDWriteFactory* factory,
            bool isRightToLeft,
            CultureInfo numberCulture,
            bool ignoreUserOverride,
            uint numberSubstitutionMethod,
            IClassification classification,
            object pfnCreateTextAnalysisSink,
            object pfnGetScriptAnalysis,
            object pfnGetNumberSubstitution,
            object pfnCreateTextAnalysisSource)
        {
            return new List<Span>();
        }

        public static void GetGlyphs(
            char* textString, uint textLength, Font font, ushort blankGlyph, bool isSideways, bool isRightToLeft,
            CultureInfo cultureInfo, DWriteFontFeature[][] features, uint[] featureRangeLengths, uint maxGlyphCount,
            TextFormattingMode textFormattingMode, ItemProps itemProps, ushort* clusterMap, ushort* textProps,
            ushort* glyphIndices,
            uint* glyphProps, int* pfCanGlyphAlone, out uint actualGlyphCount)
        {
            actualGlyphCount = 0;
        }

        public void GetGlyphPlacements(
            char* textString, ushort* clusterMap, ushort* textProps, uint textLength, ushort* glyphIndices,
            uint* glyphProps,
            uint glyphCount, Font font, double fontEmSize, double scalingFactor, bool isSideways,
            bool isRightToLeft, CultureInfo cultureInfo, DWriteFontFeature[][] features, uint[] featureRangeLengths,
            TextFormattingMode textFormattingMode, ItemProps itemProps, float pixelsPerDip, int* glyphAdvances,
            out GlyphOffset[] glyphOffsets)
        {
            glyphOffsets = [];
        }

        public static void GetGlyphsAndTheirPlacements(
            char* textString, uint textLength, Font font, ushort blankGlyph, bool isSideways, bool isRightToLeft,
            CultureInfo cultureInfo, DWriteFontFeature[][] features, uint[] featureRangeLengths, double fontEmSize,
            double scalingFactor,
            float pixelsPerDip, TextFormattingMode textFormattingMode, ItemProps itemProps,
            out ushort[] clusterMap, out ushort[] glyphIndices, out int[] glyphAdvances, out GlyphOffset[] glyphOffsets)
        {
            clusterMap = [];
            glyphIndices = [];
            glyphAdvances = [];
            glyphOffsets = [];
        }
    }

    internal sealed class FontFileLoader
    {
    }

    internal sealed class Factory
    {
        public IntPtr DWriteFactory => IntPtr.Zero;

        public static Factory Create(FactoryType type, IFontSourceCollectionFactory collectionFactory,
            IFontSourceFactory sourceFactory)
        {
            return new Factory();
        }

        public static bool IsLocalUri(Uri uri)
        {
            return uri != null && uri.IsFile;
        }

        public FontCollection GetSystemFontCollection()
        {
            return new FontCollection();
        }

        public FontCollection GetFontCollection(Uri uri)
        {
            return new FontCollection();
        }

        public TextAnalyzer CreateTextAnalyzer()
        {
            return new TextAnalyzer();
        }

        public Font CreateFontFromFile(FontFile file, uint faceIndex)
        {
            return new Font();
        }

        public FontFace CreateFontFace(FontFile file, uint faceIndex, FontSimulations simulations)
        {
            return new FontFace();
        }

        public FontFace CreateFontFace(Uri uri, uint faceIndex, FontSimulations simulations)
        {
            return new FontFace();
        }
    }

    internal sealed class FontCollection
    {
        internal FontFamily? this[string familyName] => null;
        internal FontFamily? this[uint index] => null;
        internal uint FamilyCount => 0;

        internal bool FindFamilyName(string familyName, out uint index)
        {
            index = 0;
            return false;
        }

        internal Font? GetFontFromFontFace(FontFace fontFace)
        {
            return null;
        }
    }

    internal sealed class FontFamily : IEnumerable<Font>
    {
        internal uint Count => 0;
        internal uint FamilyNameCount => 0;
        internal string OrdinalName => string.Empty;
        internal LocalizedStrings FamilyNames => new();
        internal LocalizedStrings FamilyNamesCollection => new();
        internal FontMetrics Metrics => default;

        public IEnumerator<Font> GetEnumerator()
        {
            yield break;
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        internal FontMetrics DisplayMetrics(float emSize, float pixelsPerDip)
        {
            return default;
        }

        internal FontList GetMatchingFonts(FontWeight weight, FontStretch stretch, FontStyle style)
        {
            return new FontList();
        }

        internal Font GetFirstMatchingFont(FontWeight weight, FontStretch stretch, FontStyle style)
        {
            return new Font();
        }
    }

    internal sealed class FontList : IEnumerable<Font>
    {
        internal uint Count => 0;
        internal Font? this[uint index] => null;

        public IEnumerator<Font> GetEnumerator()
        {
            yield break;
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }

    internal sealed class Font : IDisposable
    {
        internal IntPtr DWriteFontAddRef => IntPtr.Zero;
        internal LocalizedStrings FaceNames => new();
        internal FontWeight Weight => default;
        internal FontStretch Stretch => default;
        internal FontStyle Style => default;
        internal double Version => 1.0;

        internal double Baseline => 0;
        internal double CapsHeight => 0;
        internal double XHeight => 0;
        internal FontMetrics Metrics => default;

        internal FontSimulations SimulationFlags => FontSimulations.None;
        internal bool IsSymbolFont => false;
        internal FontFamily Family => new();

        public void Dispose()
        {
        }

        internal static void ResetFontFaceCache()
        {
        }

        internal FontFace CreateFontFace()
        {
            return new FontFace();
        }

        internal FontFace GetFontFace()
        {
            return new FontFace();
        }

        internal bool HasCharacter(uint unicodeValue)
        {
            return true;
        }

        internal FontMetrics DisplayMetrics(float emSize, float pixelsPerDip)
        {
            return default;
        }

        internal bool GetInformationalStrings(InformationalStringID id, out LocalizedStrings strings)
        {
            strings = new LocalizedStrings();
            return false;
        }

        internal void AddRef()
        {
        }

        internal void Release()
        {
        }
    }

    internal sealed unsafe class FontFace : IDisposable
    {
        internal IntPtr DWriteFontFaceAddRef => IntPtr.Zero;
        internal FontFaceType Type => FontFaceType.TrueType;
        internal uint Index => 0;
        internal FontSimulations SimulationFlags => FontSimulations.None;
        internal bool IsSymbolFont => false;
        internal FontMetrics Metrics => default;
        internal ushort GlyphCount => 0;

        public void Dispose()
        {
        }

        internal void Release()
        {
        }

        internal ushort[] GetArrayOfGlyphIndices(uint* pCodePoints, uint characterCount)
        {
            return [];
        }

        internal ushort[] GetArrayOfGlyphIndices(ReadOnlySpan<uint> codePoints)
        {
            return [];
        }

        internal void GetArrayOfGlyphIndices(uint* pCodePoints, uint characterCount, ushort* pGlyphIndices)
        {
        }

        internal void GetDesignGlyphMetrics(ushort* pGlyphIndices, uint glyphCount, GlyphMetrics* pGlyphMetrics)
        {
        }

        internal void GetDisplayGlyphMetrics(ushort* pGlyphIndices, uint glyphCount, GlyphMetrics* pGlyphMetrics,
            float emSize, bool useGdiNatural, bool isSideways, float pixelsPerDip)
        {
        }

        internal void GetGdiCompatibleGlyphMetrics(float emSize, float pixelsPerDip, object transform,
            bool useGdiNatural, ushort* pGlyphIndices, uint glyphCount, GlyphMetrics* pGlyphMetrics)
        {
        }

        internal bool TryGetFontTable(OpenTypeTableTag openTypeTableTag, [NotNullWhen(true)] out byte[]? tableData)
        {
            tableData = null;
            return false;
        }

        internal bool ReadFontTable(OpenTypeTableTag openTypeTableTag, [NotNullWhen(true)] out byte[]? tableData)
        {
            tableData = null;
            return false;
        }

        internal ushort ReadFontEmbeddingRights()
        {
            return 0;
        }

        internal bool ReadFontEmbeddingRights(out ushort fsType)
        {
            fsType = 0;
            return true;
        }

        internal FontFile GetFileZero()
        {
            return new FontFile();
        }
    }

    internal sealed class FontFile : IDisposable
    {
        public void Dispose()
        {
        }

        internal string GetUriPath()
        {
            return string.Empty;
        }
    }

    internal sealed class LocalizedStrings : IDictionary<CultureInfo, string>
    {
        internal uint StringsCount => 0;

        public string this[CultureInfo key]
        {
            get => string.Empty;
            set { }
        }

        public ICollection<CultureInfo> Keys => Array.Empty<CultureInfo>();
        public ICollection<string> Values => Array.Empty<string>();
        public int Count => 0;
        public bool IsReadOnly => true;

        public void Add(CultureInfo key, string value)
        {
        }

        public void Add(KeyValuePair<CultureInfo, string> item)
        {
        }

        public void Clear()
        {
        }

        public bool Contains(KeyValuePair<CultureInfo, string> item)
        {
            return false;
        }

        public bool ContainsKey(CultureInfo key)
        {
            return false;
        }

        public void CopyTo(KeyValuePair<CultureInfo, string>[] array, int arrayIndex)
        {
        }

        public bool Remove(CultureInfo key)
        {
            return false;
        }

        public bool Remove(KeyValuePair<CultureInfo, string> item)
        {
            return false;
        }

        public bool TryGetValue(CultureInfo key, [MaybeNullWhen(false)] out string value)
        {
            value = null;
            return false;
        }

        public IEnumerator<KeyValuePair<CultureInfo, string>> GetEnumerator()
        {
            yield break;
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        internal string GetString(uint index)
        {
            return string.Empty;
        }

        internal string GetLocaleName(uint index)
        {
            return string.Empty;
        }

        internal bool FindLocaleName(string localeName, out uint index)
        {
            index = 0;
            return false;
        }
    }

    internal enum FactoryType
    {
        Shared,
        Isolated
    }

    internal enum FontFaceType
    {
        CFF,
        TrueType,
        TrueTypeCollection,
        Type1,
        Vector,
        Bitmap,
        Unknown
    }

    [Flags]
    internal enum FontSimulations
    {
        None = 0,
        Bold = 1,
        Oblique = 2
    }

    internal enum FontWeight
    {
        Thin = 100,
        Normal = 400,
        Regular = 400,
        Bold = 700
    }

    internal enum FontStretch
    {
        Normal = 5,
        Medium = 5
    }

    internal enum FontStyle
    {
        Normal = 0,
        Oblique = 1,
        Italic = 2
    }

    internal enum OpenTypeTableTag : uint
    {
        TTO_GDEF = 0x46454447,
        TTO_GPOS = 0x534F5047,
        TTO_GSUB = 0x42555347
    }

    internal enum InformationalStringID
    {
        None = 0,
        CopyrightNotice,
        VersionStrings,
        Trademark,
        Manufacturer,
        Designer,
        Description,
        FontVendorURL,
        DesignerURL,
        LicenseDescription,
        LicenseInfoURL,
        Win32FamilyNames,
        WIN32FamilyNames = Win32FamilyNames,
        Win32SubfamilyNames,
        Win32SubFamilyNames = Win32SubfamilyNames,
        PreferredFamilyNames,
        PreferredSubfamilyNames,
        PreferredSubFamilyNames = PreferredSubfamilyNames,
        SampleText,
        FullName,
        PostscriptName,
        PostscriptCIDName
    }
}

namespace System.Windows.Input.Manipulations
{
    public enum Manipulations2D
    {
        None = 0,
        TranslateX = 1,
        TranslateY = 2,
        Translate = 3,
        Scale = 4,
        Rotate = 8,
        All = 15
    }

    public readonly struct Manipulator2D
    {
        public Manipulator2D(int id, float x, float y)
        {
            Id = id;
            X = x;
            Y = y;
        }

        public int Id { get; }
        public float X { get; }
        public float Y { get; }
    }

    public sealed class ManipulationVelocities2D
    {
        public static readonly ManipulationVelocities2D Zero = new();
        public float LinearVelocityX { get; set; }
        public float LinearVelocityY { get; set; }
        public float ExpansionVelocityX { get; set; }
        public float ExpansionVelocityY { get; set; }
        public float AngularVelocity { get; set; }
    }

    public sealed class ManipulationDelta2D
    {
        public float TranslationX { get; set; }
        public float TranslationY { get; set; }
        public float ScaleX { get; set; } = 1f;
        public float ScaleY { get; set; } = 1f;
        public float ExpansionX { get; set; }
        public float ExpansionY { get; set; }
        public float Rotation { get; set; }
    }

    public class Manipulation2DStartedEventArgs : EventArgs
    {
        public float OriginX { get; set; }
        public float OriginY { get; set; }
    }

    public class Manipulation2DDeltaEventArgs : EventArgs
    {
        public float OriginX { get; set; }
        public float OriginY { get; set; }
        public ManipulationDelta2D Delta { get; set; } = new();
        public ManipulationDelta2D Cumulative { get; set; } = new();
        public ManipulationVelocities2D Velocities { get; set; } = ManipulationVelocities2D.Zero;
    }

    public class Manipulation2DCompletedEventArgs : EventArgs
    {
        public float OriginX { get; set; }
        public float OriginY { get; set; }
        public ManipulationDelta2D Total { get; set; } = new();
        public ManipulationVelocities2D Velocities { get; set; } = ManipulationVelocities2D.Zero;
    }

    public sealed class ManipulationParameters2D
    {
    }

    public sealed class ManipulationPivot2D
    {
        public ManipulationPivot2D()
        {
        }

        public ManipulationPivot2D(float x, float y, float radius)
        {
            X = x;
            Y = y;
            Radius = radius;
        }

        public float X { get; set; }
        public float Y { get; set; }
        public float Radius { get; set; }
    }

    public sealed class ManipulationProcessor2D
    {
        public ManipulationProcessor2D(Manipulations2D supportedManipulations)
        {
            SupportedManipulations = supportedManipulations;
        }

        public ManipulationProcessor2D(Manipulations2D supportedManipulations, ManipulationPivot2D pivot)
        {
            SupportedManipulations = supportedManipulations;
            Pivot = pivot;
        }

        public Manipulations2D SupportedManipulations { get; set; }
        public ManipulationPivot2D? Pivot { get; set; }
        public float MinimumScaleRotateRadius { get; set; }

        public event EventHandler<Manipulation2DStartedEventArgs> Started
        {
            add { }
            remove { }
        }

        public event EventHandler<Manipulation2DDeltaEventArgs> Delta
        {
            add { }
            remove { }
        }

        public event EventHandler<Manipulation2DCompletedEventArgs> Completed
        {
            add { }
            remove { }
        }

        public void SetParameters(ManipulationParameters2D parameters)
        {
        }

        public void ProcessManipulators(long timestamp, IEnumerable<Manipulator2D> manipulators)
        {
        }

        public void CompleteManipulation(long timestamp)
        {
        }
    }

    public sealed class InertiaParameters2D
    {
    }

    public sealed class InertiaTranslationBehavior2D
    {
        public float InitialVelocityX { get; set; }
        public float InitialVelocityY { get; set; }
        public float DesiredDeceleration { get; set; }
        public float DesiredDisplacement { get; set; }
    }

    public sealed class InertiaRotationBehavior2D
    {
        public float InitialVelocity { get; set; }
        public float DesiredDeceleration { get; set; }
        public float DesiredRotation { get; set; }
    }

    public sealed class InertiaExpansionBehavior2D
    {
        public float InitialVelocityX { get; set; }
        public float InitialVelocityY { get; set; }
        public float DesiredDeceleration { get; set; }
        public float DesiredExpansionX { get; set; }
        public float DesiredExpansionY { get; set; }
        public float InitialRadius { get; set; }
    }

    public sealed class InertiaProcessor2D
    {
        public bool IsRunning => false;
        public float InitialOriginX { get; set; }
        public float InitialOriginY { get; set; }
        public InertiaTranslationBehavior2D TranslationBehavior { get; set; } = new();
        public InertiaRotationBehavior2D RotationBehavior { get; set; } = new();
        public InertiaExpansionBehavior2D ExpansionBehavior { get; set; } = new();

        public event EventHandler<Manipulation2DDeltaEventArgs> Delta
        {
            add { }
            remove { }
        }

        public event EventHandler<Manipulation2DCompletedEventArgs> Completed
        {
            add { }
            remove { }
        }

        public void SetParameters(InertiaParameters2D parameters)
        {
        }

        public bool Process(long timestamp)
        {
            return false;
        }

        public void Complete(long timestamp)
        {
        }
    }
}

namespace Windows.Win32
{
    internal static class PInvoke
    {
        public static HENHMETAFILE SetEnhMetaFileBits(byte[] data)
        {
            return default;
        }

        public static HENHMETAFILE CopyEnhMetaFile(HENHMETAFILE hmf, string file)
        {
            return default;
        }

        public static bool DeleteEnhMetaFile(HENHMETAFILE hmf)
        {
            return true;
        }
    }

    internal static unsafe class PInvokeCore
    {
        public static HRESULT OleGetClipboard(System.Com.IDataObject** ppDataObj)
        {
            if (ppDataObj != null) *ppDataObj = null;
            return HRESULT.S_OK;
        }

        public static HRESULT OleSetClipboard(System.Com.IDataObject* pDataObj)
        {
            return HRESULT.S_OK;
        }

        public static HRESULT OleFlushClipboard()
        {
            return HRESULT.S_OK;
        }

        public static void ReleaseStgMedium(ref System.Com.STGMEDIUM pmedium)
        {
        }
    }

    namespace Foundation
    {
        internal readonly struct BOOL
        {
            private readonly int _value;

            public BOOL(bool value)
            {
                _value = value ? 1 : 0;
            }

            public BOOL(int value)
            {
                _value = value;
            }

            public static implicit operator bool(BOOL b)
            {
                return b._value != 0;
            }

            public static implicit operator BOOL(bool b)
            {
                return new BOOL(b);
            }

            public static implicit operator int(BOOL b)
            {
                return b._value;
            }

            public static implicit operator BOOL(int v)
            {
                return new BOOL(v);
            }
        }

        internal readonly struct HRESULT
        {
            public static readonly HRESULT S_OK = new(0);
            public static readonly HRESULT S_FALSE = new(1);
            public static readonly HRESULT E_FAIL = new(unchecked((int)0x80004005));
            public static readonly HRESULT E_NOTIMPL = new(unchecked((int)0x80004001));
            public static readonly HRESULT DV_E_FORMATETC = new(unchecked((int)0x80040064));
            public static readonly HRESULT DV_E_TYMED = new(unchecked((int)0x80040069));
            private readonly int _value;

            public HRESULT(int value)
            {
                _value = value;
            }

            public bool Succeeded => _value >= 0;
            public bool Failed => _value < 0;

            public void ThrowOnFailure()
            {
                if (Failed) Marshal.ThrowExceptionForHR(_value);
            }

            public static implicit operator int(HRESULT hr)
            {
                return hr._value;
            }

            public static implicit operator HRESULT(int hr)
            {
                return new HRESULT(hr);
            }
        }

        internal readonly struct HGLOBAL
        {
            public IntPtr Value { get; }

            public HGLOBAL(IntPtr v)
            {
                Value = v;
            }

            public bool IsNull => Value == IntPtr.Zero;

            public static implicit operator IntPtr(HGLOBAL h)
            {
                return h.Value;
            }

            public static implicit operator HGLOBAL(IntPtr h)
            {
                return new HGLOBAL(h);
            }
        }
    }

    namespace Graphics.Gdi
    {
        internal readonly struct HENHMETAFILE
        {
            public static readonly HENHMETAFILE Null = new(0);
            public nint Value { get; }

            public HENHMETAFILE(nint v)
            {
                Value = v;
            }

            public bool IsNull => Value == 0;

            public static explicit operator HENHMETAFILE(nint v)
            {
                return new HENHMETAFILE(v);
            }

            public static implicit operator nint(HENHMETAFILE h)
            {
                return h.Value;
            }
        }

        internal readonly struct HBITMAP
        {
            public static readonly HBITMAP Null = new(0);
            public nint Value { get; }

            public HBITMAP(nint v)
            {
                Value = v;
            }

            public bool IsNull => Value == 0;

            public static explicit operator HBITMAP(nint v)
            {
                return new HBITMAP(v);
            }

            public static implicit operator nint(HBITMAP h)
            {
                return h.Value;
            }
        }

        internal static class XplatHBitmapExtensions
        {
            public static HBITMAP CreateCompatibleBitmap(this HBITMAP hbm, int width, int height)
            {
                return HBITMAP.Null;
            }
        }
    }

    namespace System.Com
    {
        [Flags]
        internal enum TYMED
        {
            TYMED_HGLOBAL = 1,
            TYMED_FILE = 2,
            TYMED_ISTREAM = 4,
            TYMED_ISTORAGE = 8,
            TYMED_GDI = 16,
            TYMED_MFPICT = 32,
            TYMED_ENHMF = 64,
            TYMED_NULL = 0
        }

        internal struct FORMATETC
        {
            public ushort cfFormat;
            public IntPtr ptd;
            public uint dwAspect;
            public int lindex;
            public uint tymed;
        }

        internal struct STGMEDIUM
        {
            public TYMED tymed;
            public Union u;
            public IntPtr pUnkForRelease;

            public HGLOBAL hGlobal
            {
                readonly get => u.hGlobal;
                set => u.hGlobal = value;
            }

            [StructLayout(LayoutKind.Explicit)]
            internal struct Union
            {
                [FieldOffset(0)] public HGLOBAL hGlobal;
                [FieldOffset(0)] public HBITMAP hBitmap;
                [FieldOffset(0)] public HENHMETAFILE hEnhMetaFile;
                [FieldOffset(0)] public IntPtr pstm;
            }
        }

        internal enum DVASPECT
        {
            DVASPECT_CONTENT = 1
        }

        internal enum DATADIR
        {
            DATADIR_GET = 1,
            DATADIR_SET = 2
        }

        internal struct IAdviseSink
        {
        }

        internal struct IEnumSTATDATA
        {
        }

        internal struct IEnumFORMATETC
        {
        }

        internal unsafe interface IManagedWrapper<T>
        {
        }

        internal unsafe struct IDataObject
        {
            public HRESULT QueryGetData(in FORMATETC formatetc)
            {
                return HRESULT.E_NOTIMPL;
            }

            public HRESULT GetData(in FORMATETC formatetcIn, out STGMEDIUM medium)
            {
                medium = default;
                return HRESULT.E_NOTIMPL;
            }

            public HRESULT QueryGetData(FORMATETC* pformatetc)
            {
                return HRESULT.E_NOTIMPL;
            }

            public HRESULT GetData(FORMATETC* pformatetcIn, STGMEDIUM* pmedium)
            {
                return HRESULT.E_NOTIMPL;
            }

            internal unsafe interface Interface
            {
                HRESULT GetData(FORMATETC* pformatetcIn, STGMEDIUM* pmedium);
                HRESULT GetDataHere(FORMATETC* pformatetc, STGMEDIUM* pmedium);
                HRESULT QueryGetData(FORMATETC* pformatetc);
                HRESULT GetCanonicalFormatEtc(FORMATETC* pformatectIn, FORMATETC* pformatetcOut);
                HRESULT SetData(FORMATETC* pformatetc, STGMEDIUM* pmedium, BOOL fRelease);
                HRESULT EnumFormatEtc(uint dwDirection, IEnumFORMATETC** ppenumFormatEtc);
                HRESULT DAdvise(FORMATETC* pformatetc, uint advf, IAdviseSink* pAdvSink, uint* pdwConnection);
                HRESULT DUnadvise(uint dwConnection);
                HRESULT EnumDAdvise(IEnumSTATDATA** ppenumAdvise);
            }
        }
    }

    namespace System.Ole
    {
        internal enum CLIPBOARD_FORMAT : short
        {
            CF_BITMAP = 2,
            CF_ENHMETAFILE = 14
        }
    }
}

namespace System.Private.Windows.Nrbf
{
    internal interface INrbfSerializer
    {
        static abstract bool TryBindToType(TypeName typeName, [NotNullWhen(true)] out Type? type);
        static abstract bool TryGetObject(SerializationRecord record, [NotNullWhen(true)] out object? value);
        static abstract bool TryWriteObject(Stream stream, object value);
        static abstract bool IsFullySupportedType(Type type);
    }

    internal static class CoreNrbfSerializer
    {
        public static bool TryBindToType(TypeName typeName, [NotNullWhen(true)] out Type? type)
        {
            type = null;
            return false;
        }

        public static bool TryGetObject(SerializationRecord record, [NotNullWhen(true)] out object? value)
        {
            value = null;
            return false;
        }

        public static bool TryWriteObject(Stream stream, object value)
        {
            return false;
        }

        public static bool IsFullySupportedType(Type type)
        {
            return false;
        }
    }
}

namespace System.Private.Windows.Ole
{
    using HRESULT = HRESULT;
    using TYMED = global::Windows.Win32.System.Com.TYMED;
    using FORMATETC = global::Windows.Win32.System.Com.FORMATETC;
    using STGMEDIUM = global::Windows.Win32.System.Com.STGMEDIUM;
    using IDataObject = global::Windows.Win32.System.Com.IDataObject;

    internal static class DataFormatNames
    {
        public const string Text = "Text";
        public const string UnicodeText = "UnicodeText";
        public const string Dib = "DeviceIndependentBitmap";
        public const string Bitmap = "Bitmap";
        public const string Emf = "EnhancedMetafile";
        public const string Wmf = "MetaFilePict";
        public const string SymbolicLink = "SymbolicLink";
        public const string Dif = "DataInterchangeFormat";
        public const string Tiff = "TaggedImageFileFormat";
        public const string OemText = "OEMText";
        public const string Palette = "Palette";
        public const string PenData = "PenData";
        public const string Riff = "RiffAudio";
        public const string WaveAudio = "WaveAudio";
        public const string FileDrop = "FileDrop";
        public const string Locale = "Locale";
        public const string Html = "HTML Format";
        public const string Rtf = "Rich Text Format";
        public const string Csv = "CSV";
        public const string String = "System.String";
        public const string Serializable = "PersistentObject";
        public const string Xaml = "Xaml";
        public const string XamlPackage = "XamlPackage";
        public const string InkSerializedFormat = "InkSerializedFormat";
        public const string BinaryFormatBitmap = "BinaryFormatBitmap";
        public const string BinaryFormatMetafile = "BinaryFormatMetafile";
    }

    internal unsafe interface IDataFormat<T> where T : IDataFormat<T>
    {
        string Name { get; }
        int Id { get; }
        static abstract T Create(string name, int id);
    }

    internal unsafe interface IOleServices
    {
        static abstract bool UseNativeClipboardTextFallback { get; }
        static abstract TYMED AllowedTymeds { get; }
        static abstract void EnsureThreadState();
        static abstract HRESULT GetDataHere(string format, object data, FORMATETC* pformatetc, STGMEDIUM* pmedium);
        static abstract HRESULT OleGetClipboard(IDataObject** ppDataObj);
        static abstract HRESULT OleSetClipboard(IDataObject* pDataObj);
        static abstract HRESULT OleFlushClipboard();
    }

    internal interface IComVisibleDataObject
    {
    }

    internal interface IDataObjectInternal
    {
        bool SupportsTypedData { get; }
        object? GetData(string format, bool autoConvert);
        object? GetData(string format);
        object? GetData(Type format);
        bool GetDataPresent(string format, bool autoConvert);
        bool GetDataPresent(string format);
        bool GetDataPresent(Type format);
        string[] GetFormats(bool autoConvert);
        string[] GetFormats();
        void SetData(string format, bool autoConvert, object? data);
        void SetData(string format, object? data);
        void SetData(Type format, object? data);
        void SetData(object? data);
        bool TryGetData<T>([NotNullWhen(true)] [MaybeNullWhen(false)] out T data);
        bool TryGetData<T>(string format, [NotNullWhen(true)] [MaybeNullWhen(false)] out T data);
        bool TryGetData<T>(string format, bool autoConvert, [NotNullWhen(true)] [MaybeNullWhen(false)] out T data);

        bool TryGetData<T>(string format, Func<TypeName, Type?> resolver, bool autoConvert,
            [NotNullWhen(true)] [MaybeNullWhen(false)] out T data);
    }

    internal unsafe interface IDataObjectInternal<TSelf, TInterface> : IDataObjectInternal
        where TSelf : IDataObjectInternal<TSelf, TInterface>
    {
        static abstract TSelf Create();
        static abstract TSelf Create(IDataObject* dataObject);
        static abstract TSelf Create(object data);
        static abstract TSelf Create(TSelf clipboardData, TInterface managedData);
        static abstract IDataObjectInternal Wrap(TInterface data);
        bool TryUnwrapUserDataObject([NotNullWhen(true)] out TInterface? userData);
    }

    internal static class DataFormatsCore<TDataFormat> where TDataFormat : IDataFormat<TDataFormat>
    {
        private static readonly Dictionary<string, TDataFormat> s_byName = new(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<int, TDataFormat> s_byId = new();
        private static int s_nextId = 0xC000;

        public static TDataFormat GetOrAddFormat(string name)
        {
            lock (s_byName)
            {
                if (!s_byName.TryGetValue(name, out var fmt))
                {
                    var id = s_nextId++;
                    fmt = TDataFormat.Create(name, id);
                    s_byName[name] = fmt;
                    s_byId[id] = fmt;
                }

                return fmt;
            }
        }

        public static TDataFormat GetOrAddFormat(int id)
        {
            lock (s_byName)
            {
                if (!s_byId.TryGetValue(id, out var fmt))
                {
                    fmt = TDataFormat.Create($"Format{id}", id);
                    s_byId[id] = fmt;
                    s_byName[fmt.Name] = fmt;
                }

                return fmt;
            }
        }
    }

    internal static class ClipboardCore<TOleServices> where TOleServices : IOleServices
    {
        public static HRESULT Clear()
        {
            return HRESULT.S_OK;
        }

        public static HRESULT Flush()
        {
            return HRESULT.S_OK;
        }

        public static HRESULT GetDataObject(out System.Windows.IDataObject? dataObject)
        {
            dataObject = null;
            return HRESULT.S_OK;
        }

        public static HRESULT GetDataObject<TDataObject, TInterface>(out TInterface? dataObject)
        {
            dataObject = default;
            return HRESULT.S_OK;
        }

        public static HRESULT SetData(object data, bool copy, int retryTimes = 10, int retryDelay = 100)
        {
            return HRESULT.S_OK;
        }

        public static void SetFileDropList(StringCollection fileDropList)
        {
        }

        public static bool IsDataObject(System.Windows.IDataObject dataObject)
        {
            return false;
        }

        public static bool IsObjectOnClipboard(System.Windows.IDataObject dataObject)
        {
            return false;
        }

        public static bool IsValidTypeForFormat(Type type, string format)
        {
            return type != null && !string.IsNullOrEmpty(format);
        }
    }

    internal class DataStore<TOleServices> where TOleServices : IOleServices
    {
    }

    internal static class DragDropHelper<TOleServices, TDataFormat>
        where TOleServices : IOleServices
        where TDataFormat : IDataFormat<TDataFormat>
    {
    }

    internal sealed unsafe class Composition<TOleServices, TNrbfSerializer, TDataFormat> : IDataObjectInternal
        where TOleServices : IOleServices
        where TNrbfSerializer : INrbfSerializer
        where TDataFormat : IDataFormat<TDataFormat>
    {
        public IDataObjectInternal? ManagedDataObject { get; private set; }
        public bool SupportsTypedData => true;

        public object? GetData(string format, bool autoConvert)
        {
            return null;
        }

        public object? GetData(string format)
        {
            return null;
        }

        public object? GetData(Type format)
        {
            return null;
        }

        public bool GetDataPresent(string format, bool autoConvert)
        {
            return false;
        }

        public bool GetDataPresent(string format)
        {
            return false;
        }

        public bool GetDataPresent(Type format)
        {
            return false;
        }

        public string[] GetFormats(bool autoConvert)
        {
            return [];
        }

        public string[] GetFormats()
        {
            return [];
        }

        public void SetData(string format, bool autoConvert, object? data)
        {
        }

        public void SetData(string format, object? data)
        {
        }

        public void SetData(Type format, object? data)
        {
        }

        public void SetData(object? data)
        {
        }

        public bool TryGetData<T>([NotNullWhen(true)] [MaybeNullWhen(false)] out T data)
        {
            data = default;
            return false;
        }

        public bool TryGetData<T>(string format, [NotNullWhen(true)] [MaybeNullWhen(false)] out T data)
        {
            data = default;
            return false;
        }

        public bool TryGetData<T>(string format, bool autoConvert,
            [NotNullWhen(true)] [MaybeNullWhen(false)] out T data)
        {
            data = default;
            return false;
        }

        public bool TryGetData<T>(string format, Func<TypeName, Type?> resolver, bool autoConvert,
            [NotNullWhen(true)] [MaybeNullWhen(false)] out T data)
        {
            data = default;
            return false;
        }

        public static Composition<TOleServices, TNrbfSerializer, TDataFormat> Create()
        {
            return new Composition<TOleServices, TNrbfSerializer, TDataFormat>();
        }

        public static Composition<TOleServices, TNrbfSerializer, TDataFormat> Create<TData, TIface>()
        {
            return new Composition<TOleServices, TNrbfSerializer, TDataFormat>();
        }

        public static Composition<TOleServices, TNrbfSerializer, TDataFormat> Create<TData, TIface>(object data)
        {
            return new Composition<TOleServices, TNrbfSerializer, TDataFormat>();
        }

        public static Composition<TOleServices, TNrbfSerializer, TDataFormat> Create(object data)
        {
            return new Composition<TOleServices, TNrbfSerializer, TDataFormat>();
        }

        public static Composition<TOleServices, TNrbfSerializer, TDataFormat> Create(IDataObject* dataObject)
        {
            return new Composition<TOleServices, TNrbfSerializer, TDataFormat>();
        }

        public Composition<TOleServices, TNrbfSerializer, TDataFormat> WithManagedDataObject(
            IDataObjectInternal managedData)
        {
            ManagedDataObject = managedData;
            return this;
        }

        public HRESULT GetData(FORMATETC* pformatetcIn, STGMEDIUM* pmedium)
        {
            return HRESULT.E_NOTIMPL;
        }

        public HRESULT GetDataHere(FORMATETC* pformatetc, STGMEDIUM* pmedium)
        {
            return HRESULT.E_NOTIMPL;
        }

        public HRESULT QueryGetData(FORMATETC* pformatetc)
        {
            return HRESULT.E_NOTIMPL;
        }

        public HRESULT GetCanonicalFormatEtc(FORMATETC* pformatectIn, FORMATETC* pformatetcOut)
        {
            return HRESULT.E_NOTIMPL;
        }

        public HRESULT SetData(FORMATETC* pformatetc, STGMEDIUM* pmedium, BOOL fRelease)
        {
            return HRESULT.E_NOTIMPL;
        }

        public HRESULT EnumFormatEtc(uint dwDirection, IEnumFORMATETC** ppenumFormatEtc)
        {
            return HRESULT.E_NOTIMPL;
        }

        public HRESULT DAdvise(FORMATETC* pformatetc, uint advf, IAdviseSink* pAdvSink, uint* pdwConnection)
        {
            return HRESULT.E_NOTIMPL;
        }

        public HRESULT DUnadvise(uint dwConnection)
        {
            return HRESULT.E_NOTIMPL;
        }

        public HRESULT EnumDAdvise(IEnumSTATDATA** ppenumAdvise)
        {
            return HRESULT.E_NOTIMPL;
        }

        public int GetCanonicalFormatEtc(ref Runtime.InteropServices.ComTypes.FORMATETC pformatetcIn,
            out Runtime.InteropServices.ComTypes.FORMATETC pformatetcOut)
        {
            pformatetcOut = default;
            return 0;
        }

        public void GetData(ref Runtime.InteropServices.ComTypes.FORMATETC formatetc,
            out Runtime.InteropServices.ComTypes.STGMEDIUM medium)
        {
            medium = default;
        }

        public void GetDataHere(ref Runtime.InteropServices.ComTypes.FORMATETC formatetc,
            ref Runtime.InteropServices.ComTypes.STGMEDIUM medium)
        {
        }

        public int QueryGetData(ref Runtime.InteropServices.ComTypes.FORMATETC formatetc)
        {
            return 1;
        }

        public void SetData(ref Runtime.InteropServices.ComTypes.FORMATETC pFormatetcIn,
            ref Runtime.InteropServices.ComTypes.STGMEDIUM pmedium, bool fRelease)
        {
        }

        public Runtime.InteropServices.ComTypes.IEnumFORMATETC EnumFormatEtc(DATADIR direction)
        {
            return null!;
        }

        public int EnumFormatEtc(DATADIR direction, out Runtime.InteropServices.ComTypes.IEnumFORMATETC ppEnumFormatEtc)
        {
            ppEnumFormatEtc = null!;
            return 0;
        }

        public int DAdvise(ref Runtime.InteropServices.ComTypes.FORMATETC pFormatetc, ADVF advf,
            Runtime.InteropServices.ComTypes.IAdviseSink adviseSink, out int connection)
        {
            connection = 0;
            return 0;
        }

        public void DUnadvise(int connection)
        {
        }

        public int EnumDAdvise(out Runtime.InteropServices.ComTypes.IEnumSTATDATA ppEnumAdvise)
        {
            ppEnumAdvise = null!;
            return 0;
        }

        public void SetDataAsJson<T>(T data, string format)
        {
        }

        public void SetDataAsJson<T, TObject>(T data)
        {
        }

        public void SetDataAsJson<T, TObject>(T data, string format)
        {
        }
    }
}

#endif