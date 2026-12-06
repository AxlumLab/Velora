// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Rtf reader to convert the rtf content into Xaml content.
//

using System.Collections;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.Text;
// Color
// Registry for font substitutes
// Invariant


namespace System.Windows.Documents;

internal enum HAlign
{
    AlignLeft,
    AlignRight,
    AlignCenter,
    AlignJustify,
    AlignDefault
}

internal enum VAlign
{
    AlignTop,
    AlignCenter,
    AlignBottom
}

internal enum DirState
{
    DirDefault,
    DirLTR,
    DirRTL
}

internal enum FontSlot
{
    LOCH = 0,
    DBCH = 1,
    HICH = 2
}

internal enum ULState
{
    ULNone,
    ULNormal,
    ULDot,
    ULDash,
    ULDashDot,
    ULDashDotDot,
    ULDouble,
    ULHeavyWave,
    ULLongDash,
    ULThick,
    ULThickDot,
    ULThickDash,
    ULThickDashDot,
    ULThickDashDotDot,
    ULThickLongDash,
    ULDoubleWave,
    ULWord,
    ULWave
}

internal enum StrikeState
{
    StrikeNone,
    StrikeNormal,
    StrikeDouble
}

internal enum DocumentNodeType
{
    dnUnknown = 0,
    dnText,
    dnInline,
    dnLineBreak,
    dnHyperlink,
    dnParagraph,
    dnInlineUIContainer,
    dnBlockUIContainer,
    dnImage,
    dnList,
    dnListItem,
    dnTable,
    dnTableBody,
    dnRow,
    dnCell,
    dnSection,
    dnFigure,
    dnFloater,
    dnFieldBegin,
    dnFieldEnd,
    dnShape,
    dnListText
}

internal enum MarkerStyle
{
    MarkerNone = -1,
    MarkerArabic = 0,
    MarkerUpperRoman = 1,
    MarkerLowerRoman = 2,
    MarkerUpperAlpha = 3,
    MarkerLowerAlpha = 4,
    MarkerOrdinal = 5,
    MarkerCardinal = 6,
    MarkerBullet = 23,
    MarkerHidden = 255 // pseudo-value for no list text
}

internal static class Converters
{
    internal static double HalfPointToPositivePx(double halfPoint)
    {
        // Twip is 1/10 of half-point
        // So convert it to Twip by multiplying halftPoint with 10
        return TwipToPositivePx(halfPoint * 10);
    }

    internal static double TwipToPx(double twip)
    {
        return twip / 1440f * 96f;
    }

    internal static double TwipToPositivePx(double twip)
    {
        var px = twip / 1440f * 96f;
        if (px < 0) px = 0;
        return px;
    }

    internal static double TwipToPositiveVisiblePx(double twip)
    {
        var px = twip / 1440f * 96f;
        if (px < 0) px = 0;
        if (twip > 0.0 && px < 1.0) px = 1.0;
        return px;
    }

    internal static string TwipToPxString(double twip)
    {
        var px = TwipToPx(twip);
        return px.ToString("f2", CultureInfo.InvariantCulture);
    }

    internal static string TwipToPositivePxString(double twip)
    {
        var px = TwipToPositivePx(twip);
        return px.ToString("f2", CultureInfo.InvariantCulture);
    }

    internal static string TwipToPositiveVisiblePxString(double twip)
    {
        var px = TwipToPositiveVisiblePx(twip);
        return px.ToString("f2", CultureInfo.InvariantCulture);
    }

    internal static double PxToPt(double px)
    {
        return px / 96 * 72f;
    }

    internal static long PxToTwipRounded(double px)
    {
        var twip = px / 96f * 1440f;
        if (twip < 0) return (long)(twip - 0.5);

        return (long)(twip + 0.5);
    }

    internal static long PxToHalfPointRounded(double px)
    {
        // Twip is 1/10 of half-point
        var twip = px / 96f * 1440f;
        var halfPoint = twip / 10;
        if (halfPoint < 0) return (long)(halfPoint - 0.5);

        return (long)(halfPoint + 0.5);
    }

    internal static bool StringToDouble(ReadOnlySpan<char> s, ref double d)
    {
        var ret = true;

        d = 0.0;
        try
        {
            d = double.Parse(s, CultureInfo.InvariantCulture);
        }
        catch (OverflowException)
        {
            ret = false;
        }
        catch (FormatException)
        {
            ret = false;
        }

        return ret;
    }

    internal static bool StringToInt(ReadOnlySpan<char> s, ref int i)
    {
        var ret = true;

        i = 0;
        try
        {
            i = int.Parse(s, CultureInfo.InvariantCulture);
        }
        catch (OverflowException)
        {
            ret = false;
        }
        catch (FormatException)
        {
            ret = false;
        }

        return ret;
    }

    internal static string StringToXMLAttribute(string s)
    {
        if (!s.Contains('"')) return s;

        return s.Replace("\"", "&quot;");
    }

    internal static bool HexStringToInt(ReadOnlySpan<char> s, ref int i)
    {
        var ret = true;

        i = 0;
        try
        {
            i = int.Parse(s, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
        }
        catch (OverflowException)
        {
            ret = false;
        }
        catch (FormatException)
        {
            ret = false;
        }

        return ret;
    }

    internal static string MarkerStyleToString(MarkerStyle ms)
    {
        return ms switch
        {
            MarkerStyle.MarkerArabic => "Decimal",
            MarkerStyle.MarkerUpperRoman => "UpperRoman",
            MarkerStyle.MarkerLowerRoman => "LowerRoman",
            MarkerStyle.MarkerUpperAlpha => "UpperLatin",
            MarkerStyle.MarkerLowerAlpha => "LowerLatin",
            MarkerStyle.MarkerOrdinal => "Decimal", // Note no XAML support
            MarkerStyle.MarkerCardinal => "Decimal", // Note no XAML support
            MarkerStyle.MarkerHidden => "None",
            MarkerStyle.MarkerBullet => "Disc",
            _ => "Decimal"
        };
    }

    internal static string MarkerStyleToOldRTFString(MarkerStyle ms)
    {
        return ms switch
        {
            MarkerStyle.MarkerBullet => "\\pnlvlblt", // return "\\pnbidia";
            // return "\\pnbidib";
            MarkerStyle.MarkerCardinal => "\\pnlvlbody\\pncard",
            MarkerStyle.MarkerUpperAlpha => "\\pnlvlbody\\pnucltr",
            MarkerStyle.MarkerUpperRoman => "\\pnlvlbody\\pnucrm",
            MarkerStyle.MarkerLowerAlpha => "\\pnlvlbody\\pnlcltr",
            MarkerStyle.MarkerLowerRoman => "\\pnlvlbody\\pnlcrm",
            MarkerStyle.MarkerOrdinal => "\\pnlvlbody\\pnord", //return "\\pnlvlbody\\pnordt";
            _ => "\\pnlvlbody\\pndec" // return "\\pndec";
        };
    }

    // Convert FG, BG and shading to produce color to fill with.
    // Shading is in 100'ths of a percent (ie, 10000 is 100%)
    // A value of zero for shading means use all CB.
    // A value of 10000 for shading means use all CF.
    // Intermediate values mean some combination of
    internal static bool ColorToUse(ConverterState converterState, long cb, long cf, long shade, ref Color c)
    {
        var entryCB = cb >= 0 ? converterState.ColorTable.EntryAt((int)cb) : null;
        var entryCF = cf >= 0 ? converterState.ColorTable.EntryAt((int)cf) : null;

        // No shading
        if (shade < 0)
        {
            if (entryCB == null) return false;

            c = entryCB.Color;
            return true;
        }

        // Shading

        var cCB = entryCB != null ? entryCB.Color : Color.FromArgb(0xFF, 0, 0, 0);
        var cCF = entryCF != null ? entryCF.Color : Color.FromArgb(0xFF, 255, 255, 255);

        // No color specifies means shading is treated as a grey intensity.
        if (entryCF == null && entryCB == null)
        {
            c = Color.FromArgb(0xff,
                (byte)(255 - 255 * shade / 10000),
                (byte)(255 - 255 * shade / 10000),
                (byte)(255 - 255 * shade / 10000));
            return true;
        }

        // Only CF means CF fades as shading goes from 10,000 to 0

        if (entryCB == null)
        {
            c = Color.FromArgb(0xff,
                (byte)(cCF.R + (255 - cCF.R) * (10000 - shade) / 10000),
                (byte)(cCF.G + (255 - cCF.G) * (10000 - shade) / 10000),
                (byte)(cCF.B + (255 - cCF.B) * (10000 - shade) / 10000));
            return true;
        }

        // Only CB means CB gets larger impact (from black ) as shading goes from 10000 to 0

        if (entryCF == null)
        {
            c = Color.FromArgb(0xff,
                (byte)(cCB.R - cCB.R * shade / 10000),
                (byte)(cCB.G - cCB.G * shade / 10000),
                (byte)(cCB.B - cCB.B * shade / 10000));
            return true;
        }

        // Both - need to mix colors

        c = Color.FromArgb(0xff,
            (byte)(cCB.R * (10000 - shade) / 10000 +
                   cCF.R * shade / 10000),
            (byte)(cCB.G * (10000 - shade) / 10000 +
                   cCF.G * shade / 10000),
            (byte)(cCB.B * (10000 - shade) / 10000 +
                   cCF.B * shade / 10000));
        return true;
    }

    internal static string AlignmentToString(HAlign a, DirState ds)
    {
        return a switch
        {
            HAlign.AlignLeft => ds != DirState.DirRTL ? "Left" : "Right",
            HAlign.AlignRight => ds != DirState.DirRTL ? "Right" : "Left",
            HAlign.AlignCenter => "Center",
            HAlign.AlignJustify => "Justify",
            _ => ""
        };
    }

    internal static string MarkerCountToString(MarkerStyle ms, long nCount)
    {
        StringBuilder sb = new();

        if (nCount < 0) nCount = 0;

        switch (ms)
        {
            case MarkerStyle.MarkerUpperRoman:
            case MarkerStyle.MarkerLowerRoman:
            {
                return MarkerRomanCountToString(sb, ms, nCount);
            }

            case MarkerStyle.MarkerLowerAlpha:
            case MarkerStyle.MarkerUpperAlpha:
            {
                return MarkerAlphaCountToString(sb, ms, nCount);
            }

            case MarkerStyle.MarkerArabic:
            case MarkerStyle.MarkerOrdinal:
            case MarkerStyle.MarkerCardinal:
                return nCount.ToString(CultureInfo.InvariantCulture);

            case MarkerStyle.MarkerHidden:
            case MarkerStyle.MarkerNone:
                return "";

            case MarkerStyle.MarkerBullet:
            default:
                return "\\'B7";
        }
    }

    private static string MarkerRomanCountToString(StringBuilder sb, MarkerStyle ms, long nCount)
    {
        while (nCount >= 1000)
        {
            sb.Append('M');
            nCount -= 1000;
        }

        // 100's
        switch (nCount / 100)
        {
            case 9:
                sb.Append("CM"); break;
            case 8:
                sb.Append("DCCC"); break;
            case 7:
                sb.Append("DCC"); break;
            case 6:
                sb.Append("DC"); break;
            case 5:
                sb.Append('D'); break;
            case 4:
                sb.Append("CD"); break;
            case 3:
                sb.Append("CCC"); break;
            case 2:
                sb.Append("CC"); break;
            case 1:
                sb.Append('C'); break;
            case 0:
                break;
        }

        nCount %= 100;

        // 10's
        switch (nCount / 10)
        {
            case 9:
                sb.Append("XC"); break;
            case 8:
                sb.Append("LXXX"); break;
            case 7:
                sb.Append("LXX"); break;
            case 6:
                sb.Append("LX"); break;
            case 5:
                sb.Append('L'); break;
            case 4:
                sb.Append("XL"); break;
            case 3:
                sb.Append("XXX"); break;
            case 2:
                sb.Append("XX"); break;
            case 1:
                sb.Append('X'); break;
            case 0:
                break;
        }

        nCount %= 10;

        // 1's
        switch (nCount)
        {
            case 9:
                sb.Append("IX"); break;
            case 8:
                sb.Append("VIII"); break;
            case 7:
                sb.Append("VII"); break;
            case 6:
                sb.Append("VI"); break;
            case 5:
                sb.Append('V'); break;
            case 4:
                sb.Append("IV"); break;
            case 3:
                sb.Append("III"); break;
            case 2:
                sb.Append("II"); break;
            case 1:
                sb.Append('I'); break;
            case 0:
                break;
        }

        if (ms == MarkerStyle.MarkerUpperRoman) return sb.ToString();

        return sb.ToString().ToLower(CultureInfo.InvariantCulture);
    }

    private static string MarkerAlphaCountToString(StringBuilder sb, MarkerStyle ms, long nCount)
    {
        var toThe1 = 26;
        var toThe2 = 676;
        var toThe3 = 17576;
        var toThe4 = 456976;

        int temp;

        temp = 0;
        while (nCount > toThe4 + toThe3 + toThe2 + toThe1)
        {
            temp++;
            nCount -= toThe4;
        }

        if (temp > 0)
        {
            if (temp > 26) temp = 26;
            sb.Append((char)('A' + (temp - 1)));
        }

        temp = 0;
        while (nCount > toThe3 + toThe2 + toThe1)
        {
            temp++;
            nCount -= toThe3;
        }

        if (temp > 0) sb.Append((char)('A' + (temp - 1)));

        temp = 0;
        while (nCount > toThe2 + toThe1)
        {
            temp++;
            nCount -= toThe2;
        }

        if (temp > 0) sb.Append((char)('A' + (temp - 1)));

        temp = 0;
        while (nCount > toThe1)
        {
            temp++;
            nCount -= toThe1;
        }

        if (temp > 0) sb.Append((char)('A' + (temp - 1)));

        sb.Append((char)('A' + (nCount - 1)));

        if (ms == MarkerStyle.MarkerUpperAlpha) return sb.ToString();

        return sb.ToString().ToLower(CultureInfo.InvariantCulture);
    }

    // Convert byte to the hex data(0x3a ==> 0x33 and 0x61)
    internal static void ByteToHex(byte byteData, out byte firstHexByte, out byte secondHexByte)
    {
        firstHexByte = (byte)((byteData >> 4) & 0x0f);
        secondHexByte = (byte)(byteData & 0x0f);

        // First hex digit
        if (firstHexByte is >= 0x00 and <= 0x09)
            firstHexByte += 0x30;
        else if (firstHexByte is >= 0xa and <= 0xf) firstHexByte += 'a' - 0xa;

        // Second hex digit
        if (secondHexByte is >= 0x00 and <= 0x09)
            secondHexByte += 0x30;
        else if (secondHexByte is >= 0xa and <= 0xf) secondHexByte += 'a' - 0xa;
    }
}

internal static class Validators
{
    internal static bool IsValidFontSize(long fs)
    {
        return fs is >= 0 and <= 0x7FFF;
    }

    internal static bool IsValidWidthType(long wt)
    {
        return wt is >= 0 and <= 3;
    }

    internal static long MakeValidShading(long s)
    {
        if (s > 10000) s = 10000;
        return s;
    }

    internal static long MakeValidBorderWidth(long w)
    {
        // Word's UI only supports values from 0 to 120.  But it will actually render larger
        // values, so let's maintain them through the converter (but still have some kind of limit).
        if (w < 0) w = 0;
        if (w > 1440) w = 1440;
        return w;
    }
}

internal class FormatState
{
    private const int MAX_LIST_DEPTH = 32;
    private const int MAX_TABLE_DEPTH = 32;

    private static FormatState _fsEmptyState;


    private long _ilvl; // 0-based List level

    // Image property fields
    private long _itap; // Table level
    private long _nParaShading; // Paragraph shading in 100's of a percent
    private ParaBorder _pb;

    private RowFormat _rowFormat;

    // Para style flags and values

    private int _stateSkip;


    internal FormatState()
    {
        // Other settings
        RtfDestination = RtfDestination.DestNormal;
        _stateSkip = 1;

        // Font settings
        SetCharDefaults();

        // Para settings
        SetParaDefaults();

        // Row settings
        SetRowDefaults();
    }

    internal FormatState(FormatState formatState)
    {
        // Font settings
        Bold = formatState.Bold;
        Italic = formatState.Italic;
        Engrave = formatState.Engrave;
        Shadow = formatState.Shadow;
        SCaps = formatState.SCaps;
        Outline = formatState.Outline;
        Super = formatState.Super;
        Sub = formatState.Sub;
        SuperOffset = formatState.SuperOffset;
        FontSize = formatState.FontSize;
        Font = formatState.Font;
        CodePage = formatState.CodePage;
        CF = formatState.CF;
        CB = formatState.CB;
        DirChar = formatState.DirChar;
        UL = formatState.UL;
        Strike = formatState.Strike;
        Expand = formatState.Expand;
        Lang = formatState.Lang;
        LangFE = formatState.LangFE;
        LangCur = formatState.LangCur;
        FontSlot = formatState.FontSlot;

        // Para settings
        SB = formatState.SB;
        SA = formatState.SA;
        FI = formatState.FI;
        RI = formatState.RI;
        LI = formatState.LI;
        SL = formatState.SL;
        SLMult = formatState.SLMult;
        HAlign = formatState.HAlign;
        ILVL = formatState.ILVL;
        ITAP = formatState.ITAP;
        ILS = formatState.ILS;
        DirPara = formatState.DirPara;
        CFPara = formatState.CFPara;
        CBPara = formatState.CBPara;
        ParaShading = formatState.ParaShading;
        Marker = formatState.Marker;
        IsContinue = formatState.IsContinue;
        StartIndex = formatState.StartIndex;
        StartIndexDefault = formatState.StartIndexDefault;
        IsInTable = formatState.IsInTable;
        _pb = formatState.HasParaBorder ? new ParaBorder(formatState.ParaBorder) : null;

        // Row settings
        // For performance reasons, we don't make a full copy of the Row format information.  The implication
        // of this is that changes to row format data will propagate back up from nested scopes, which is not
        // according to the strict semantics.  But in practice, all new rows are explicitly cleared with the
        // \trowd keyword, which clears this, so this should be fine.
        RowFormat = formatState._rowFormat;

        // Other
        RtfDestination = formatState.RtfDestination;
        IsHidden = formatState.IsHidden;

        _stateSkip = formatState.UnicodeSkip;
    }

    internal static FormatState EmptyFormatState
    {
        get
        {
            _fsEmptyState ??= new FormatState
            {
                FontSize = -1
            };

            return _fsEmptyState;
        }
    }


    // Random Stacked Properties
    internal RtfDestination RtfDestination { get; set; }

    internal bool IsHidden { get; set; }

    internal bool IsContentDestination =>
        RtfDestination is RtfDestination.DestNormal
            or RtfDestination.DestFieldResult
            or RtfDestination.DestShapeResult
            or RtfDestination.DestShape
            or RtfDestination.DestListText;

    // Character Style
    internal bool Bold { get; set; }

    internal bool Italic { get; set; }

    internal bool Engrave { get; set; }

    internal bool Shadow { get; set; }

    internal bool SCaps { get; set; }

    internal bool Outline { get; set; }

    internal bool Sub { get; set; }

    internal bool Super { get; set; }

    internal long SuperOffset { get; set; }

    internal long FontSize { get; set; }

    internal long Font { get; set; }

    internal int CodePage { get; set; }

    internal long CF { get; set; }

    internal long CB { get; set; }

    internal DirState DirChar { get; set; }

    internal ULState UL { get; set; }

    internal StrikeState Strike { get; set; }

    internal long Expand { get; set; }

    internal long Lang { get; set; }

    internal long LangFE { get; set; }

    internal long LangCur { get; set; }

    internal FontSlot FontSlot { get; set; }

    // Paragraph Style
    internal long SB { get; set; }

    internal long SA { get; set; }

    internal long FI { get; set; }

    internal long RI { get; set; }

    internal long LI { get; set; }

    internal HAlign HAlign { get; set; }

    internal long ILVL
    {
        get => _ilvl;
        set
        {
            if (value is >= 0 and <= MAX_LIST_DEPTH) _ilvl = value;
        }
    }

    internal long PNLVL { get; set; }

    internal long ITAP
    {
        get => _itap;
        set
        {
            if (value is >= 0 and <= MAX_TABLE_DEPTH) _itap = value;
        }
    }

    internal long ILS { get; set; }

    internal DirState DirPara { get; set; }

    internal long CFPara { get; set; }

    internal long CBPara { get; set; }

    internal long ParaShading
    {
        get => _nParaShading;
        set => _nParaShading = Validators.MakeValidShading(value);
    }

    internal MarkerStyle Marker { get; set; }

    internal bool IsContinue { get; set; }

    internal long StartIndex { get; set; }

    internal long StartIndexDefault { get; set; }

    internal long SL { get; set; }

    internal bool SLMult { get; set; }

    internal bool IsInTable { get; set; }

    internal long TableLevel
    {
        get
        {
            if (IsInTable || _itap > 0) return _itap > 0 ? _itap : 1;

            return 0;
        }
    }

    internal long ListLevel
    {
        get
        {
            if (ILS >= 0 || _ilvl > 0) return _ilvl > 0 ? _ilvl + 1 : 1;

            if (PNLVL > 0) return PNLVL;

            if (Marker != MarkerStyle.MarkerNone) return 1;

            return 0;
        }
    }

    internal int UnicodeSkip
    {
        get => _stateSkip;
        set
        {
            if (value is >= 0 and < 0xffff) _stateSkip = value;
        }
    }

    internal RowFormat RowFormat
    {
        get
        {
            // Allocate on access.
            _rowFormat ??= new RowFormat();

            return _rowFormat;
        }
        set => _rowFormat = value;
    }

    internal bool HasRowFormat => _rowFormat != null;

    internal ParaBorder ParaBorder
    {
        get
        {
            _pb ??= new ParaBorder();
            return _pb;
        }
    }

    internal bool HasParaBorder => _pb != null && !_pb.IsNone;

    // Image type property
    internal RtfImageFormat ImageFormat { get; set; }

    // Image source name property
    internal string ImageSource { get; set; }

    // Image width property
    internal double ImageWidth { get; set; }

    // Image height property
    internal double ImageHeight { get; set; }

    internal double ImageBaselineOffset { get; set; }

    internal bool IncludeImageBaselineOffset { get; set; }

    // Image width property
    internal double ImageScaleWidth { get; set; }

    // Image height property
    internal double ImageScaleHeight { get; set; }

    // IsImageDataBinary: The default is false that is hex data for image
    internal bool IsImageDataBinary { get; set; }

    // Image stretch property to apply scale factor
    internal string ImageStretch { get; set; }

    // Image stretch direction property to apply scale factor
    internal string ImageStretchDirection { get; set; }


    internal void SetCharDefaults()
    {
        Bold = false;
        Italic = false;
        Engrave = false;
        Shadow = false;
        SCaps = false;
        Outline = false;
        Sub = false;
        Super = false;
        SuperOffset = 0;
        FontSize = 24; // Default for RTF
        Font = -1;
        CodePage = -1;
        CF = -1;
        CB = -1;
        DirChar = DirState.DirLTR;
        UL = ULState.ULNone;
        Strike = StrikeState.StrikeNone;
        Expand = 0;
        IsHidden = false;
        Lang = -1;
        LangFE = -1;
        LangCur = -1;
        FontSlot = FontSlot.LOCH;
    }

    internal void SetParaDefaults()
    {
        SB = 0;
        SA = 0;
        FI = 0;
        RI = 0;
        LI = 0;
        HAlign = HAlign.AlignDefault;
        _ilvl = 0;
        PNLVL = 0;
        _itap = 0;
        ILS = -1;
        DirPara = DirState.DirLTR;
        CBPara = -1;
        _nParaShading = -1;
        CFPara = -1;
        Marker = MarkerStyle.MarkerNone;
        IsContinue = false;
        StartIndex = -1;
        StartIndexDefault = -1;
        SL = 0;
        SLMult = false;
        _pb = null;

        IsInTable = false;
    }

    internal void SetRowDefaults()
    {
        // Just toss old info
        RowFormat = null;
    }

    internal bool IsEqual(FormatState formatState)
    {
        return
            // Font Settings
            Bold == formatState.Bold
            && Italic == formatState.Italic
            && Engrave == formatState.Engrave
            && Shadow == formatState.Shadow
            && SCaps == formatState.SCaps
            && Outline == formatState.Outline
            && Super == formatState.Super
            && Sub == formatState.Sub
            && SuperOffset == formatState.SuperOffset
            && FontSize == formatState.FontSize
            && Font == formatState.Font
            && CodePage == formatState.CodePage
            && CF == formatState.CF
            && CB == formatState.CB
            && DirChar == formatState.DirChar
            && UL == formatState.UL
            && Strike == formatState.Strike
            && Expand == formatState.Expand
            && Lang == formatState.Lang
            && LangFE == formatState.LangFE
            && LangCur == formatState.LangCur
            && FontSlot == formatState.FontSlot

            // Para settings
            && SB == formatState.SB
            && SA == formatState.SA
            && FI == formatState.FI
            && RI == formatState.RI
            && LI == formatState.LI
            && HAlign == formatState.HAlign
            && ILVL == formatState.ILVL
            && ITAP == formatState.ITAP
            && ILS == formatState.ILS
            && DirPara == formatState.DirPara
            && CFPara == formatState.CFPara
            && CBPara == formatState.CBPara
            && ParaShading == formatState.ParaShading
            && Marker == formatState.Marker
            && IsContinue == formatState.IsContinue
            && StartIndex == formatState.StartIndex
            && StartIndexDefault == formatState.StartIndexDefault
            && SL == formatState.SL
            && SLMult == formatState.SLMult
            && IsInTable == formatState.IsInTable

            // Don't include para borders in this test

            // Row Settings
            // Don't include row settings in this test.

            // Other
            && RtfDestination == formatState.RtfDestination
            && IsHidden == formatState.IsHidden
            && UnicodeSkip == formatState.UnicodeSkip;
    }

    internal string GetBorderAttributeString(ConverterState converterState)
    {
        if (HasParaBorder) return ParaBorder.GetBorderAttributeString(converterState);

        return string.Empty;
    }
}

internal enum BorderType
{
    BorderNone,
    BorderSingle,

    BorderDouble
    // ... lots more
}

internal class BorderFormat
{
    private static BorderFormat _emptyBorderFormat;


    private long _width;

    internal BorderFormat()
    {
        SetDefaults();
    }

    internal BorderFormat(BorderFormat cb)
    {
        CF = cb.CF;
        Width = cb.Width;
        Type = cb.Type;
    }


    internal long CF { get; set; }

    internal long Width
    {
        get => _width;
        set => _width = Validators.MakeValidBorderWidth(value);
    }

    internal long EffectiveWidth
    {
        get
        {
            return Type switch
            {
                BorderType.BorderNone => 0,
                BorderType.BorderDouble => Width * 2,
                _ => Width
            };
        }
    }

    internal BorderType Type { get; set; }

    internal bool IsNone => EffectiveWidth <= 0 || Type == BorderType.BorderNone;

    internal string RTFEncoding =>
        IsNone ? "\\brdrnone" :
        CF < 0 ? string.Create(CultureInfo.InvariantCulture, stackalloc char[128], $"\\brdrs\\brdrw{EffectiveWidth}") :
        string.Create(CultureInfo.InvariantCulture, stackalloc char[128],
            $"\\brdrs\\brdrw{EffectiveWidth}\\brdrcf{CF}");

    internal static BorderFormat EmptyBorderFormat
    {
        get
        {
            _emptyBorderFormat ??= new BorderFormat();
            return _emptyBorderFormat;
        }
    }


    internal void SetDefaults()
    {
        CF = -1;
        _width = 0;
        Type = BorderType.BorderNone;
    }
}

internal class ParaBorder
{
    internal ParaBorder()
    {
        BorderLeft = new BorderFormat();
        BorderTop = new BorderFormat();
        BorderRight = new BorderFormat();
        BorderBottom = new BorderFormat();
        BorderAll = new BorderFormat();
        Spacing = 0;
    }

    internal ParaBorder(ParaBorder pb)
    {
        BorderLeft = new BorderFormat(pb.BorderLeft);
        BorderTop = new BorderFormat(pb.BorderTop);
        BorderRight = new BorderFormat(pb.BorderRight);
        BorderBottom = new BorderFormat(pb.BorderBottom);
        BorderAll = new BorderFormat(pb.BorderAll);
        Spacing = pb.Spacing;
    }


    internal BorderFormat BorderLeft { get; set; }

    internal BorderFormat BorderTop { get; set; }

    internal BorderFormat BorderRight { get; set; }

    internal BorderFormat BorderBottom { get; set; }

    internal BorderFormat BorderAll { get; set; }

    internal long Spacing { get; set; }

    internal long CF
    {
        get => BorderLeft.CF;
        set
        {
            BorderLeft.CF = value;
            BorderTop.CF = value;
            BorderRight.CF = value;
            BorderBottom.CF = value;
            BorderAll.CF = value;
        }
    }

    internal bool IsNone =>
        BorderLeft.IsNone && BorderTop.IsNone
                          && BorderRight.IsNone && BorderBottom.IsNone
                          && BorderAll.IsNone;

    internal string RTFEncoding
    {
        get
        {
            if (IsNone) return "\\brdrnil";

            StringBuilder sb = new();

            sb.Append("\\brdrl");
            sb.Append(BorderLeft.RTFEncoding);
            if (BorderLeft.CF >= 0)
            {
                sb.Append("\\brdrcf");
                sb.Append(BorderLeft.CF.ToString(CultureInfo.InvariantCulture));
            }

            sb.Append("\\brdrt");
            sb.Append(BorderTop.RTFEncoding);
            if (BorderTop.CF >= 0)
            {
                sb.Append("\\brdrcf");
                sb.Append(BorderTop.CF.ToString(CultureInfo.InvariantCulture));
            }

            sb.Append("\\brdrr");
            sb.Append(BorderRight.RTFEncoding);
            if (BorderRight.CF >= 0)
            {
                sb.Append("\\brdrcf");
                sb.Append(BorderRight.CF.ToString(CultureInfo.InvariantCulture));
            }

            sb.Append("\\brdrb");
            sb.Append(BorderBottom.RTFEncoding);
            if (BorderBottom.CF >= 0)
            {
                sb.Append("\\brdrcf");
                sb.Append(BorderBottom.CF.ToString(CultureInfo.InvariantCulture));
            }

            sb.Append("\\brsp");
            sb.Append(Spacing.ToString(CultureInfo.InvariantCulture));

            return sb.ToString();
        }
    }

    internal string GetBorderAttributeString(ConverterState converterState)
    {
        if (IsNone) return string.Empty;

        // Build the border attribute string based on border values
        StringBuilder sb = new();

        // Left,Top,Right,Bottom
        sb.Append(" BorderThickness=\"");
        if (!BorderAll.IsNone)
        {
            sb.Append(Converters.TwipToPositiveVisiblePxString(BorderAll.EffectiveWidth));
        }
        else
        {
            sb.Append(Converters.TwipToPositiveVisiblePxString(BorderLeft.EffectiveWidth));
            sb.Append(',');
            sb.Append(Converters.TwipToPositiveVisiblePxString(BorderTop.EffectiveWidth));
            sb.Append(',');
            sb.Append(Converters.TwipToPositiveVisiblePxString(BorderRight.EffectiveWidth));
            sb.Append(',');
            sb.Append(Converters.TwipToPositiveVisiblePxString(BorderBottom.EffectiveWidth));
        }

        sb.Append('"');

        ColorTableEntry entry = null;
        if (CF >= 0) entry = converterState.ColorTable.EntryAt((int)CF);

        if (entry != null)
        {
            sb.Append(" BorderBrush=\"");
            sb.Append(entry.Color.ToString());
            sb.Append('"');
        }
        else
        {
            sb.Append(" BorderBrush=\"#FF000000\"");
        }

        if (Spacing != 0)
        {
            sb.Append(" Padding=\"");
            sb.Append(Converters.TwipToPositivePxString(Spacing));
            sb.Append('"');
        }

        return sb.ToString();
    }
}

internal enum WidthType
{
    WidthIgnore = 0,
    WidthAuto = 1,
    WidthPercent = 2, // Actually 50ths
    WidthTwips = 3
}

internal class CellWidth
{
    internal CellWidth()
    {
        Type = WidthType.WidthAuto;
        Value = 0;
    }

    internal CellWidth(CellWidth cw)
    {
        Type = cw.Type;
        Value = cw.Value;
    }

    internal WidthType Type { get; set; }

    internal long Value { get; set; }

    internal void SetDefaults()
    {
        Type = WidthType.WidthAuto;
        Value = 0;
    }
}

internal class CellFormat
{
    private long _nCellX;
    private long _nShading;
    private VAlign _valign;

    internal CellFormat()
    {
        BorderLeft = new BorderFormat();
        BorderRight = new BorderFormat();
        BorderBottom = new BorderFormat();
        BorderTop = new BorderFormat();

        Width = new CellWidth();

        SetDefaults();

        IsPending = true;
    }

    internal CellFormat(CellFormat cf)
    {
        CellX = cf.CellX;
        IsCellXSet = cf.IsCellXSet;
        Width = new CellWidth(cf.Width);
        CB = cf.CB;
        CF = cf.CF;
        Shading = cf.Shading;
        PaddingTop = cf.PaddingTop;
        PaddingBottom = cf.PaddingBottom;
        PaddingRight = cf.PaddingRight;
        PaddingLeft = cf.PaddingLeft;
        BorderLeft = new BorderFormat(cf.BorderLeft);
        BorderRight = new BorderFormat(cf.BorderRight);
        BorderBottom = new BorderFormat(cf.BorderBottom);
        BorderTop = new BorderFormat(cf.BorderTop);
        SpacingTop = cf.SpacingTop;
        SpacingBottom = cf.SpacingBottom;
        SpacingRight = cf.SpacingRight;
        SpacingLeft = cf.SpacingLeft;
        VAlign = VAlign.AlignTop;
        IsPending = true;
        IsHMerge = cf.IsHMerge;
        IsHMergeFirst = cf.IsHMergeFirst;
        IsVMerge = cf.IsVMerge;
        IsVMergeFirst = cf.IsVMergeFirst;
    }


    internal long CB { get; set; }

    internal long CF { get; set; }

    internal long Shading
    {
        get => _nShading;
        set => _nShading = Validators.MakeValidShading(value);
    }

    internal long PaddingLeft { get; set; }

    internal long PaddingRight { get; set; }

    internal long PaddingTop { get; set; }

    internal long PaddingBottom { get; set; }

    internal BorderFormat BorderTop { get; set; }

    internal BorderFormat BorderBottom { get; set; }

    internal BorderFormat BorderLeft { get; set; }

    internal BorderFormat BorderRight { get; set; }

    internal CellWidth Width { get; set; }

    internal long CellX
    {
        get => _nCellX;
        set
        {
            _nCellX = value;
            IsCellXSet = true;
        }
    }

    internal bool IsCellXSet { get; set; }

    internal VAlign VAlign
    {
        set => _valign = value;
    }

    internal long SpacingTop { get; set; }

    internal long SpacingLeft { get; set; }

    internal long SpacingBottom { get; set; }

    internal long SpacingRight { get; set; }

    internal bool IsPending { get; set; }

    internal bool IsHMerge { get; set; }

    internal bool IsHMergeFirst { get; set; }

    internal bool IsVMerge { get; set; }

    internal bool IsVMergeFirst { get; set; }

    internal bool HasBorder =>
        BorderLeft.EffectiveWidth > 0
        || BorderRight.EffectiveWidth > 0
        || BorderTop.EffectiveWidth > 0
        || BorderBottom.EffectiveWidth > 0;

    internal string RTFEncodingForWidth
    {
        get
        {
            StringBuilder sb = new();

            sb.Append("\\clftsWidth");
            var t = (int)Width.Type;
            sb.Append(t.ToString(CultureInfo.InvariantCulture));
            sb.Append("\\clwWidth");
            sb.Append(Width.Value.ToString(CultureInfo.InvariantCulture));
            sb.Append("\\cellx");
            sb.Append(CellX.ToString(CultureInfo.InvariantCulture));

            return sb.ToString();
        }
    }


    internal void SetDefaults()
    {
        CellX = -1;
        IsCellXSet = false;
        Width.SetDefaults();
        CB = -1;
        CF = -1;
        Shading = -1;
        PaddingTop = 0;
        PaddingBottom = 0;
        PaddingRight = 0;
        PaddingLeft = 0;
        BorderLeft.SetDefaults();
        BorderRight.SetDefaults();
        BorderBottom.SetDefaults();
        BorderTop.SetDefaults();
        SpacingTop = 0;
        SpacingBottom = 0;
        SpacingRight = 0;
        SpacingLeft = 0;
        VAlign = VAlign.AlignTop;
        IsHMerge = false;
        IsHMergeFirst = false;
        IsVMerge = false;
        IsVMergeFirst = false;
    }

    internal string GetBorderAttributeString(ConverterState converterState)
    {
        Debug.Assert(HasBorder);

        // Build the border attribute string based on border values
        StringBuilder sb = new();

        // Left,Top,Right,Bottom
        sb.Append(" BorderThickness=\"");
        sb.Append(Converters.TwipToPositiveVisiblePxString(BorderLeft.EffectiveWidth));
        sb.Append(',');
        sb.Append(Converters.TwipToPositiveVisiblePxString(BorderTop.EffectiveWidth));
        sb.Append(',');
        sb.Append(Converters.TwipToPositiveVisiblePxString(BorderRight.EffectiveWidth));
        sb.Append(',');
        sb.Append(Converters.TwipToPositiveVisiblePxString(BorderBottom.EffectiveWidth));
        sb.Append('"');

        // Only grab one color
        ColorTableEntry entry = null;
        if (BorderLeft.CF >= 0) entry = converterState.ColorTable.EntryAt((int)BorderLeft.CF);

        if (entry != null)
        {
            sb.Append(" BorderBrush=\"");
            sb.Append(entry.Color.ToString(CultureInfo.InvariantCulture));
            sb.Append('"');
        }
        else
        {
            sb.Append(" BorderBrush=\"#FF000000\"");
        }

        return sb.ToString();
    }

    internal string GetPaddingAttributeString()
    {
        // Build the padding attribute string based on padding values
        return
            $" Padding=\"{Converters.TwipToPositivePxString(PaddingLeft)},{Converters.TwipToPositivePxString(PaddingTop)},{Converters.TwipToPositivePxString(PaddingRight)},{Converters.TwipToPositivePxString(PaddingBottom)}\"";
    }
}

internal class RowFormat
{
    private readonly ArrayList _cellFormats;


    internal RowFormat()
    {
        RowCellFormat = new CellFormat();
        WidthA = new CellWidth();
        WidthB = new CellWidth();
        WidthRow = new CellWidth();
        _cellFormats = new ArrayList();
        Dir = DirState.DirLTR;
        Trgaph = -1;
        Trleft = 0;
    }

    internal RowFormat(RowFormat ri)
    {
        RowCellFormat = new CellFormat(ri.RowCellFormat);
        _cellFormats = new ArrayList();
        WidthA = new CellWidth(ri.WidthA);
        WidthB = new CellWidth(ri.WidthB);
        WidthRow = new CellWidth(ri.WidthRow);
        Trgaph = ri.Trgaph;
        Dir = ri.Dir;
        Trleft = ri.Trleft;

        for (var i = 0; i < ri.CellCount; i++) _cellFormats.Add(new CellFormat(ri.NthCellFormat(i)));
    }


    internal CellFormat RowCellFormat { get; }

    internal int CellCount => _cellFormats.Count;

    internal CellFormat TopCellFormat => CellCount > 0 ? NthCellFormat(CellCount - 1) : null;

    internal CellWidth WidthA { get; }

    internal CellWidth WidthB { get; }

    internal CellWidth WidthRow { get; }

    internal long Trgaph { get; set; }

    internal long Trleft { get; set; }

    internal DirState Dir { get; set; }

    internal bool IsVMerge
    {
        get
        {
            for (var i = 0; i < CellCount; i++)
                if (NthCellFormat(i).IsVMerge)
                    return true;

            return false;
        }
    }


    internal CellFormat NthCellFormat(int n)
    {
        // If asked for a cell format beyond the bounds specified, just use row defaults.
        // This probably indicates malformed content, but makes reading more robust.
        if (n < 0 || n >= CellCount) return RowCellFormat;

        return (CellFormat)_cellFormats[n];
    }

    internal CellFormat NextCellFormat()
    {
        _cellFormats.Add(new CellFormat(RowCellFormat));
        return TopCellFormat;
    }

    internal CellFormat CurrentCellFormat()
    {
        if (CellCount == 0 || !TopCellFormat.IsPending) return NextCellFormat();

        return TopCellFormat;
    }

    internal void CanonicalizeWidthsFromRTF()
    {
        if (CellCount == 0) return;

        CellFormat cfPrev = null;
        var cellx = Trleft;

        // Make sure widths and cellx are set up.  For merged cells, the first cell in the merged set has
        // the real width while the last cell in the merged set has the real CellX.  I put the real CellX
        // in the first merged cell so I can just use that one.
        for (var i = 0; i < CellCount; i++)
        {
            var cf = NthCellFormat(i);

            // Ignore HMerge Cells
            if (cf.IsHMerge) continue;

            // Grab CellX from last cell in range of merged cells
            if (cf.IsHMergeFirst)
                for (var k = i + 1; k < CellCount; k++)
                {
                    var cf1 = NthCellFormat(k);

                    if (cf1.IsHMerge)
                        cf.CellX = cf1.CellX;
                    else
                        break;
                }

            if (cf.Width.Value == 0 && cf.IsCellXSet)
            {
                cf.Width.Type = WidthType.WidthTwips;
                cf.Width.Value = cfPrev == null ? cf.CellX - Trleft : cf.CellX - cfPrev.CellX;
            }
            else if (cf.Width.Value > 0 && !cf.IsCellXSet)
            {
                cellx += cf.Width.Value;
                cf.CellX = cellx;
            }

            cfPrev = cf;
        }

        // It's also important that CellX be monotonic.
        cellx = NthCellFormat(0).CellX;
        for (var i = 1; i < CellCount; i++)
        {
            var cf = NthCellFormat(i);

            if (cf.CellX < cellx) cf.CellX = cellx + 1;
            cellx = cf.CellX;
        }
    }

    internal void CanonicalizeWidthsFromXaml()
    {
        var nCellX = Trleft;

        for (var i = 0; i < CellCount; i++)
        {
            var cf = NthCellFormat(i);

            if (cf.Width.Type == WidthType.WidthTwips)
                nCellX += cf.Width.Value;
            else
                nCellX += 1440; // arbitrary - one inch.
            cf.CellX = nCellX;
        }
    }
}

internal class MarkerListEntry
{
    internal MarkerListEntry()
    {
        Marker = MarkerStyle.MarkerBullet;
        ILS = -1;
        StartIndexOverride = -1;
        StartIndexDefault = -1;
        VirtualListLevel = -1;
    }

    internal MarkerStyle Marker { get; set; }

    internal long StartIndexOverride { get; set; }

    internal long StartIndexDefault { get; set; }

    internal long VirtualListLevel { get; set; }

    internal long StartIndexToUse => StartIndexOverride > 0 ? StartIndexOverride : StartIndexDefault;

    internal long ILS { get; set; }
}

internal class MarkerList : ArrayList
{
    internal MarkerList()
        : base(5)
    {
    }


    internal MarkerListEntry EntryAt(int index)
    {
        return (MarkerListEntry)this[index];
    }

    internal void AddEntry(MarkerStyle m, long nILS, long nStartIndexOverride, long nStartIndexDefault, long nLevel)
    {
        MarkerListEntry entry = new()
        {
            Marker = m,
            StartIndexOverride = nStartIndexOverride,
            StartIndexDefault = nStartIndexDefault,
            VirtualListLevel = nLevel,
            ILS = nILS
        };
        Add(entry);
    }
}

internal class FontTableEntry
{
    internal FontTableEntry()
    {
        Index = -1;
        CodePage = -1;
        CharSet = 0;
        IsNameSealed = false;
        IsPending = true;
    }


    internal int Index { get; set; }

    internal string Name { get; set; }

    internal bool IsNameSealed { get; set; }

    internal bool IsPending { get; set; }

    internal int CodePage { get; set; }

    internal int CodePageFromCharSet
    {
        set
        {
            var cp = CharSetToCodePage(value);
            if (cp != 0) CodePage = cp;
        }
    }

    internal int CharSet { get; set; }


    internal static int CharSetToCodePage(int cs)
    {
        return cs switch
        {
            // ANSI
            0 => 1252, // ANSI means use 1252
            // DEFAULT
            1 => -1, // -1 means use default code page
            // Symbol
            2 => 1252, // Symbol isn't a charset
            // Invalid
            3 => -1, // -1 means use ansicpg
            // Mac
            77 => 10000,
            // Shift JIS - bug in MacWord98J
            78 or 128 => 932,
            // Hangul
            129 => 949,
            // Johab
            130 => 1361,
            // GB2312
            134 => 936,
            // Big5
            136 => 950,
            // Greek
            161 => 1253,
            // Turkish
            162 => 1254,
            // Vietnamese
            163 => 1258,
            // Hebrew
            177 => 1255,
            // Arabic
            178 => 1256,
            // Arabic Traditional
            179 => 1256,
            // Arabic user
            180 => 1256,
            // Hebrew user
            181 => 1255,
            // Baltic
            186 => 1257,
            // Russian
            204 => 1251,
            // Thai
            222 => 874,
            // Eastern European
            238 => 1250,
            // PC 437
            254 => 437,
            // OEM
            255 => 850,
            _ => 0
        };
    }

    internal void ComputePreferredCodePage()
    {
        int[] CodePageList =
        [
            1252, 932, 949, 1361, 936, 950, 1253, 1254, 1258, 1255, 1256, 1257, 1251, 874, 1250, 437, 850
        ];

        CodePage = 1252;
        CharSet = 0;

        if (Name != null && Name.Length > 0)
        {
            var rgBytes = new byte[Name.Length * 6];
            var rgChars = new char[Name.Length * 6];

            for (var i = 0; i < CodePageList.Length; i++)
            {
                var e = InternalEncoding.GetEncoding(CodePageList[i]);

                var cb = e.GetBytes(Name, 0, Name.Length, rgBytes, 0);
                var cch = e.GetChars(rgBytes, 0, cb, rgChars, 0);

                if (cch == Name.Length)
                {
                    var k = 0;
                    for (k = 0; k < cch; k++)
                        if (rgChars[k] != Name[k])
                            break;

                    // This code page can encode this font name.
                    if (k == cch)
                    {
                        CodePage = CodePageList[i];
                        CharSet = CodePageToCharSet(CodePage);
                        break;
                    }
                }
            }

            // Set the symbol charset for symbol font
            if (IsSymbolFont(Name)) CharSet = 2 /* Symbol Charset */;
        }
    }


    private static int CodePageToCharSet(int cp)
    {
        return cp switch
        {
            // ANSI
            1252 => 0, // ANSI means use 1252
            // Mac
            10000 => 77,
            // Shift JIS
            932 => 128,
            // Hangul
            949 => 129,
            // Johab
            1361 => 130,
            // GB2312
            936 => 134,
            // Big5
            950 => 136,
            // Greek
            1253 => 161,
            // Turkish
            1254 => 162,
            // Vietnamese
            1258 => 163,
            // Hebrew
            1255 => 177,
            // Arabic
            1256 => 178,
            // Baltic
            1257 => 186,
            // Russian
            1251 => 204,
            // Thai
            874 => 222,
            // Eastern European
            1250 => 238,
            // PC 437
            437 => 254,
            // OEM
            850 => 255,
            _ => 0
        };
    }

    private static bool IsSymbolFont(string typefaceName)
    {
        var isSymbolFont = false;

        Typeface typeface = new(typefaceName);

        if (typeface != null)
        {
            var glyphTypeface = typeface.TryGetGlyphTypeface();

            if (glyphTypeface != null && glyphTypeface.Symbol) isSymbolFont = true;
        }

        return isSymbolFont;
    }
}

internal class FontTable : ArrayList
{
    private Hashtable _fontMappings;


    internal FontTable()
        : base(20)
    {
        _fontMappings = null;
    }


    internal FontTableEntry CurrentEntry
    {
        get
        {
            if (Count == 0) return null;

            // Find Pending Entry
            for (var i = Count - 1; i >= 0; i--)
            {
                var entry = EntryAt(i);

                if (entry.IsPending) return entry;
            }

            return EntryAt(Count - 1);
        }
    }

    internal Hashtable FontMappings
    {
        get
        {
            _fontMappings ??= new Hashtable();

            return _fontMappings;
        }
    }


    internal FontTableEntry DefineEntry(int index)
    {
        // Might happen with bad input
        var entry = FindEntryByIndex(index);

        if (entry != null)
        {
            // Re-open it
            entry.IsPending = true;
            entry.Name = null;

            return entry;
        }

        entry = new FontTableEntry
        {
            Index = index
        };

        Add(entry);

        return entry;
    }

    internal FontTableEntry FindEntryByIndex(int index)
    {
        for (var i = 0; i < Count; i++)
        {
            var entry = EntryAt(i);

            if (entry.Index == index) return entry;
        }

        return null;
    }

    internal FontTableEntry FindEntryByName(string name)
    {
        for (var i = 0; i < Count; i++)
        {
            var entry = EntryAt(i);

            if (name.Equals(entry.Name)) return entry;
        }

        return null;
    }

    internal FontTableEntry EntryAt(int index)
    {
        return (FontTableEntry)this[index];
    }

    internal int DefineEntryByName(string name)
    {
        var maxIndex = -1;
        for (var i = 0; i < Count; i++)
        {
            var entry = EntryAt(i);

            if (name.Equals(entry.Name)) return entry.Index;
            if (entry.Index > maxIndex) maxIndex = entry.Index;
        }

        // Not there - define one.
        FontTableEntry newEntry = new()
        {
            Index = maxIndex + 1
        };
        Add(newEntry);
        newEntry.Name = name;
        return maxIndex + 1;
    }

    internal void MapFonts()
    {
        var map = FontMappings;

        for (var i = 0; i < Count; i++)
        {
            var entry = EntryAt(i);

            if (entry.Name != null)
            {
                var mappedName = (string)map[entry.Name.ToLower(CultureInfo.InvariantCulture)];
                if (mappedName != null)
                {
                    entry.Name = mappedName;
                }
                else
                {
                    var iCP = entry.Name.IndexOf('(');
                    if (iCP >= 0)
                    {
                        while (iCP > 0 && entry.Name[iCP - 1] == ' ')
                            iCP--;
                        entry.Name = entry.Name[..iCP];
                    }
                }
            }
        }
    }
}

internal class ColorTableEntry
{
    private Color _color;


    internal ColorTableEntry()
    {
        _color = Color.FromArgb(0xff, 0, 0, 0);
        IsAuto = false;
    }


    internal Color Color
    {
        get => _color;
        set => _color = value;
    }

    internal bool IsAuto { get; set; }

    internal byte Red
    {
        set => _color = Color.FromArgb(0xff, value, _color.G, _color.B);
    }

    internal byte Green
    {
        set => _color = Color.FromArgb(0xff, _color.R, value, _color.B);
    }

    internal byte Blue
    {
        set => _color = Color.FromArgb(0xff, _color.R, _color.G, value);
    }
}

internal class ColorTable : ArrayList
{
    private bool _inProgress;


    internal ColorTable()
        : base(20)
    {
        _inProgress = false;
    }


    internal byte NewRed
    {
        set
        {
            var entry = GetInProgressEntry();
            entry?.Red = value;
        }
    }

    internal byte NewGreen
    {
        set
        {
            var entry = GetInProgressEntry();
            entry?.Green = value;
        }
    }

    internal byte NewBlue
    {
        set
        {
            var entry = GetInProgressEntry();
            entry?.Blue = value;
        }
    }


    internal Color ColorAt(int index)
    {
        if (index >= 0 && index < Count) return EntryAt(index).Color;

        return Color.FromArgb(0xff, 0, 0, 0);
    }

    internal void FinishColor()
    {
        if (_inProgress)
        {
            _inProgress = false;
        }
        else
        {
            var i = AddColor(Color.FromArgb(0xff, 0, 0, 0));

            // Initial unspecified color value is treated as "auto".
            EntryAt(i).IsAuto = true;
        }
    }

    internal int AddColor(Color color)
    {
        // First return existing one
        for (var i = 0; i < Count; i++)
            if (ColorAt(i) == color)
                return i;

        // OK, need to add one
        ColorTableEntry entry = new()
        {
            Color = color
        };
        Add(entry);
        return Count - 1;
    }

    internal ColorTableEntry EntryAt(int index)
    {
        if (index >= 0 && index < Count) return (ColorTableEntry)this[index];

        return null;
    }


    private ColorTableEntry GetInProgressEntry()
    {
        if (_inProgress) return EntryAt(Count - 1);

        _inProgress = true;

        ColorTableEntry entry = new();

        Add(entry);

        return entry;
    }
}

internal class ListLevel
{
    private FormatState _formatState;


    internal ListLevel()
    {
        StartIndex = 1;
        Marker = MarkerStyle.MarkerArabic;
    }


    internal long StartIndex { get; set; }

    internal MarkerStyle Marker { get; set; }

    internal FormatState FormatState
    {
        set => _formatState = value;
    }
}

internal class ListLevelTable : ArrayList
{
    internal ListLevelTable()
        : base(1)
    {
    }


    internal ListLevel CurrentEntry => Count > 0 ? EntryAt(Count - 1) : null;


    internal ListLevel EntryAt(int index)
    {
        // Note - we silently handle out of range index values here since the lookup
        // might have been based on the structure of the file or the content of some
        // keyword parameter.
        if (index > Count) index = Count - 1;
        return (ListLevel)(Count > index && index >= 0 ? this[index] : null);
    }

    internal ListLevel AddEntry()
    {
        ListLevel entry = new();

        Add(entry);

        return entry;
    }
}

internal class ListTableEntry
{
    private bool _simple;
    private long _templateID;


    internal ListTableEntry()
    {
        ID = 0;
        _templateID = 0;

        Levels = new ListLevelTable();
    }


    internal long ID { get; set; }

    internal long TemplateID
    {
        set => _templateID = value;
    }

    internal bool Simple
    {
        set => _simple = value;
    }

    internal ListLevelTable Levels { get; }
}

internal class ListTable : ArrayList
{
    internal ListTable()
        : base(20)
    {
    }


    internal ListTableEntry CurrentEntry => Count > 0 ? EntryAt(Count - 1) : null;


    internal ListTableEntry EntryAt(int index)
    {
        return (ListTableEntry)this[index];
    }

    internal ListTableEntry FindEntry(long id)
    {
        for (var i = 0; i < Count; i++)
        {
            var entry = EntryAt(i);

            if (entry.ID == id) return entry;
        }

        return null;
    }

    internal ListTableEntry AddEntry()
    {
        ListTableEntry entry = new();

        Add(entry);

        return entry;
    }
}

internal class ListOverride
{
    internal ListOverride()
    {
        ID = 0;
        Index = 0;
        Levels = null;
        StartIndex = -1;
    }


    internal long ID { get; set; }

    internal long Index { get; set; }

    internal ListLevelTable Levels { get; set; }

    internal long StartIndex { get; set; }
}

internal class ListOverrideTable : ArrayList
{
    internal ListOverrideTable()
        : base(20)
    {
    }


    internal ListOverride CurrentEntry => Count > 0 ? EntryAt(Count - 1) : null;


    internal ListOverride EntryAt(int index)
    {
        return (ListOverride)this[index];
    }

    internal ListOverride FindEntry(int index)
    {
        for (var i = 0; i < Count; i++)
        {
            var entry = EntryAt(i);

            if (entry.Index == index) return entry;
        }

        return null;
    }

    internal ListOverride AddEntry()
    {
        ListOverride entry = new();

        Add(entry);

        return entry;
    }
}

internal class DocumentNode
{
    internal static string[] HtmlNames =
    [
        "",
        "",
        "span",
        "br",
        "a",
        "p",
        "ul",
        "li",
        "table",
        "tbody",
        "tr",
        "td"
    ];

    internal static string[] XamlNames =
    [
        "",
        "",
        "Span",
        "LineBreak",
        "Hyperlink",
        "Paragraph",
        "InlineUIContainer",
        "BlockUIContainer",
        "Image",
        "List",
        "ListItem",
        "Table",
        "TableRowGroup",
        "TableRow",
        "TableCell",
        "Section",
        "Figure",
        "Floater",
        "Field",
        "ListText"
    ];

    // ListText

    // Fields
    private bool _bMatched;


    private bool _bPending;

    // Used for "tree" semantics
    private int _childCount;

    // Custom fields for specific node types
    // Tables

    // Cells

    // Lists


    internal DocumentNode(DocumentNodeType documentNodeType)
    {
        Type = documentNodeType;
        _bPending = true;
        _childCount = 0;
        Index = -1;
        DNA = null;
        ClosedParent = null;
        IsTerminated = false;
        _bMatched = false;
        HasMarkerContent = false;
        ListLabel = null;
        RowSpan = 1;
        ColSpan = 1;
        VirtualListLevel = -1;
        ColumnStateArray = null;

        FormatState = new FormatState();
        Content = new StringBuilder();
    }

    internal static ReadOnlySpan<int> HtmlLengths =>
    [
        0, // unknown
        0, // text
        4, // span
        2, // br
        1, // a
        1, // p
        2, // ul
        2, // li
        5, // table
        6, // tbody
        2, // tr
        2 // td
    ];


    internal bool IsInline =>
        Type is DocumentNodeType.dnText
            or DocumentNodeType.dnInline
            or DocumentNodeType.dnImage
            or DocumentNodeType.dnLineBreak
            or DocumentNodeType.dnListText
            or DocumentNodeType.dnHyperlink;

    internal bool IsBlock =>
        Type is DocumentNodeType.dnParagraph
            or DocumentNodeType.dnList
            or DocumentNodeType.dnListItem
            or DocumentNodeType.dnTable
            or DocumentNodeType.dnTableBody
            or DocumentNodeType.dnRow
            or DocumentNodeType.dnCell
            or DocumentNodeType.dnSection
            or DocumentNodeType.dnFigure
            or DocumentNodeType.dnFloater;

    internal bool IsEmptyNode => Type == DocumentNodeType.dnLineBreak;

    internal bool IsHidden =>
        Type is DocumentNodeType.dnFieldBegin
            or DocumentNodeType.dnFieldEnd
            or DocumentNodeType.dnShape
            or DocumentNodeType.dnListText;

    internal bool IsWhiteSpace
    {
        get
        {
            // Can't compute this on a terminated node, since non-text-data has been appended for properties.
            if (IsTerminated) return false;

            if (Type == DocumentNodeType.dnText)
            {
                var textdata = Xaml.Trim();
                return textdata.Length == 0;
            }

            return false;
        }
    }

    internal bool IsPending
    {
        get =>
            // Can't be pending if no longer in main document array
            Index >= 0 && _bPending;
        set => _bPending = value;
    }

    internal bool IsTerminated { get; set; }

    internal bool IsMatched
    {
        get
        {
            // This is only relevant for types that need matching.
            if (Type == DocumentNodeType.dnFieldBegin) return _bMatched;

            // Otherwise, always true.
            return true;
        }
        set => _bMatched = value;
    }

    internal bool IsTrackedAsOpen
    {
        get
        {
            if (Index < 0) return false;
            if (Type == DocumentNodeType.dnFieldEnd) return false;
            if (IsPending && !IsTerminated) return true;
            if (!IsMatched) return true;
            return false;
        }
    }

    internal bool HasMarkerContent { get; set; }

    internal bool IsNonEmpty => ChildCount > 0 || Xaml != null;

    internal string ListLabel { get; set; }

    internal long VirtualListLevel { get; set; }

    internal string NavigateUri
    {
        get => ListLabel;
        set => ListLabel = value;
    }

    internal DocumentNodeType Type { get; }

    internal FormatState FormatState { get; set; }

    internal FormatState ParentFormatStateForFont
    {
        get
        {
            var dnPa = Parent;

            // Hyperlink doesn't record relevant font info
            if (dnPa != null && dnPa.Type == DocumentNodeType.dnHyperlink) dnPa = dnPa.Parent;

            if (Type == DocumentNodeType.dnParagraph || dnPa == null) return FormatState.EmptyFormatState;

            return dnPa.FormatState;
        }
    }

    internal int ChildCount
    {
        get => _childCount;
        set
        {
            Debug.Assert(value >= 0);
            Debug.Assert(!IsPending);
            if (value >= 0) _childCount = value;
        }
    }

    internal int Index { get; set; }

    internal DocumentNodeArray DNA { get; set; }

    internal int LastChildIndex => Index + ChildCount;

    internal DocumentNode ClosedParent { get; private set; }

    internal DocumentNode Parent
    {
        get
        {
            if (ClosedParent == null && DNA != null) return DNA.GetOpenParentWhileParsing(this);

            return ClosedParent;
        }
        set
        {
            Debug.Assert(value == null || !value.IsPending);
            ClosedParent = value;
        }
    }

    internal string Xaml { get; set; }

    internal StringBuilder Content { get; }

    internal int RowSpan { get; set; }

    internal int ColSpan { get; set; }

    internal ColumnStateArray ColumnStateArray { get; set; }

    internal DirState XamlDir
    {
        get
        {
            // Inline's easy
            if (IsInline) return FormatState.DirChar;

            // We only have valid direction on table, list and paragraph.
            if (Type == DocumentNodeType.dnTable)
            {
                if (FormatState.HasRowFormat) return FormatState.RowFormat.Dir;

                return ParentXamlDir;
            }

            if (Type is DocumentNodeType.dnList or DocumentNodeType.dnParagraph) return FormatState.DirPara;

            for (var dnPa = Parent; dnPa != null; dnPa = dnPa.Parent)
                switch (dnPa.Type)
                {
                    case DocumentNodeType.dnList:
                    case DocumentNodeType.dnParagraph:
                    case DocumentNodeType.dnTable:
                        return dnPa.XamlDir;
                }

            return DirState.DirLTR;
        }
    }

    internal DirState ParentXamlDir => Parent == null ? DirState.DirLTR : Parent.XamlDir;

    internal bool RequiresXamlDir => XamlDir != ParentXamlDir;

    internal long NearMargin
    {
        get => ParentXamlDir == DirState.DirLTR ? FormatState.LI : FormatState.RI;
        set
        {
            if (ParentXamlDir == DirState.DirLTR)
                FormatState.LI = value;
            else
                FormatState.RI = value;
        }
    }

    internal long FarMargin => ParentXamlDir == DirState.DirLTR ? FormatState.RI : FormatState.LI;


    internal void InheritFormatState(FormatState formatState)
    {
        FormatState = new FormatState(formatState)
        {
            // Reset non-inherited properties
            LI = 0,
            RI = 0,
            SB = 0,
            SA = 0,
            FI = 0,
            Marker = MarkerStyle.MarkerNone,
            CBPara = -1
        };
    }

    internal string GetTagName()
    {
        return XamlNames[(int)Type];
    }

    internal DocumentNode GetParentOfType(DocumentNodeType parentType)
    {
        var dn = Parent;

        while (dn != null && dn.Type != parentType) dn = dn.Parent;

        return dn;
    }

    internal int GetTableDepth()
    {
        var dn = Parent;
        var nDepth = 0;

        while (dn != null)
        {
            if (dn.Type == DocumentNodeType.dnTable) nDepth++;

            dn = dn.Parent;
        }

        return nDepth;
    }

    internal int GetListDepth()
    {
        var dn = Parent;
        var nDepth = 0;

        while (dn != null)
        {
            if (dn.Type == DocumentNodeType.dnList)
                nDepth++;
            else if (dn.Type == DocumentNodeType.dnCell) break;
            dn = dn.Parent;
        }

        return nDepth;
    }

    internal void Terminate(ConverterState converterState)
    {
        if (!IsTerminated)
        {
            var plaintext = StripInvalidChars(Xaml);
            AppendXamlPrefix(converterState);
            Xaml += plaintext;
            AppendXamlPostfix(converterState);
            IsTerminated = true;
        }
    }

    internal void ConstrainFontPropagation(FormatState fsOrig)
    {
        // We only output certain font properties at the paragraph level.  Ensure the paragraph's formatstate
        // only records those properties that are actually written there, so that inline nodes properly
        // generate the result.
        FormatState.SetCharDefaults();
        FormatState.Font = fsOrig.Font;
        FormatState.FontSize = fsOrig.FontSize;
        FormatState.Bold = fsOrig.Bold;
        FormatState.Italic = fsOrig.Italic;

        // No, lang can't be written at paragraph level since I have no way of turning it "off", e.g. if
        // \lang specified for \par but not for inline text.
        // FormatState.LangCur = fsOrig.LangCur;

        // No, font color can't be written at paragraph level since I have no way of turning it "off" once
        // I've turned it on, so "automatic" color values can't be encoded.  I'll just have to skip it here.
        // FormatState.CF = fsOrig.CF;

        // No, text decorations can't be written at paragraph level since they don't propagate.
        // FormatState.UL = fsOrig.UL;
        // FormatState.Strike = fsOrig.Strike;
    }

    internal bool RequiresXamlFontProperties()
    {
        var fsThis = FormatState;
        var fsParent = ParentFormatStateForFont;

        return fsThis.Strike != fsParent.Strike
               || fsThis.UL != fsParent.UL
               || (fsThis.Font != fsParent.Font && fsThis.Font >= 0)
               || (fsThis.FontSize != fsParent.FontSize && fsThis.FontSize >= 0)
               || fsThis.CF != fsParent.CF
               || fsThis.Bold != fsParent.Bold
               || fsThis.Italic != fsParent.Italic
               || fsThis.LangCur != fsParent.LangCur;
    }

    internal void AppendXamlFontProperties(ConverterState converterState, StringBuilder sb)
    {
        var fsThis = FormatState;
        var fsParent = ParentFormatStateForFont;

        var bStrike = fsThis.Strike != fsParent.Strike;
        var bUL = fsThis.UL != fsParent.UL;
        if (bStrike || bUL)
        {
            sb.Append(" TextDecorations=\"");
            if (bUL) sb.Append("Underline");
            if (bUL && bStrike) sb.Append(", ");
            if (bStrike) sb.Append("Strikethrough");
            sb.Append('"');
        }

        if (fsThis.Font != fsParent.Font && fsThis.Font >= 0)
        {
            var entry = converterState.FontTable.FindEntryByIndex((int)fsThis.Font);

            if (entry != null && entry.Name != null && !entry.Name.Equals(string.Empty))
            {
                sb.Append(" FontFamily=\"");

                // FontFamily should be limited with LF_FACESIZE(32) characters,
                // because GDI doesn't support fonts that have the name with more than
                // LF_FACESIZE characters.
                if (entry.Name.Length > 32)
                    sb.Append(entry.Name, 0, 32);
                else
                    sb.Append(entry.Name);

                sb.Append('"');
            }
        }

        if (fsThis.FontSize != fsParent.FontSize && fsThis.FontSize >= 0)
        {
            sb.Append(" FontSize=\"");
            var fs = (double)fsThis.FontSize;
            if (fs <= 1f) fs = 2f;
            sb.Append((fs / 2).ToString(CultureInfo.InvariantCulture));
            sb.Append("pt\"");
        }

        if (fsThis.Bold != fsParent.Bold)
        {
            if (fsThis.Bold)
                sb.Append(" FontWeight=\"Bold\"");
            else
                sb.Append(" FontWeight=\"Normal\"");
        }

        if (fsThis.Italic != fsParent.Italic)
        {
            if (fsThis.Italic)
                sb.Append(" FontStyle=\"Italic\"");
            else
                sb.Append(" FontStyle=\"Normal\"");
        }

        if (fsThis.CF != fsParent.CF)
        {
            var entry = converterState.ColorTable.EntryAt((int)fsThis.CF);

            if (entry != null && !entry.IsAuto)
            {
                sb.Append(" Foreground=\"");
                sb.Append(entry.Color.ToString());
                sb.Append('"');
            }
        }

        // NB: 0x400 (1024) is reserved value for "lidNoProof" - not a real language code.
        if (fsThis.LangCur != fsParent.LangCur && fsThis.LangCur > 0 && fsThis.LangCur != 0x400)
            try
            {
                CultureInfo ci = new((int)fsThis.LangCur);
                sb.Append(" xml:lang=\"");
                sb.Append(ci.Name);
                sb.Append('"');
            }
            catch (ArgumentException)
            {
                // Just omit xml:lang tag if this is not a valid value.
            }
    }

    internal string StripInvalidChars(string text)
    {
        if (text == null || text.Length == 0) return text;

        StringBuilder sb = null;
        var i = 0;

        for (; i < text.Length; i++)
        {
            var iStart = i;
            for (; i < text.Length; i++)
                if ((text[i] & 0xF800) == 0xD800) // if surrogate
                {
                    if (i + 1 == text.Length // and no trail char
                        || (text[i] & 0xFC00) == 0xDC00 // or low surrogate occurs before high
                        || (text[i + 1] & 0xFC00) != 0xDC00 // or high not followed by low
                       )
                        break; // then cull this

                    i++; // move past first word of surrogate, then second at top of loop`
                }

            if (iStart != 0 || i != text.Length)
            {
                sb ??= new StringBuilder();
                if (i != iStart) sb.Append(text, iStart, i - iStart);
            }
        }

        if (sb != null) return sb.ToString();

        return text;
    }

    internal void AppendXamlEncoded(string text)
    {
        StringBuilder xamlStringBuilder = new(Xaml);

        var index = 0;
        while (index < text.Length)
        {
            var currentIndex = index;

            while (currentIndex < text.Length)
            {
                if (text[currentIndex] is < (char)32
                    and not '\t')
                    break;
                if (text[currentIndex] is '&'
                    or '>'
                    or '<'
                    or (char)0)
                    break;

                currentIndex++;
            }

            if (currentIndex != index)
            {
                var substring = text.AsSpan(index, currentIndex - index);
                xamlStringBuilder.Append(substring);
            }

            if (currentIndex < text.Length)
            {
                if (text[currentIndex] is < (char)32 and not '\t')
                    switch (text[currentIndex])
                    {
                        case '\f': // formfeed
                            xamlStringBuilder.Append("&#x");
                            var ic = (int)text[currentIndex];
                            xamlStringBuilder.Append(ic.ToString("x", CultureInfo.InvariantCulture));
                            xamlStringBuilder.Append(';');
                            break;
                    }
                else
                    switch (text[currentIndex])
                    {
                        case '&': xamlStringBuilder.Append("&amp;"); break;
                        case '<': xamlStringBuilder.Append("&lt;"); break;
                        case '>': xamlStringBuilder.Append("&gt;"); break;
                        case (char)0: break;
                    }
            }

            index = currentIndex + 1;
        }

        Xaml = xamlStringBuilder.ToString();
    }

    internal void AppendXamlPrefix(ConverterState converterState)
    {
        var dna = converterState.DocumentNodeArray;

        if (IsHidden) return;

        if (Type == DocumentNodeType.dnImage)
        {
            // Append image xaml prefix
            AppendImageXamlPrefix();
            return;
        }

        if (Type is DocumentNodeType.dnText or DocumentNodeType.dnInline)
        {
            AppendInlineXamlPrefix(converterState);
            return;
        }

        StringBuilder xamlStringBuilder = new();

        // Do I need to wrap a font around this?
        if (IsEmptyNode && RequiresXamlFontProperties())
        {
            xamlStringBuilder.Append('<');
            xamlStringBuilder.Append(XamlNames[(int)DocumentNodeType.dnInline]);
            AppendXamlFontProperties(converterState, xamlStringBuilder);
            xamlStringBuilder.Append('>');
        }

        xamlStringBuilder.Append('<');
        xamlStringBuilder.Append(GetTagName());

        switch (Type)
        {
            case DocumentNodeType.dnTable:
                // See below for writing out table column information
                AppendXamlPrefixTableProperties(xamlStringBuilder);
                break;

            case DocumentNodeType.dnCell:
                // Row stores cell properties.
                AppendXamlPrefixCellProperties(xamlStringBuilder, dna, converterState);
                break;

            case DocumentNodeType.dnParagraph:
                AppendXamlPrefixParagraphProperties(xamlStringBuilder, converterState);
                break;

            case DocumentNodeType.dnListItem:
                // List margins are handled at the paragraph level
                AppendXamlPrefixListItemProperties(xamlStringBuilder);
                break;

            case DocumentNodeType.dnList:
                // List margins are handled at the listitem level
                AppendXamlPrefixListProperties(xamlStringBuilder);
                break;

            case DocumentNodeType.dnHyperlink:
                AppendXamlPrefixHyperlinkProperties(xamlStringBuilder);
                break;
        }

        if (IsEmptyNode) xamlStringBuilder.Append(" /");

        xamlStringBuilder.Append('>');

        // Do I need to wrap a font around this?
        if (IsEmptyNode && RequiresXamlFontProperties())
        {
            xamlStringBuilder.Append("</");
            xamlStringBuilder.Append(XamlNames[(int)DocumentNodeType.dnInline]);
            xamlStringBuilder.Append('>');
        }

        // Anything after the start tag?
        switch (Type)
        {
            case DocumentNodeType.dnTable:
                AppendXamlTableColumnsAfterStartTag(xamlStringBuilder);
                break;
        }

        Xaml = xamlStringBuilder.ToString();
    }

    private void AppendXamlPrefixTableProperties(StringBuilder xamlStringBuilder)
    {
        // See below for writing out table column information
        if (FormatState.HasRowFormat)
        {
            if (FormatState.RowFormat.Dir == DirState.DirRTL)
                xamlStringBuilder.Append(" FlowDirection=\"RightToLeft\"");

            var rf = FormatState.RowFormat;
            var cf = rf.RowCellFormat;
            xamlStringBuilder.Append(" CellSpacing=\"");
            xamlStringBuilder.Append(Converters.TwipToPositiveVisiblePxString(cf.SpacingLeft));
            xamlStringBuilder.Append('"');
            xamlStringBuilder.Append(" Margin=\"");
            xamlStringBuilder.Append(Converters.TwipToPositivePxString(rf.Trleft));
            xamlStringBuilder.Append(",0,0,0\"");
        }
        else
        {
            xamlStringBuilder.Append(" CellSpacing=\"0\" Margin=\"0,0,0,0\"");
        }
    }

    private void AppendXamlPrefixCellProperties(StringBuilder xamlStringBuilder, DocumentNodeArray dna,
        ConverterState converterState)
    {
        var cToUse = Color.FromArgb(0xff, 0, 0, 0);

        // Row stores cell properties.
        var dnRow = GetParentOfType(DocumentNodeType.dnRow);
        Debug.Assert(dnRow != null); // Need row
        Debug.Assert(dnRow != null && !dnRow.IsPending); // Row props attached when row is closed
        Debug.Assert(dnRow != null && dnRow.FormatState.RowFormat != null);

        if (dnRow != null && dnRow.FormatState.HasRowFormat)
        {
            var nCol = GetCellColumn();
            var cf = dnRow.FormatState.RowFormat.NthCellFormat(nCol);
            if (Converters.ColorToUse(converterState, cf.CB, cf.CF, cf.Shading, ref cToUse))
            {
                xamlStringBuilder.Append(" Background=\"");
                xamlStringBuilder.Append(cToUse.ToString(CultureInfo.InvariantCulture));
                xamlStringBuilder.Append('"');
            }

            if (cf.HasBorder) xamlStringBuilder.Append(cf.GetBorderAttributeString(converterState));
            xamlStringBuilder.Append(cf.GetPaddingAttributeString());
        }
        else
        {
            xamlStringBuilder.Append(" BorderBrush=\"#FF000000\" BorderThickness=\"1,1,1,1\"");
        }

        if (ColSpan > 1)
        {
            xamlStringBuilder.Append(" ColumnSpan=\"");
            xamlStringBuilder.Append(ColSpan.ToString(CultureInfo.InvariantCulture));
            xamlStringBuilder.Append('"');
        }

        if (RowSpan > 1)
        {
            xamlStringBuilder.Append(" RowSpan=\"");
            xamlStringBuilder.Append(RowSpan.ToString(CultureInfo.InvariantCulture));
            xamlStringBuilder.Append('"');
        }
    }

    private void AppendXamlDir(StringBuilder xamlStringBuilder)
    {
        if (RequiresXamlDir)
        {
            if (XamlDir == DirState.DirLTR)
                xamlStringBuilder.Append(" FlowDirection=\"LeftToRight\"");
            else
                xamlStringBuilder.Append(" FlowDirection=\"RightToLeft\"");
        }
    }

    private void AppendXamlPrefixParagraphProperties(StringBuilder xamlStringBuilder, ConverterState converterState)
    {
        var cToUse = Color.FromArgb(0xff, 0, 0, 0);
        var fsThis = FormatState;

        if (Converters.ColorToUse(converterState, fsThis.CBPara, fsThis.CFPara, fsThis.ParaShading, ref cToUse))
        {
            xamlStringBuilder.Append(" Background=\"");
            xamlStringBuilder.Append(cToUse.ToString(CultureInfo.InvariantCulture));
            xamlStringBuilder.Append('"');
        }

        // Handle paragraph direction
        AppendXamlDir(xamlStringBuilder);

        // Handle paragraph margins
        xamlStringBuilder.Append(" Margin=\"");
        xamlStringBuilder.Append(Converters.TwipToPositivePxString(NearMargin));
        xamlStringBuilder.Append(',');
        xamlStringBuilder.Append(Converters.TwipToPositivePxString(fsThis.SB));
        xamlStringBuilder.Append(',');
        xamlStringBuilder.Append(Converters.TwipToPositivePxString(FarMargin));
        xamlStringBuilder.Append(',');
        xamlStringBuilder.Append(Converters.TwipToPositivePxString(fsThis.SA));
        xamlStringBuilder.Append('"');

        // FontFamily, Size, Bold, Italic
        AppendXamlFontProperties(converterState, xamlStringBuilder);

        // Lineheight
        // NB: Avalon only supports "lineheight exact" - we're just not going to output it.
        //if (fsThis.SL != 0)
        //{
        //    double px = (float)fsThis.SL;
        //    if (px < 0) px = -px;

        // Whether SLMult is on or not is really moot.  The value is always defined in twips,
        // the UI is the only thing that then interprets this as "multiple", probably when the
        // paragraph font is reset.

        //    xamlStringBuilder.Append(" LineHeight=\"");
        //    xamlStringBuilder.Append(Converters.TwipToPxString(px));
        //    xamlStringBuilder.Append('"');
        //}

        // Indent
        if (fsThis.FI != 0)
        {
            xamlStringBuilder.Append(" TextIndent=\"");
            xamlStringBuilder.Append(Converters.TwipToPxString(fsThis.FI));
            xamlStringBuilder.Append('"');
        }

        // Handle paragraph alignment
        if (fsThis.HAlign != HAlign.AlignDefault)
        {
            xamlStringBuilder.Append(" TextAlignment=\"");
            xamlStringBuilder.Append(Converters.AlignmentToString(fsThis.HAlign, fsThis.DirPara));
            xamlStringBuilder.Append('"');
        }

        // Handle paragraph borders
        if (fsThis.HasParaBorder) xamlStringBuilder.Append(fsThis.GetBorderAttributeString(converterState));
    }

    private void AppendXamlPrefixListItemProperties(StringBuilder xamlStringBuilder)
    {
        // List margins are handled here normally.
        // NB: Avalon doesn't render list markers if margin is zero.  Enforce a minimum indent in order
        // to ensure the marker is visible.
        var lMargin = NearMargin;
        if (lMargin < 360 && GetListDepth() == 1)
        {
            var dnList = Parent;

            if (dnList != null && dnList.FormatState.Marker != MarkerStyle.MarkerHidden) lMargin = 360;
        }

        xamlStringBuilder.Append(" Margin=\"");
        xamlStringBuilder.Append(Converters.TwipToPositivePxString(lMargin));
        xamlStringBuilder.Append(",0,0,0\"");

        // Handle direction
        AppendXamlDir(xamlStringBuilder);
    }

    private void AppendXamlPrefixListProperties(StringBuilder xamlStringBuilder)
    {
        // List margins are handled at the listitem level
        xamlStringBuilder.Append(" Margin=\"0,0,0,0\"");
        xamlStringBuilder.Append(" Padding=\"0,0,0,0\"");

        // Marker style
        xamlStringBuilder.Append(" MarkerStyle=\"");
        xamlStringBuilder.Append(Converters.MarkerStyleToString(FormatState.Marker));
        xamlStringBuilder.Append('"');

        // Note that we don't allow a value of zero here, since XAML doesn't support it.
        if (FormatState.StartIndex is > 0 and not 1)
        {
            xamlStringBuilder.Append(" StartIndex=\"");
            xamlStringBuilder.Append(FormatState.StartIndex.ToString(CultureInfo.InvariantCulture));
            xamlStringBuilder.Append('"');
        }

        // Handle direction
        AppendXamlDir(xamlStringBuilder);
    }

    private void AppendXamlPrefixHyperlinkProperties(StringBuilder xamlStringBuilder)
    {
        if (NavigateUri != null && NavigateUri.Length > 0)
        {
            xamlStringBuilder.Append(" NavigateUri=\"");
            xamlStringBuilder.Append(Converters.StringToXMLAttribute(NavigateUri));
            xamlStringBuilder.Append('"');
        }
    }

    private void AppendXamlTableColumnsAfterStartTag(StringBuilder xamlStringBuilder)
    {
        if (ColumnStateArray != null && ColumnStateArray.Count > 0)
        {
            xamlStringBuilder.Append("<Table.Columns>");
            long prevX = 0;
            if (FormatState.HasRowFormat) prevX = FormatState.RowFormat.Trleft;
            for (var i = 0; i < ColumnStateArray.Count; i++)
            {
                var cs = ColumnStateArray.EntryAt(i);

                var width = cs.CellX - prevX;

                if (width <= 0) width = 1;
                prevX = cs.CellX;

                xamlStringBuilder.Append("<TableColumn Width=\"");
                xamlStringBuilder.Append(Converters.TwipToPxString(width));
                xamlStringBuilder.Append("\" />");
            }

            xamlStringBuilder.Append("</Table.Columns>");
        }
    }

    internal void AppendXamlPostfix(ConverterState converterState)
    {
        if (IsHidden) return;

        // Empty tag terminated above
        if (IsEmptyNode) return;

        if (Type == DocumentNodeType.dnImage)
        {
            // Append image xaml postfix
            AppendImageXamlPostfix();
            return;
        }

        if (Type is DocumentNodeType.dnText or DocumentNodeType.dnInline)
        {
            AppendInlineXamlPostfix(converterState);
            return;
        }

        Xaml = $"{Xaml}</{GetTagName()}>{(IsBlock ? "\r\n" : "")}";
    }

    internal void AppendInlineXamlPrefix(ConverterState converterState)
    {
        StringBuilder xamlStringBuilder = new();

        var fsThis = FormatState;
        var fsParent = ParentFormatStateForFont;

        // Wrap any text with formatting tags.
        xamlStringBuilder.Append("<Span");

        AppendXamlDir(xamlStringBuilder);

        if (fsThis.CB != fsParent.CB)
        {
            var entry = converterState.ColorTable.EntryAt((int)fsThis.CB);

            if (entry != null && !entry.IsAuto)
            {
                xamlStringBuilder.Append(" Background=\"");
                xamlStringBuilder.Append(entry.Color.ToString());
                xamlStringBuilder.Append('"');
            }
        }

        AppendXamlFontProperties(converterState, xamlStringBuilder);

        // NB: Avalon does not support the RTF notion of Expand
        //if (fsThis.Expand != fsParent.Expand)
        //{
        //    if (fsThis.Expand > 0)
        //    {
        //        xamlStringBuilder.Append(" FontStretch=\"Expanded\"");
        //    }
        //    else
        //    {
        //        xamlStringBuilder.Append(" FontStretch=\"Condensed\"");
        //    }
        //}

        if (fsThis.Super != fsParent.Super) xamlStringBuilder.Append(" Typography.Variants=\"Superscript\"");

        if (fsThis.Sub != fsParent.Sub) xamlStringBuilder.Append(" Typography.Variants=\"Subscript\"");

        xamlStringBuilder.Append('>');

        Xaml = xamlStringBuilder.ToString();
    }

    internal void AppendInlineXamlPostfix(ConverterState converterState)
    {
        Xaml = $"{Xaml}</Span>";
    }

    internal void AppendImageXamlPrefix()
    {
        Xaml = "<InlineUIContainer>";
    }

    internal void AppendImageXamlPostfix()
    {
        Xaml += "</InlineUIContainer>";
    }

    internal bool IsAncestorOf(DocumentNode documentNode)
    {
        var parentIndex = Index;
        var parentLastChild = Index + ChildCount;

        return documentNode.Index > parentIndex && documentNode.Index <= parentLastChild;
    }

    internal bool IsLastParagraphInCell()
    {
        var dna = DNA;

        if (Type != DocumentNodeType.dnParagraph)
            return false;

        var dnCell = GetParentOfType(DocumentNodeType.dnCell);
        if (dnCell == null) return false;

        var nFirst = dnCell.Index + 1;
        var nLast = dnCell.Index + dnCell.ChildCount;

        for (; nFirst <= nLast; nLast--)
        {
            var dn = dna.EntryAt(nLast);

            if (dn == this) return true;
            if (dn.IsBlock) return false;
        }

        return false;
    }

    internal DocumentNodeArray GetTableRows()
    {
        var dna = DNA;
        DocumentNodeArray retArray = new();

        if (Type == DocumentNodeType.dnTable)
        {
            var nStart = Index + 1;
            var nLast = Index + ChildCount;

            for (; nStart <= nLast; nStart++)
            {
                var dnRow = dna.EntryAt(nStart);

                if (dnRow.Type == DocumentNodeType.dnRow && this == dnRow.GetParentOfType(DocumentNodeType.dnTable))
                    retArray.Push(dnRow);
            }
        }

        return retArray;
    }

    internal DocumentNodeArray GetRowsCells()
    {
        var dna = DNA;
        DocumentNodeArray retArray = new();

        if (Type == DocumentNodeType.dnRow)
        {
            var nStart = Index + 1;
            var nLast = Index + ChildCount;

            for (; nStart <= nLast; nStart++)
            {
                var dnCell = dna.EntryAt(nStart);

                if (dnCell.Type == DocumentNodeType.dnCell && this == dnCell.GetParentOfType(DocumentNodeType.dnRow))
                    retArray.Push(dnCell);
            }
        }

        return retArray;
    }

    internal int GetCellColumn()
    {
        var dna = DNA;
        var nCol = 0;

        if (Type == DocumentNodeType.dnCell)
        {
            var dnRow = GetParentOfType(DocumentNodeType.dnRow);

            if (dnRow != null)
            {
                var nStart = dnRow.Index + 1;
                var nLast = dnRow.Index + dnRow.ChildCount;

                for (; nStart <= nLast; nStart++)
                {
                    var dnCell = dna.EntryAt(nStart);

                    if (dnCell == this) break;

                    if (dnCell.Type == DocumentNodeType.dnCell &&
                        dnCell.GetParentOfType(DocumentNodeType.dnRow) == dnRow) nCol++;
                }
            }
        }

        return nCol;
    }

    internal ColumnStateArray ComputeColumns()
    {
        var dna = DNA;
        Debug.Assert(Type == DocumentNodeType.dnTable);

        var dnaRows = GetTableRows();
        ColumnStateArray cols = new();

        for (var i = 0; i < dnaRows.Count; i++)
        {
            var dnRow = dnaRows.EntryAt(i);
            var rf = dnRow.FormatState.RowFormat;

            long prevCellX = 0;
            for (var j = 0; j < rf.CellCount; j++)
            {
                var cf = rf.NthCellFormat(j);
                var bHandled = false;
                long prevColX = 0;

                // Ignore merged cells
                if (cf.IsHMerge) continue;

                for (var k = 0; k < cols.Count; k++)
                {
                    var cs = (ColumnState)cols[k];

                    if (cs.CellX == cf.CellX)
                    {
                        if (!cs.IsFilled && prevColX == prevCellX) cs.IsFilled = true;
                        bHandled = true;
                        break;
                    }

                    if (cs.CellX > cf.CellX)
                    {
                        // Hmmm, need to insert a new cell here
                        ColumnState csNew = new()
                        {
                            Row = dnRow,
                            CellX = cf.CellX,
                            IsFilled = prevColX == prevCellX
                        };
                        cols.Insert(k, csNew);
                        bHandled = true;
                        break;
                    }

                    prevColX = cs.CellX;
                }

                // New cell at the end
                if (!bHandled)
                {
                    ColumnState csNew = new()
                    {
                        Row = dnRow,
                        CellX = cf.CellX,
                        IsFilled = prevColX == prevCellX
                    };
                    cols.Add(csNew);
                }

                prevCellX = cf.CellX;
            }
        }

        return cols;
    }
}

internal class ColumnState
{
    internal ColumnState()
    {
        CellX = 0;
        Row = null;
        IsFilled = false;
    }

    internal long CellX { get; set; }

    internal DocumentNode Row { get; set; }

    internal bool IsFilled { get; set; }
}

internal class ColumnStateArray : ArrayList
{
    internal ColumnStateArray()
        : base(20)
    {
    }

    internal ColumnState EntryAt(int i)
    {
        return (ColumnState)this[i];
    }

    internal int GetMinUnfilledRowIndex()
    {
        var nUnfilledRowIndex = -1;
        for (var i = 0; i < Count; i++)
        {
            var cs = EntryAt(i);

            if (!cs.IsFilled && (nUnfilledRowIndex < 0 || nUnfilledRowIndex > cs.Row.Index))
                // Don't split at row that is traversed by a row-spanning cell.
                if (!cs.Row.FormatState.RowFormat.IsVMerge)
                    nUnfilledRowIndex = cs.Row.Index;
        }

        Debug.Assert(nUnfilledRowIndex != 0);
        return nUnfilledRowIndex;
    }
}

internal class DocumentNodeArray : ArrayList
{
    private DocumentNodeArray _dnaOpen;


    private bool _fMain;


    internal DocumentNodeArray()
        : base(100)
    {
        _fMain = false;
        _dnaOpen = null;
    }


    internal DocumentNode Top => Count > 0 ? EntryAt(Count - 1) : null;

    internal bool IsMain
    {
        set => _fMain = value;
    }


    internal DocumentNode EntryAt(int nAt)
    {
        return (DocumentNode)this[nAt];
    }

    internal void Push(DocumentNode documentNode)
    {
        InsertNode(Count, documentNode);
    }

    internal DocumentNode Pop()
    {
        var documentNode = Top;

        if (Count > 0) Excise(Count - 1, 1);

        return documentNode;
    }

    internal DocumentNode TopPending()
    {
        for (var i = Count - 1; i >= 0; i--)
        {
            var dn = EntryAt(i);

            if (dn.IsPending) return dn;
        }

        return null;
    }

    internal bool TestTop(DocumentNodeType documentNodeType)
    {
        return Count > 0 && EntryAt(Count - 1).Type == documentNodeType;
    }

    internal void PreCoalesceChildren(ConverterState converterState, int nStart, bool bChild)
    {
        // We process tables twice to handle first colspan, then rowspan
        DocumentNodeArray dnaTables = new();
        var fVMerged = false;

        // Try to move paragraph margin to containing list items
        var dnCoalesce = EntryAt(nStart);
        var nChild = dnCoalesce.ChildCount;
        Debug.Assert(nStart + nChild < Count);
        if (nStart + nChild >= Count) nChild = Count - nStart - 1;

        var nEnd = nStart + nChild;

        // If bChild specified, we don't process parent
        if (bChild) nStart++;

        // This is vaguely N^2 in the sense that for each list item, I process all containing paragraphs,
        // including ones contained in other list items.  But it's only a problem for very deep, very long
        // lists, so we can live with it.
        for (var nAt = nStart; nAt <= nEnd; nAt++)
        {
            var dn = EntryAt(nAt);

            // Inline direction merging
            if (dn.IsInline && dn.RequiresXamlDir && dn.ClosedParent != null)
            {
                var nnAt = nAt + 1;
                for (; nnAt <= nEnd; nnAt++)
                {
                    var dnn = EntryAt(nnAt);

                    if (!dnn.IsInline
                        || dnn.Type == DocumentNodeType.dnHyperlink
                        || dnn.FormatState.DirChar != dn.FormatState.DirChar
                        || dnn.ClosedParent != dn.ClosedParent)
                        break;
                }

                var nChildHere = nnAt - nAt;
                if (nChildHere > 1)
                {
                    DocumentNode dnNewDir = new(DocumentNodeType.dnInline)
                    {
                        FormatState = new FormatState(dn.Parent.FormatState)
                    };
                    dnNewDir.FormatState.DirChar = dn.FormatState.DirChar;

                    InsertChildAt(dn.ClosedParent, dnNewDir, nAt, nChildHere);

                    // Adjust the loop end to account for the newly inserted element
                    nEnd += 1;
                }
            }

            else if (dn.Type == DocumentNodeType.dnListItem)
            {
                PreCoalesceListItem(dn);
            }

            else if (dn.Type == DocumentNodeType.dnList)
            {
                PreCoalesceList(dn);
            }

            else if (dn.Type == DocumentNodeType.dnTable)
            {
                dnaTables.Add(dn);
                nEnd += PreCoalesceTable(dn);
            }

            // Compute colspan
            else if (dn.Type == DocumentNodeType.dnRow)
            {
                PreCoalesceRow(dn, ref fVMerged);
            }
        }

        // Process tables to examine rowspan
        if (fVMerged) ProcessTableRowSpan(dnaTables);
    }

    internal void CoalesceChildren(ConverterState converterState, int nStart)
    {
        Debug.Assert(Count == 0 || (nStart >= 0 && nStart < Count));
        if (nStart >= Count || nStart < 0) return;

        // Do some fixups to match semantics for more complicated constructs
        PreCoalesceChildren(converterState, nStart, false);

        var dnCoalesce = EntryAt(nStart);
        var nChild = dnCoalesce.ChildCount;
        Debug.Assert(nStart + nChild < Count);
        if (nStart + nChild >= Count) nChild = Count - nStart - 1;

        var nEnd = nStart + nChild;

        for (var nAt = nEnd; nAt >= nStart; nAt--)
        {
            var dn = EntryAt(nAt);

            if (dn.ChildCount == 0)
            {
                dn.Terminate(converterState);
            }
            else
            {
                Debug.Assert(nAt + dn.ChildCount <= nEnd);
                Debug.Assert(!dn.IsTerminated);

                dn.AppendXamlPrefix(converterState);
                StringBuilder xamlBuilder = new(dn.Xaml);
                var nChildrenHere = dn.ChildCount;
                var nEndHere = nAt + nChildrenHere;
                for (var i = nAt + 1; i <= nEndHere; i++)
                {
                    var dnChild = EntryAt(i);
                    Debug.Assert(dnChild.ChildCount == 0 && dnChild.IsTerminated);
                    xamlBuilder.Append(dnChild.Xaml);
                }

                dn.Xaml = xamlBuilder.ToString();
                dn.AppendXamlPostfix(converterState);
                dn.IsTerminated = true;
                Excise(nAt + 1, nChildrenHere);
                nEnd -= nChildrenHere;

                AssertTreeInvariants();
            }

            // Zero out spanned columns
            if (dn.ColSpan == 0) dn.Xaml = string.Empty;
        }
    }

    internal void CoalesceOnlyChildren(ConverterState converterState, int nStart)
    {
        Debug.Assert(Count == 0 || (nStart >= 0 && nStart < Count));
        if (nStart >= Count || nStart < 0) return;

        // Do some fixups to match semantics for more complicated constructs
        PreCoalesceChildren(converterState, nStart, true);

        var dnCoalesce = EntryAt(nStart);
        var nChild = dnCoalesce.ChildCount;
        Debug.Assert(nStart + nChild < Count);
        if (nStart + nChild >= Count) nChild = Count - nStart - 1;

        var nEnd = nStart + nChild;

        for (var nAt = nEnd; nAt >= nStart; nAt--)
        {
            var dn = EntryAt(nAt);

            if (dn.ChildCount == 0 && nAt != nStart)
            {
                dn.Terminate(converterState);
            }
            else if (dn.ChildCount > 0)
            {
                Debug.Assert(nAt + dn.ChildCount <= nEnd);
                Debug.Assert(!dn.IsTerminated);

                if (nAt != nStart) dn.AppendXamlPrefix(converterState);
                StringBuilder xamlBuilder = new(dn.Xaml);
                var nChildrenHere = dn.ChildCount;
                var nEndHere = nAt + nChildrenHere;
                for (var i = nAt + 1; i <= nEndHere; i++)
                {
                    var dnChild = EntryAt(i);
                    Debug.Assert(dnChild.ChildCount == 0 && dnChild.IsTerminated);
                    xamlBuilder.Append(dnChild.Xaml);
                }

                dn.Xaml = xamlBuilder.ToString();
                if (nAt != nStart)
                {
                    dn.AppendXamlPostfix(converterState);
                    dn.IsTerminated = true;
                }

                Excise(nAt + 1, nChildrenHere);
                nEnd -= nChildrenHere;
            }
        }
    }

    internal void CoalesceAll(ConverterState converterState)
    {
        for (var nAt = 0; nAt < Count; nAt++) CoalesceChildren(converterState, nAt);
    }

    internal void CloseAtHelper(int index, int nChildCount)
    {
        Debug.Assert(Count == 0 || (index >= 0 && index < Count));
        Debug.Assert(index + nChildCount < Count);
        if (index >= Count || index < 0 || index + nChildCount >= Count) return;

        var dnClose = EntryAt(index);
        if (!dnClose.IsPending) return;

        // Mark this as closed
        dnClose.IsPending = false;

        dnClose.ChildCount = nChildCount;

        var nAt = index + 1;
        var nEnd = index + dnClose.ChildCount;
        while (nAt <= nEnd)
        {
            var dn = EntryAt(nAt);
            dn.Parent = dnClose;
            nAt += dn.ChildCount + 1;
        }
    }

    internal void CloseAt(int index)
    {
        Debug.Assert(Count == 0 || (index >= 0 && index < Count));
        if (index >= Count || index < 0) return;

        var dnClose = EntryAt(index);
        if (!dnClose.IsPending) return;

        AssertTreeInvariants();
        AssertTreeSemanticInvariants();

        // Make sure everything after its start is closed.
        for (var i = Count - 1; i > index; i--)
        {
            var dn = EntryAt(i);
            if (dn.IsPending) CloseAt(i);
        }

        // Set up child/parent relationship
        CloseAtHelper(index, Count - index - 1);

        AssertTreeInvariants();
        AssertTreeSemanticInvariants();
    }

    internal void AssertTreeInvariants()
    {
        if (Invariant.Strict)
            for (var nAt = 0; nAt < Count; nAt++)
            {
                var dn = EntryAt(nAt);

                for (var i = nAt + 1; i <= dn.LastChildIndex; i++) Debug.Assert(EntryAt(i).ClosedParent != null);

                Debug.Assert(nAt + dn.ChildCount < Count);

                for (var dnPa = dn.Parent; dnPa != null; dnPa = dnPa.Parent)
                    Debug.Assert(dnPa.IsPending || (nAt > dnPa.Index && nAt <= dnPa.Index + dnPa.ChildCount));
            }
    }

    internal void AssertTreeSemanticInvariants()
    {
        if (Invariant.Strict)
            for (var nAt = 0; nAt < Count; nAt++)
            {
                var dn = EntryAt(nAt);
                var dnPa = dn.Parent;

                switch (dn.Type)
                {
                    case DocumentNodeType.dnTableBody:
                        Debug.Assert(dnPa != null && dnPa.Type == DocumentNodeType.dnTable);
                        break;
                    case DocumentNodeType.dnRow:
                        Debug.Assert(dnPa != null && dnPa.Type == DocumentNodeType.dnTableBody);
                        break;
                    case DocumentNodeType.dnCell:
                        Debug.Assert(dnPa != null && dnPa.Type == DocumentNodeType.dnRow);
                        break;
                    case DocumentNodeType.dnListItem:
                        Debug.Assert(dnPa != null && dnPa.Type == DocumentNodeType.dnList);
                        break;
                }
            }
    }

    internal void CloseAll()
    {
        for (var nAt = 0; nAt < Count; nAt++)
            if (EntryAt(nAt).IsPending)
            {
                CloseAt(nAt);
                break;
            }
    }

    internal int CountOpenNodes(DocumentNodeType documentNodeType)
    {
        var nOpen = 0;

        if (_dnaOpen != null)
        {
            _dnaOpen.CullOpen();
            for (var i = _dnaOpen.Count - 1; i >= 0; i--)
            {
                var dn = _dnaOpen.EntryAt(i);

                if (dn.IsPending)
                {
                    if (dn.Type == documentNodeType)
                        nOpen++;

                    // Shape blocks nesting
                    else if (dn.Type == DocumentNodeType.dnShape) break;
                }
            }
        }

        return nOpen;
    }

    internal int CountOpenCells()
    {
        return CountOpenNodes(DocumentNodeType.dnCell);
    }

    internal DocumentNode GetOpenParentWhileParsing(DocumentNode dn)
    {
        if (_dnaOpen != null)
        {
            _dnaOpen.CullOpen();
            for (var i = _dnaOpen.Count - 1; i >= 0; i--)
            {
                var dnPa = _dnaOpen.EntryAt(i);

                if (dnPa.IsPending && dnPa.Index < dn.Index) return dnPa;
            }
        }

        return null;
    }

    internal DocumentNodeType GetTableScope()
    {
        if (_dnaOpen != null)
        {
            _dnaOpen.CullOpen();
            for (var i = _dnaOpen.Count - 1; i >= 0; i--)
            {
                var dn = _dnaOpen.EntryAt(i);

                if (dn.IsPending)
                {
                    if (dn.Type is DocumentNodeType.dnTable
                        or DocumentNodeType.dnTableBody
                        or DocumentNodeType.dnRow
                        or DocumentNodeType.dnCell)
                        return dn.Type;
                    // Shape blocks table structure
                    if (dn.Type == DocumentNodeType.dnShape) return DocumentNodeType.dnParagraph;
                }
            }
        }

        return DocumentNodeType.dnParagraph;
    }

    internal MarkerList GetOpenMarkerStyles()
    {
        MarkerList ml = new();

        if (_dnaOpen != null)
        {
            _dnaOpen.CullOpen();
            var nShape = 0;
            for (var i = 0; i < _dnaOpen.Count; i++)
            {
                var dn = _dnaOpen.EntryAt(i);

                if (dn.IsPending && dn.Type == DocumentNodeType.dnShape) nShape = i + 1;
            }

            for (var i = nShape; i < _dnaOpen.Count; i++)
            {
                var dn = _dnaOpen.EntryAt(i);

                if (dn.IsPending && dn.Type == DocumentNodeType.dnList)
                    ml.AddEntry(dn.FormatState.Marker, dn.FormatState.ILS,
                        dn.FormatState.StartIndex,
                        dn.FormatState.StartIndexDefault, dn.VirtualListLevel);
            }
        }

        return ml;
    }

    internal MarkerList GetLastMarkerStyles(MarkerList mlHave, MarkerList mlWant)
    {
        MarkerList ml = new();
        if (mlHave.Count > 0 || mlWant.Count == 0) return ml;

        var bAllBullet = true;
        for (var i = Count - 1; i >= 0; i--)
        {
            var dn = EntryAt(i);

            // Don't reopen a list across a table.
            if (dn.Type is DocumentNodeType.dnCell or DocumentNodeType.dnTable) break;

            if (dn.Type == DocumentNodeType.dnListItem)
            {
                // Don't open a list item in a closed table.
                var dnCell = dn.GetParentOfType(DocumentNodeType.dnCell);
                if (dnCell != null && !dnCell.IsPending) break;

                // Ignore list items in shapes - note the continue since these didn't effect list continuation.
                var dnShape = dn.GetParentOfType(DocumentNodeType.dnShape);
                if (dnShape != null && !dnShape.IsPending) continue;

                // OK, gather up the list structure that I'm potentially reopening.
                for (var dnList = dn.Parent; dnList != null; dnList = dnList.Parent)
                    // Note that I'm building this list up in the reverse order of GetOpenMarkerStyles
                    if (dnList.Type == DocumentNodeType.dnList)
                    {
                        MarkerListEntry mle = new()
                        {
                            Marker = dnList.FormatState.Marker,
                            StartIndexOverride = dnList.FormatState.StartIndex,
                            StartIndexDefault = dnList.FormatState.StartIndexDefault,
                            VirtualListLevel = dnList.VirtualListLevel,
                            ILS = dnList.FormatState.ILS
                        };
                        ml.Insert(0, mle);

                        if (mle.Marker != MarkerStyle.MarkerBullet) bAllBullet = false;
                    }

                break;
            }
        }

        // If all bullets at one level, don't do the continuation thing for simpler content generation.
        if (ml.Count == 1 && bAllBullet) ml.RemoveRange(0, 1);

        return ml;
    }

    internal void OpenLastList()
    {
        for (var i = Count - 1; i >= 0; i--)
        {
            var dn = EntryAt(i);

            if (dn.Type == DocumentNodeType.dnListItem)
            {
                // Don't do this for lists in shapes.
                var dnShape = dn.GetParentOfType(DocumentNodeType.dnShape);
                if (dnShape != null && !dnShape.IsPending) continue;

                // Make all this pending.
                for (var dnPa = dn; dnPa != null; dnPa = dnPa.Parent)
                    if (dnPa.Type is DocumentNodeType.dnList or DocumentNodeType.dnListItem)
                    {
                        dnPa.IsPending = true;
                        _dnaOpen.InsertOpenNode(dnPa);
                    }

                break;
            }
        }
    }

    internal void OpenLastCell()
    {
        // Be careful about nested cells - I want to open the last cell for the table/body/row that is
        // currently pending, not the last cell in the depth-first walk of the tree.  So first find
        // the pending table scope.
        for (var i = _dnaOpen.Count - 1; i >= 0; i--)
        {
            var dn = _dnaOpen.EntryAt(i);

            if (dn.IsPending)
            {
                if (dn.Type == DocumentNodeType.dnCell)
                    // Nothing to do!
                    return;

                if (dn.Type is DocumentNodeType.dnTable
                    or DocumentNodeType.dnTableBody
                    or DocumentNodeType.dnRow)
                    // OK, now find the cell
                    for (var j = Count - 1; j >= 0; j--)
                    {
                        var ddn = EntryAt(j);

                        // Yikes, better find a child first.
                        if (ddn == dn)
                        {
                            Debug.Assert(false);
                            return;
                        }

                        if (ddn.Type == DocumentNodeType.dnCell && ddn.GetParentOfType(dn.Type) == dn)
                        {
                            for (var dnPa = ddn; dnPa != null && dnPa != dn; dnPa = dnPa.Parent)
                            {
                                dnPa.IsPending = true;
                                _dnaOpen.InsertOpenNode(dnPa);
                            }

                            return;
                        }
                    }
            }
        }
    }

    internal int FindPendingFrom(DocumentNodeType documentNodeType, int nStart, int nLow)
    {
        if (_dnaOpen != null)
        {
            _dnaOpen.CullOpen();
            for (var i = _dnaOpen.Count - 1; i >= 0; i--)
            {
                var dn = _dnaOpen.EntryAt(i);

                if (dn.Index > nStart) continue;
                if (dn.Index <= nLow) break;

                if (dn.IsPending)
                {
                    if (dn.Type == documentNodeType) return dn.Index;
                    // Don't return pending elements across shape boundaries
                    if (dn.Type == DocumentNodeType.dnShape) break;
                }
            }
        }

        return -1;
    }

    internal int FindPending(DocumentNodeType documentNodeType, int nLow)
    {
        return FindPendingFrom(documentNodeType, Count - 1, nLow);
    }

    internal int FindPending(DocumentNodeType documentNodeType)
    {
        return FindPending(documentNodeType, -1);
    }

    internal int FindUnmatched(DocumentNodeType dnType)
    {
        if (_dnaOpen != null)
            for (var i = _dnaOpen.Count - 1; i >= 0; i--)
            {
                var dn = _dnaOpen.EntryAt(i);

                if (dn.Type == dnType && !dn.IsMatched) return dn.Index;
            }

        return -1;
    }

    internal void EstablishTreeRelationships()
    {
        // Record indices
        int i;
        for (i = 0; i < Count; i++) EntryAt(i).Index = i;

        for (i = 1; i < Count; i++)
        {
            var dnThis = EntryAt(i);
            var dnPrev = EntryAt(i - 1);

            // If prev isn't my parent, walk up its parent chain to find my parent
            if (dnPrev.ChildCount == 0)
                for (dnPrev = dnPrev.Parent; dnPrev != null; dnPrev = dnPrev.Parent)
                    if (dnPrev.IsAncestorOf(dnThis))
                        break;

            dnThis.Parent = dnPrev;
        }
    }

    internal void CullOpen()
    {
        var i = Count - 1;
        for (; i >= 0; i--)
        {
            var dn = EntryAt(i);

            if (dn.Index >= 0 && dn.IsTrackedAsOpen) break;
        }

        var nCull = Count - (i + 1);
        if (nCull > 0) RemoveRange(i + 1, nCull);
    }

    internal void InsertOpenNode(DocumentNode dn)
    {
        CullOpen();

        var i = Count;
        for (; i > 0; i--)
            if (dn.Index > EntryAt(i - 1).Index)
                break;

        Insert(i, dn);
    }

    internal void InsertNode(int nAt, DocumentNode dn)
    {
        Insert(nAt, dn);

        // Match sure Index values remain up-to-date.
        if (_fMain)
        {
            dn.Index = nAt;
            dn.DNA = this;
            for (nAt++; nAt < Count; nAt++) EntryAt(nAt).Index = nAt;

            // Track open nodes
            if (dn.IsTrackedAsOpen)
            {
                _dnaOpen ??= new DocumentNodeArray();
                _dnaOpen.InsertOpenNode(dn);
            }
        }
    }

    internal void InsertChildAt(DocumentNode dnParent, DocumentNode dnNew, int nInsertAt, int nChild)
    {
        Debug.Assert(_fMain);

        InsertNode(nInsertAt, dnNew);
        CloseAtHelper(nInsertAt, nChild);

        // Parent's parent shouldn't be the child document node
        if (dnParent != null && dnParent.Parent == dnNew)
            Invariant.Assert(false, "Parent's Parent node shouldn't be the child node!");

        // Patch the child count of the ancestors
        dnNew.Parent = dnParent;
        for (; dnParent != null; dnParent = dnParent.ClosedParent) dnParent.ChildCount += 1;

        AssertTreeInvariants();
    }

    internal void Excise(int nAt, int nExcise)
    {
        var dn = EntryAt(nAt);

        // Mark the nodes as deleted from main array
        if (_fMain)
        {
            var nEnd = nAt + nExcise;
            for (var i = nAt; i < nEnd; i++)
            {
                var dn1 = EntryAt(i);
                dn1.Index = -1;
                dn1.DNA = null;
            }
        }

        // Remove from the array.
        RemoveRange(nAt, nExcise);

        if (_fMain)
        {
            // Patch the child count of the ancestors
            for (var dnPa = dn.Parent; dnPa != null; dnPa = dnPa.Parent)
                if (!dnPa.IsPending)
                {
                    Debug.Assert(dnPa.LastChildIndex >= nAt + nExcise - 1);
                    dnPa.ChildCount -= nExcise;
                }

            // Patch the Index of trailing nodes
            for (; nAt < Count; nAt++) EntryAt(nAt).Index = nAt;

            AssertTreeInvariants();
        }
    }


    // <Summary>
    //      The PreCoalesce process for a ListItem involves seeing if I can migrate the left indent
    //      from contained paragraphs to the ListItem itself.  This results in better bullet placement
    //      in the generated XAML.
    // </Summary>

    private void PreCoalesceListItem(DocumentNode dn)
    {
        var nAt = dn.Index;
        long nMargin = -1;
        var nEndItem = nAt + dn.ChildCount;

        for (var nnAt = nAt + 1; nnAt <= nEndItem; nnAt++)
        {
            var ddn = EntryAt(nnAt);

            if (ddn.Type == DocumentNodeType.dnParagraph)
            {
                if (nMargin == -1)
                    nMargin = ddn.NearMargin;
                else if (ddn.NearMargin < nMargin && ddn.IsNonEmpty) nMargin = ddn.NearMargin;
            }
        }

        dn.NearMargin = nMargin;
        for (var nnAt = nAt; nnAt <= nEndItem; nnAt++)
        {
            var ddn = EntryAt(nnAt);

            if (ddn.Type == DocumentNodeType.dnParagraph) ddn.NearMargin -= nMargin;
        }
    }

    // <Summary>
    //      The PreCoalesce process for a List involves promoting the flowdirection if at all possible
    //      from contained paragraphs to the list itself.  This ensures that Avalon displays the list
    //      bullets in the proper location.
    // </Summary>

    private void PreCoalesceList(DocumentNode dn)
    {
        var nAt = dn.Index;
        var bConflict = false;
        var ds = DirState.DirDefault;
        var nEndItem = nAt + dn.ChildCount;
        for (var nnAt = nAt + 1; !bConflict && nnAt <= nEndItem; nnAt++)
        {
            var ddn = EntryAt(nnAt);

            if (ddn.Type == DocumentNodeType.dnParagraph && ddn.IsNonEmpty)
            {
                if (ds == DirState.DirDefault)
                    ds = ddn.FormatState.DirPara;
                else if (ds != ddn.FormatState.DirPara) bConflict = true;
            }
        }

        // OK, promote if possible.
        if (!bConflict && ds != DirState.DirDefault)
            for (var nnAt = nAt; nnAt <= nEndItem; nnAt++)
            {
                var ddn = EntryAt(nnAt);

                if (ddn.Type is DocumentNodeType.dnList or DocumentNodeType.dnListItem) ddn.FormatState.DirPara = ds;
            }
    }

    // <Summary>
    //      Table column handling.  RTF tables allow each row to be arbitrarily aligned.  XAML (like HTML)
    //      doesn't allow that.  You can achieve that effect in HTML by inserting extra rows with spurious
    //      cells propped to a specific width, but I'm not going to do that.  Instead, I'm going to split
    //      the rows into separate tables when combining some set of rows into a table would force me
    //      to fabricate a column that doesn't contain any defined cell.
    // </Summary>

    private int PreCoalesceTable(DocumentNode dn)
    {
        var nInserted = 0;
        var nAt = dn.Index;
        var cols = dn.ComputeColumns();

        // OK, now I have a set of columns and information about which row caused the column to
        // be instantiated.  The naive algorithm is to strip the first N rows from the table until
        // the row that caused an uninstantiated column, break the table there, and then run the
        // algorithm again on the trailing table.
        var nUnfilledRowIndex = cols.GetMinUnfilledRowIndex();

        if (nUnfilledRowIndex > 0)
        {
            // OK, Need to insert a new table and table group around the remaining rows.
            DocumentNode dnNewTable = new(DocumentNodeType.dnTable);
            DocumentNode dnNewTableBody = new(DocumentNodeType.dnTableBody);
            dnNewTable.FormatState = new FormatState(dn.FormatState);
            dnNewTable.FormatState.RowFormat = EntryAt(nUnfilledRowIndex).FormatState.RowFormat;
            var nChildrenOldTable = nUnfilledRowIndex - dn.Index - 1;
            var nChildrenNewTable = dn.ChildCount - nChildrenOldTable;
            dn.ChildCount = nChildrenOldTable; // Update old table child count
            EntryAt(nAt + 1).ChildCount = nChildrenOldTable - 1; // Update old TableBody child count
            InsertNode(nUnfilledRowIndex, dnNewTableBody);
            CloseAtHelper(nUnfilledRowIndex, nChildrenNewTable);
            InsertNode(nUnfilledRowIndex, dnNewTable);
            CloseAtHelper(nUnfilledRowIndex, nChildrenNewTable + 1);

            // Adjust parent pointers
            dnNewTableBody.Parent = dnNewTable;
            dnNewTable.Parent = dn.ClosedParent;
            for (var dnPa = dnNewTable.ClosedParent; dnPa != null; dnPa = dnPa.ClosedParent) dnPa.ChildCount += 2;

            // Adjust the loop end to account for the newly inserted elements
            nInserted = 2;

            // Need to recompute the ColumnStateArray for the newly truncated table.
            dn.ColumnStateArray = dn.ComputeColumns();
        }
        else
        {
            dn.ColumnStateArray = cols;
        }

        return nInserted;
    }

    private void PreCoalesceRow(DocumentNode dn, ref bool fVMerged)
    {
        var dnaCells = dn.GetRowsCells();
        var rf = dn.FormatState.RowFormat;
        var dnTable = dn.GetParentOfType(DocumentNodeType.dnTable);
        var csa = dnTable?.ColumnStateArray;

        // Normally number of cells and cell definitions are equal, but be careful.
        var nCount = dnaCells.Count < rf.CellCount ? dnaCells.Count : rf.CellCount;

        // Non-unary colspan can arise both because I have "merged" cells specified
        // as well as because I just have cells that exactly span some other cols.
        // The code in PreCoalesce enforces that the cells line up, so I can just
        // test for that here.

        var nColsSeen = 0;
        var i = 0;
        while (i < nCount)
        {
            var dnCell = dnaCells.EntryAt(i);
            var cf = rf.NthCellFormat(i);
            var cellx = cf.CellX;

            // optimization - record if we encountered a vmerged cell
            if (cf.IsVMerge) fVMerged = true;

            // Determine colspan based on cells we will eliminate through the merge flags
            if (cf.IsHMergeFirst)
                for (i++; i < nCount; i++)
                {
                    cf = rf.NthCellFormat(i);
                    if (cf.IsVMerge) fVMerged = true;
                    if (cf.IsHMerge) dnaCells.EntryAt(i).ColSpan = 0; // zero means omit this cell
                }
            else
                i++;

            // Determine actual colspan based on cellx value
            if (csa != null)
            {
                var nColStart = nColsSeen;

                while (nColsSeen < csa.Count)
                {
                    var cs = csa.EntryAt(nColsSeen);
                    nColsSeen++;

                    // This is the normal case
                    if (cs.CellX == cellx) break;

                    // This is anomalous, but can occur with odd \cellx values (non-monotonically increasing).
                    if (cs.CellX > cellx) break;
                }

                if (nColsSeen - nColStart > dnCell.ColSpan) dnCell.ColSpan = nColsSeen - nColStart;
            }
        }
    }

    private void ProcessTableRowSpan(DocumentNodeArray dnaTables)
    {
        for (var i = 0; i < dnaTables.Count; i++)
        {
            var dnTable = dnaTables.EntryAt(i);
            var csa = dnTable.ColumnStateArray;
            if (csa == null || csa.Count == 0) continue;
            var nDim = csa.Count;

            var dnaRows = dnTable.GetTableRows();
            DocumentNodeArray dnaSpanCells = new();
            for (var k = 0; k < nDim; k++) dnaSpanCells.Add(null);

            for (var j = 0; j < dnaRows.Count; j++)
            {
                var dnRow = dnaRows.EntryAt(j);
                var rf = dnRow.FormatState.RowFormat;
                var dnaCells = dnRow.GetRowsCells();
                var nCount = nDim;
                if (rf.CellCount < nCount) nCount = rf.CellCount;
                if (dnaCells.Count < nCount) nCount = dnaCells.Count;

                // Nominally, the index into dnaSpanCells, dnaCells and RowFormat.NthCellFormat
                // should all be the same.  But in some cases we have spanning cells that don't
                // actually have an explicit cell associated with it (the span is implicit in the
                // cellx/width values).  I can detect this case by finding a colspan > 1 that is
                // not then followed by a HMerged format.  In this case, I need to apply a correction
                // to my iteration, since the ColumnStateArray will have an entry for that field.

                var kCSA = 0; // this might advance faster
                for (var k = 0; k < nCount && kCSA < dnaSpanCells.Count; k++)
                {
                    var dnCell = dnaCells.EntryAt(k);
                    var cf = rf.NthCellFormat(k);
                    if (cf.IsVMerge)
                    {
                        var dnSpanningCell = dnaSpanCells.EntryAt(kCSA);
                        dnSpanningCell?.RowSpan += 1;
                        kCSA += dnCell.ColSpan;
                        dnCell.ColSpan = 0;
                    }
                    else
                    {
                        if (cf.IsVMergeFirst)
                        {
                            dnCell.RowSpan = 1;
                            dnaSpanCells[kCSA] = dnCell;
                        }
                        else
                        {
                            dnaSpanCells[kCSA] = null;
                        }

                        for (var l = kCSA + 1; l < kCSA + dnCell.ColSpan; l++) dnaSpanCells[l] = null;
                        kCSA += dnCell.ColSpan;
                    }
                }
            }
        }
    }
}

internal class ConverterState
{
    internal ConverterState()
    {
        RtfFormatStack = new RtfFormatStack();
        DocumentNodeArray = new DocumentNodeArray
        {
            IsMain = true
        };
        FontTable = new FontTable();
        ColorTable = new ColorTable();
        ListTable = new ListTable();
        ListOverrideTable = new ListOverrideTable();
        DefaultFont = -1;
        DefaultLang = -1;
        DefaultLangFE = -1;
        IsMarkerWhiteSpace = false;
        IsMarkerPresent = false;
        CurrentBorder = null;
    }


    internal RtfFormatStack RtfFormatStack { get; }

    internal FontTable FontTable { get; }

    internal ColorTable ColorTable { get; }

    internal ListTable ListTable { get; }

    internal ListOverrideTable ListOverrideTable { get; }

    internal DocumentNodeArray DocumentNodeArray { get; }

    internal FormatState TopFormatState => RtfFormatStack.Top();

    internal int CodePage { get; set; }

    internal long DefaultFont { get; set; }

    internal long DefaultLang { get; set; }

    internal long DefaultLangFE { get; set; }

    internal bool IsMarkerWhiteSpace { get; set; }

    internal bool IsMarkerPresent { get; set; }

    internal BorderFormat CurrentBorder { get; set; }


    internal FormatState PreviousTopFormatState(int fromTop)
    {
        return RtfFormatStack.PrevTop(fromTop);
    }
}

internal class RtfToXamlReader
{
    private const int MAX_GROUP_DEPTH = 32;


    private readonly byte[] _rtfBytes;

    // Rtf image count that is the unique image id which is on WpfPayload
    private int _imageCount;

    private RtfToXamlLexer _lexer;
    private StringBuilder _outerXamlBuilder;

    // WpfPayload package that containing the image for the specified Xaml
    private WpfPayload _wpfPayload;


    internal RtfToXamlReader(string rtfString)
    {
        _rtfBytes = Encoding.Default.GetBytes(rtfString);
        ForceParagraph = false;

        Initialize();
    }


    internal string Output => _outerXamlBuilder.ToString();

    internal bool ForceParagraph { get; set; }

    internal ConverterState ConverterState { get; private set; }

    // WpfPayload package that containing the image for the specified Xaml
    internal WpfPayload WpfPayload
    {
        set => _wpfPayload = value;
    }

    private void Initialize()
    {
        _lexer = new RtfToXamlLexer(_rtfBytes);

        ConverterState = new ConverterState();
        ConverterState.RtfFormatStack.Push();

        _outerXamlBuilder = new StringBuilder();
    }


    internal RtfToXamlError Process()
    {
        var rtfToXamlError = RtfToXamlError.None;

        RtfToken token = new();
        var findUnknownDestinationToken = false;

        var nStartCount = ConverterState.RtfFormatStack.Count;

        while (rtfToXamlError == RtfToXamlError.None)
        {
            rtfToXamlError = _lexer.Next(token, ConverterState.TopFormatState);

            if (rtfToXamlError != RtfToXamlError.None) break;

            switch (token.Type)
            {
                case RtfTokenType.TokenGroupStart:
                    ConverterState.RtfFormatStack.Push();
                    findUnknownDestinationToken = false;
                    break;

                case RtfTokenType.TokenGroupEnd:
                    ProcessGroupEnd();
                    findUnknownDestinationToken = false;
                    break;

                case RtfTokenType.TokenInvalid:
                    rtfToXamlError = RtfToXamlError.InvalidFormat;
                    break;

                case RtfTokenType.TokenEOF:
                    // Handle any anomalous missing group ends.
                    while (ConverterState.RtfFormatStack.Count > 2 && ConverterState.RtfFormatStack.Count > nStartCount)
                        ProcessGroupEnd();

                    AppendDocument();

                    return RtfToXamlError.None;

                case RtfTokenType.TokenDestination:
                    findUnknownDestinationToken = true;
                    break;

                case RtfTokenType.TokenControl:
                {
                    var controlWordInfo = token.RtfControlWordInfo;

                    if (controlWordInfo != null && !findUnknownDestinationToken)
                        if ((controlWordInfo.Flags & RtfControls.RTK_DESTINATION) != 0)
                            findUnknownDestinationToken = true;

                    if (findUnknownDestinationToken)
                    {
                        // Ignore unknown control on the current field result destination.
                        // Otherwise, the field result content will be ignoreed by the unknown rtf destination.
                        if (controlWordInfo != null &&
                            controlWordInfo.Control == RtfControlWord.Ctrl_Unknown &&
                            ConverterState.TopFormatState.RtfDestination == RtfDestination.DestFieldResult)
                            controlWordInfo = null;
                        else
                            ConverterState.TopFormatState.RtfDestination = RtfDestination.DestUnknown;
                        findUnknownDestinationToken = false;
                    }

                    if (controlWordInfo != null) HandleControl(token, controlWordInfo);

                    break;
                }

                case RtfTokenType.TokenText:
                    ProcessText(token);
                    break;

                case RtfTokenType.TokenTextSymbol:
                    ProcessTextSymbol(token);
                    break;

                case RtfTokenType.TokenNewline:
                case RtfTokenType.TokenNullChar:
                    // Eaten
                    break;

                case RtfTokenType.TokenPictureData:
                    ProcessImage(ConverterState.TopFormatState);
                    break;
            }
        }

        return rtfToXamlError;
    }


    internal bool TreeContainsBlock()
    {
        var dna = ConverterState.DocumentNodeArray;

        for (var i = 0; i < dna.Count; i++)
        {
            var documentNode = dna.EntryAt(i);

            if (documentNode.Type is DocumentNodeType.dnParagraph or
                DocumentNodeType.dnList or
                DocumentNodeType.dnTable)
                return true;
        }

        return false;
    }

    internal void AppendDocument()
    {
        var dna = ConverterState.DocumentNodeArray;

        // Remove any trailing whitespace that wasn't explicitly terminated
        while (dna.Count > 0)
        {
            var dnLast = dna.EntryAt(dna.Count - 1);

            if (dnLast.IsInline && dnLast.IsWhiteSpace)
                dna.Excise(dna.Count - 1, 1);
            else
                break;
        }

        // If RTF ended with inline content and no \par, might need to force it.
        if (ForceParagraph || TreeContainsBlock())
            if (dna.Count > 0)
            {
                var dnLast = dna.EntryAt(dna.Count - 1);
                if (dnLast.IsInline)
                {
                    var formatState = ConverterState.TopFormatState;
                    if (formatState != null) HandlePara(null, formatState);
                }
            }

        dna.CloseAll();
        dna.CoalesceAll(ConverterState);

        // Search for the paragraph node
        var bBlock = ForceParagraph || TreeContainsBlock();

        // Add the document header
        if (bBlock)
            _outerXamlBuilder.Append(
                "<Section xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xml:space=\"preserve\" >\r\n");
        else
            _outerXamlBuilder.Append(
                "<Span xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xml:space=\"preserve\">");

        // Add the document content
        for (var i = 0; i < dna.Count; i++)
        {
            var documentNode = dna.EntryAt(i);
            _outerXamlBuilder.Append(documentNode.Xaml);
        }

        // Add the document footer
        if (bBlock)
            _outerXamlBuilder.Append("</Section>");
        else
            _outerXamlBuilder.Append("</Span>");
    }

    // <summary>
    //  ProcessField is called when the \field group is closed.  There should be content in this group with the
    //  field instruction and the field result.  All of these distinct content areas are wrapped by
    //  dnField nodes.  The RtfDestination in the FormatState of the DocumentNode specifies which field
    //  property.
    // </summary>

    internal void ProcessField()
    {
        var dna = ConverterState.DocumentNodeArray;
        DocumentNode dnFieldBegin = null;
        DocumentNode dnFieldEnd = null;
        DocumentNode dnFieldInstBegin = null;
        DocumentNode dnFieldInstEnd = null;
        DocumentNode dnFieldResultBegin = null;
        DocumentNode dnFieldResultEnd = null;

        for (var i = dna.Count - 1; i >= 0 && dnFieldBegin == null; i--)
        {
            var dn = dna.EntryAt(i);

            if (dn.Type == DocumentNodeType.dnFieldBegin)
                switch (dn.FormatState.RtfDestination)
                {
                    case RtfDestination.DestFieldInstruction:
                        dnFieldInstBegin = dn;
                        break;
                    case RtfDestination.DestFieldResult:
                        dnFieldResultBegin = dn;
                        break;
                    case RtfDestination.DestField:
                        dnFieldBegin = dn;
                        break;
                }
            else if (dn.Type == DocumentNodeType.dnFieldEnd)
                switch (dn.FormatState.RtfDestination)
                {
                    case RtfDestination.DestFieldInstruction:
                        dnFieldInstEnd = dn;
                        break;
                    case RtfDestination.DestFieldResult:
                        dnFieldResultEnd = dn;
                        break;
                    case RtfDestination.DestField:
                        dnFieldEnd = dn;
                        break;
                }
        }

        // This is anomalous - bad input?
        if (dnFieldBegin == null || dnFieldEnd == null) return;

        // Get the text of the instruction to determine how to handle it.
        DocumentNode dnInstruction = null;
        string pictureUri = null;

        if (dnFieldInstBegin != null && dnFieldInstEnd != null)
            if (dnFieldInstEnd.Index > dnFieldInstBegin.Index + 1)
            {
                var instructionName = string.Empty;

                // Get the field instruction from the each text node of the
                // field instruction child
                for (var fieldInstruction = dnFieldInstBegin.Index + 1;
                     fieldInstruction < dnFieldInstEnd.Index;
                     fieldInstruction++)
                {
                    var dnChild = dna.EntryAt(fieldInstruction);
                    if (dnChild.Type == DocumentNodeType.dnText) instructionName += dnChild.Xaml;
                }

                if (instructionName.Length > 0 && instructionName[0] == ' ') instructionName = instructionName[1..];

                // Processs the instruction as hyperlink or symbol
                if (instructionName.IndexOf("HYPERLINK", StringComparison.Ordinal) == 0)
                    dnInstruction = ProcessHyperlinkField(instructionName);
                else if (instructionName.IndexOf("SYMBOL", StringComparison.Ordinal) == 0)
                    dnInstruction = ProcessSymbolField(instructionName);
                else if (instructionName.IndexOf("INCLUDEPICTURE", StringComparison.Ordinal) == 0)
                    pictureUri = GetIncludePictureUri(instructionName);
            }

        // Get rid of everything but field result contents
        if (dnFieldInstBegin != null && dnFieldInstEnd != null)
        {
            var nInst = dnFieldInstEnd.Index - dnFieldInstBegin.Index + 1;
            dna.Excise(dnFieldInstBegin.Index, nInst);
        }

        if (dnFieldResultBegin != null)
            dna.Excise(dnFieldResultBegin.Index, 1);
        if (dnFieldResultEnd != null)
            dna.Excise(dnFieldResultEnd.Index, 1);

        // Record the region that is going to be spanned by the new field node.
        var nInsertAt = dnFieldBegin.Index;
        var nChildCount = dnFieldEnd.Index - dnFieldBegin.Index - 1;
        var dnPa = dnFieldBegin.ClosedParent;

        // Get rid of the field nodes themselves.
        dna.Excise(dnFieldBegin.Index, 1);
        dna.Excise(dnFieldEnd.Index, 1);

        if (pictureUri != null && nChildCount != 0)
        {
            var dnImage = dna.EntryAt(nInsertAt);

            if (dnImage.Type == DocumentNodeType.dnImage)
            {
                // Replace the Image UriSource with the picture uri.
                // IE copying rtf content has the bogus wmetafile so the image quality
                // is very low. Now we replace image with the included picture uri to get
                // the image directly from the specified Uri.
                var uriSourceIndex = dnImage.Xaml.IndexOf("UriSource=", StringComparison.Ordinal);
                var uriSourceEndIndex = dnImage.Xaml.IndexOf('\"', uriSourceIndex + 11);

                var imageXaml = dnImage.Xaml[..uriSourceIndex];
                imageXaml += $"UriSource=\"{pictureUri}\"";
                imageXaml += dnImage.Xaml[(uriSourceEndIndex + 1)..];

                dnImage.Xaml = imageXaml;
            }
        }

        // Now insert the node around the results.
        if (dnInstruction != null)
        {
            // Never insert an inline node around block content.  For example, Word/HTML allows hyperlinks
            // around any content, but in XAML hyperlinks are only inline.
            var bOK = true;
            if (dnInstruction.IsInline)
                for (var i = nInsertAt; bOK && i < nInsertAt + nChildCount; i++)
                    if (dna.EntryAt(i).IsBlock)
                        bOK = false;

            if (bOK)
            {
                // Insert the instruction node if it is text(symbol) or has the child count for
                // hyperlink or include picture
                if (dnInstruction.Type == DocumentNodeType.dnText || nChildCount != 0)
                    dna.InsertChildAt(dnPa, dnInstruction, nInsertAt, nChildCount);
                // No, don't coalesce since spanned content may need paragraph parent to determine props.
                // dna.CoalesceChildren(_converterState, nInsertAt);
            }

            // If hyperlink, need to wrap each paragraph's contents, since XAML treats hyperlink as inline.
            else if (dnInstruction.Type == DocumentNodeType.dnHyperlink)
            {
                dnInstruction.AppendXamlPrefix(ConverterState);
                for (var i = nInsertAt; i < nInsertAt + nChildCount; i++)
                {
                    var dn = dna.EntryAt(i);

                    if (dn.Type == DocumentNodeType.dnParagraph && !dn.IsTerminated)
                    {
                        Debug.Assert(dn.ChildCount == 0);
                        dn.Xaml = $"{dnInstruction.Xaml}{dn.Xaml}</Hyperlink>";
                    }
                }

                // If I have trailing text that is not yet in a para, I need to wrap that as well
                var nInline = 0;
                var nInlineAt = nInsertAt + nChildCount - 1;
                for (; nInlineAt >= nInsertAt; nInlineAt--)
                {
                    var dn = dna.EntryAt(nInlineAt);

                    if (dn.IsInline)
                        nInline++;
                    else
                        break;
                }

                if (nInline > 0)
                {
                    WrapInlineInParagraph(nInlineAt + 1, nInline);
                    var dn = dna.EntryAt(nInlineAt + 1);
                    if (dn.Type == DocumentNodeType.dnParagraph && !dn.IsTerminated)
                    {
                        Debug.Assert(dn.ChildCount == 0);
                        dn.Xaml = $"{dnInstruction.Xaml}{dn.Xaml}</Hyperlink>";
                    }
                }
            }
        }

        // If I processed a field result with block content, it's possible I left some remaining
        // inline nodes unwrapped in a paragraph before the field.  Let's look for them and clean them up.
        var bBlock = false;
        for (var i = nInsertAt; !bBlock && i < dna.Count; i++)
        {
            var dn = dna.EntryAt(i);

            bBlock = dn.IsBlock;
        }

        if (bBlock)
        {
            var nVisible = 0;
            nChildCount = 0;
            for (var i = nInsertAt - 1; i >= 0; i--)
            {
                var dn = dna.EntryAt(i);

                if (dn.IsInline || dn.IsHidden)
                {
                    nChildCount++;
                    if (!dn.IsHidden) nVisible++;
                }

                if (dn.IsBlock)
                {
                    nChildCount -= dn.ChildCount;
                    break;
                }
            }

            if (nVisible > 0) WrapInlineInParagraph(nInsertAt - nChildCount, nChildCount);
        }
    }

    private int HexToInt(char c)
    {
        if (c is >= '0' and <= '9') return c - '0';

        if (c is >= 'a' and <= 'f') return 10 + c - 'a';

        if (c is >= 'A' and <= 'F') return 10 + c - 'A';

        return 0;
    }

    private int DecToInt(char c)
    {
        if (c is >= '0' and <= '9') return c - '0';

        return 0;
    }

    // Return the included picture Uri
    private string GetIncludePictureUri(string instructionName)
    {
        string pictureUri = null;
        var uriIndex = instructionName.IndexOf("http:", StringComparison.OrdinalIgnoreCase);

        if (uriIndex != -1)
        {
            pictureUri = instructionName.Substring(uriIndex, instructionName.Length - uriIndex - 1);

            var pictureUriEndIndex = pictureUri.IndexOf('\"');
            if (pictureUriEndIndex != -1) pictureUri = pictureUri[..pictureUriEndIndex];

            if (!Uri.IsWellFormedUriString(pictureUri, UriKind.Absolute)) pictureUri = null;
        }

        return pictureUri;
    }

    internal DocumentNode ProcessHyperlinkField(string instr)
    {
        DocumentNode dn = new(DocumentNodeType.dnHyperlink)
        {
            FormatState = new FormatState(ConverterState.PreviousTopFormatState(0))
        };
        string sUri = null;
        string sTarget = null;
        string sBookmark = null;

        var bTargetNext = false;
        var bBookmarkNext = false;

        // iterate, starting past " HYPERLINK"
        var i = 10;
        while (i < instr.Length)
            // Skip spaces
            if (instr[i] == ' ')
            {
                i++;
            }

            // NavigateUri?
            else if (instr[i] == '"')
            {
                i++;
                if (i < instr.Length)
                {
                    var iStart = i;
                    var iEnd = i;

                    for (; iEnd < instr.Length; iEnd++)
                        if (instr[iEnd] == '"')
                            break;

                    var param = instr[iStart..iEnd];
                    if (bTargetNext)
                    {
                        sTarget = param;
                        bTargetNext = false;
                    }
                    else if (bBookmarkNext)
                    {
                        sBookmark = param;
                        bBookmarkNext = false;
                    }
                    else
                    {
                        sUri ??= param;
                    }

                    // else eat the string
                    i = iEnd + 1;
                }
            }

            // Instructions
            else if (instr[i] == '\\')
            {
                i++;
                if (i < instr.Length)
                {
                    switch (instr[i])
                    {
                        case 'l': // bookmark
                            bBookmarkNext = true;
                            bTargetNext = false;
                            break;
                        case 't': // target
                            bBookmarkNext = false;
                            bTargetNext = true;
                            break;
                    }

                    i++;
                }
            }

            // Ignore other characters
            else
            {
                i++;
            }

        StringBuilder sb = new();
        if (sUri != null) sb.Append(sUri);
        if (sBookmark != null)
        {
            sb.Append('#');
            sb.Append(sBookmark);
        }

        // Remove the second backslash(which rtf specified) to keep only single backslash
        for (var uriIndex = 0; uriIndex < sb.Length; uriIndex++)
            if (sb[uriIndex] == '\\' && uriIndex + 1 < sb.Length && sb[uriIndex + 1] == '\\')
                // Remove the sceond backslash
                sb.Remove(uriIndex + 1, 1);

        dn.NavigateUri = sb.ToString();

        return dn.NavigateUri.Length > 0 ? dn : null;
    }

    internal DocumentNode ProcessSymbolField(string instr)
    {
        DocumentNode dn = new(DocumentNodeType.dnText)
        {
            FormatState = new FormatState(ConverterState.PreviousTopFormatState(0))
        };

        var nChar = -1;
        var encodeType = EncodeType.Ansi;

        // iterate, starting past " SYMBOL"
        var i = 7;
        while (i < instr.Length)
            // Skip spaces
            if (instr[i] == ' ')
            {
                i++;
            }
            // Is this the character code?
            else if (nChar == -1 && instr[i] >= '0' && instr[i] <= '9')
            {
                // Hex or decimal?
                if (instr[i] == '0' && i < instr.Length - 1 && instr[i + 1] == 'x')
                {
                    i += 2;

                    nChar = 0;
                    for (; i < instr.Length && instr[i] != ' ' && instr[i] != '\\'; i++)
                        if (nChar < 0xFFFF)
                            nChar = nChar * 16 + HexToInt(instr[i]);
                }
                else
                {
                    nChar = 0;
                    for (; i < instr.Length && instr[i] != ' ' && instr[i] != '\\'; i++)
                        if (nChar < 0xFFFF)
                            nChar = nChar * 10 + DecToInt(instr[i]);
                }
            }
            // Instructions
            else if (instr[i] == '\\')
            {
                i++;
                if (i < instr.Length) ProcessSymbolFieldInstruction(dn, instr, ref i, ref encodeType);
            }
            else
            {
                i++;
            }

        // If no character code was specified, just bail
        if (nChar == -1) return null;

        // Otherwise, convert it to text
        ConvertSymbolCharValueToText(dn, nChar, encodeType);

        return dn.Xaml != null && dn.Xaml.Length > 0 ? dn : null;
    }

    private void ProcessSymbolFieldInstruction(DocumentNode dn, string instr, ref int i, ref EncodeType encodeType)
    {
        var iStart = 0;

        switch (instr[i++])
        {
            case 'a':
                encodeType = EncodeType.Ansi;
                break;
            case 'u':
                encodeType = EncodeType.Unicode;
                break;
            case 'j':
                encodeType = EncodeType.ShiftJis;
                break;
            case 'h':
                // linespacing instruction: ignore
                break;
            case 's':
                if (i < instr.Length && instr[i] == ' ')
                    i++;
                // font size in points, not half-points
                iStart = i;
                for (; i < instr.Length && instr[i] != ' '; i++)
                {
                }

                var ptString = instr.AsSpan(iStart, i - iStart);

                // Now convert number part
                var ret = true;
                double d = 0f;

                try
                {
                    d = double.Parse(ptString, CultureInfo.InvariantCulture);
                }
                catch (OverflowException)
                {
                    ret = false;
                }
                catch (FormatException)
                {
                    ret = false;
                }

                if (ret) dn.FormatState.FontSize = (long)(d * 2 + 0.5);
                break;
            case 'f':
                // Font Name
                if (i < instr.Length && instr[i] == ' ') i++;
                if (i < instr.Length && instr[i] == '"') i++;
                iStart = i;
                for (; i < instr.Length && instr[i] != '"'; i++)
                {
                }

                var name = instr[iStart..i];
                // Move past trailing double-quote
                i++;
                if (name != null && name.Length > 0)
                    dn.FormatState.Font = ConverterState.FontTable.DefineEntryByName(name);
                break;
        }
    }

    // Process image that create image node for generating Xaml Image control
    // Disable inlining to avoid loading System.Drawing.Bitmap without need
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void ProcessImage(FormatState formatState)
    {
        var contentType = formatState.ImageFormat switch
        {
            RtfImageFormat.Wmf or RtfImageFormat.Png => "image/png",
            RtfImageFormat.Jpeg => "image/jpeg",
            _ => string.Empty
        };
        var skipImage = formatState.ImageScaleWidth < 0 || formatState.ImageScaleHeight < 0;

        if (_wpfPayload != null && contentType != string.Empty && !skipImage)
        {
            // Get image part URI string and image binary steam to write Rtf image data
            // into the container of WpfPayload
            var imageStream = _wpfPayload.CreateImageStream(_imageCount, contentType, out var imagePartUriString);

            using (imageStream)
            {
                if (formatState.ImageFormat != RtfImageFormat.Wmf)
                {
                    // Write the image binary data on the container from Rtf image data
                    _lexer.WriteImageData(imageStream, formatState.IsImageDataBinary);
                }
                else
                {
                    // Read the windows metafile from the rtf content and then convert it
                    // to bitmap data then save it as PNG on the container image part
                    MemoryStream metafileStream = new();

                    using (metafileStream)
                    {
                        // Get Windows Metafile from rtf content
                        _lexer.WriteImageData(metafileStream, formatState.IsImageDataBinary);

                        metafileStream.Position = 0;

                        SystemDrawingHelper.SaveMetafileToImageStream(metafileStream, imageStream);
                    }
                }
            }

            // Increase the image count to generate the image source name
            _imageCount++;

            formatState.ImageSource = imagePartUriString;

            // Create the image document node
            DocumentNode dnImage = new(DocumentNodeType.dnImage)
            {
                FormatState = formatState
            };

            StringBuilder imageStringBuilder = new();

            // Add the xaml image element
            imageStringBuilder.Append("<Image ");

            // Add the xaml image width property
            imageStringBuilder.Append(" Width=\"");
            double width;
            if (formatState.ImageScaleWidth != 0)
                width = formatState.ImageWidth * (formatState.ImageScaleWidth / 100);
            else
                width = formatState.ImageWidth;
            imageStringBuilder.Append(width.ToString(CultureInfo.InvariantCulture));
            imageStringBuilder.Append('"');

            // Add the xaml image height property
            imageStringBuilder.Append(" Height=\"");
            var height = formatState.ImageHeight * (formatState.ImageScaleHeight / 100);
            if (formatState.ImageScaleHeight != 0)
                height = formatState.ImageHeight * (formatState.ImageScaleHeight / 100);
            else
                height = formatState.ImageHeight;
            imageStringBuilder.Append(height.ToString(CultureInfo.InvariantCulture));
            imageStringBuilder.Append('"');

            // Add the xaml image baseline offset property
            if (formatState.IncludeImageBaselineOffset)
            {
                var baselineOffset = height - formatState.ImageBaselineOffset;
                imageStringBuilder.Append(" TextBlock.BaselineOffset=\"");
                imageStringBuilder.Append(baselineOffset.ToString(CultureInfo.InvariantCulture));
                imageStringBuilder.Append('"');
            }

            // Add the xaml image stretch property
            imageStringBuilder.Append(" Stretch=\"Fill");
            imageStringBuilder.Append('"');


            // Add the xaml image close tag
            imageStringBuilder.Append('>');

            // Add the image source property as the complex property
            // This is for specifying BitmapImage.CacheOption as OnLoad instead of
            // the default OnDemand option.
            imageStringBuilder.Append("<Image.Source>");
            imageStringBuilder.Append("<BitmapImage ");
            imageStringBuilder.Append("UriSource=\"");
            imageStringBuilder.Append(imagePartUriString);
            imageStringBuilder.Append("\" ");
            imageStringBuilder.Append("CacheOption=\"OnLoad\" ");
            imageStringBuilder.Append("/>");
            imageStringBuilder.Append("</Image.Source>");
            imageStringBuilder.Append("</Image>");

            // Set Xaml for image element
            dnImage.Xaml = imageStringBuilder.ToString();

            // Insert the image document node to the document node array
            var dna = ConverterState.DocumentNodeArray;
            dna.Push(dnImage);
            dna.CloseAt(dna.Count - 1);
        }
        else
        {
            // Skip the image data if the image type is unknown or WpfPayload is null
            _lexer.AdvanceForImageData();
        }
    }

    private void ConvertSymbolCharValueToText(DocumentNode dn, int nChar, EncodeType encodeType)
    {
        switch (encodeType)
        {
            case EncodeType.Unicode:
                if (nChar < 0xFFFF) dn.AppendXamlEncoded(char.ToString((char)nChar));
                break;

            case EncodeType.ShiftJis:
                if (nChar < 0xFFFF)
                {
                    // NB: How to interpret this numeric value as Shift-JIS?
                    var ec = InternalEncoding.GetEncoding(932);
                    var nChars = nChar > 256 ? 2 : 1;
                    var ba = new byte[2];
                    if (nChars == 1)
                    {
                        ba[0] = (byte)nChar;
                    }
                    else
                    {
                        ba[0] = (byte)((nChar >> 8) & 0xFF);
                        ba[1] = (byte)(nChar & 0xFF);
                    }

                    dn.AppendXamlEncoded(ec.GetString(ba, 0, nChars));
                }

                break;

            default:
                if (nChar < 256)
                {
                    // Keep the byte char value as the unicode
                    var singleChar = (char)nChar;
                    dn.AppendXamlEncoded(new string(singleChar, 1));
                }

                break;
        }
    }

    internal void ProcessListText()
    {
        var dna = ConverterState.DocumentNodeArray;

        var ndnListText = dna.FindPending(DocumentNodeType.dnListText);
        if (ndnListText >= 0)
        {
            var dnListText = dna.EntryAt(ndnListText);
            dna.CloseAt(ndnListText);

            // If I didn't throw away a picture, need to actually test for content.
            var bWS = true;
            if (dnListText.HasMarkerContent)
            {
                bWS = false;
            }
            else
            {
                var nEnd = ndnListText + dnListText.ChildCount;
                for (var i = ndnListText + 1; bWS && i <= nEnd; i++)
                {
                    var dnText = dna.EntryAt(i);

                    if (!dnText.IsWhiteSpace) bWS = false;
                }
            }

            dna.CoalesceChildren(ConverterState, ndnListText);
            if (bWS) ConverterState.IsMarkerWhiteSpace = true;
            dnListText.Xaml = string.Empty;
            ConverterState.IsMarkerPresent = true;
        }
    }

    internal void ProcessShapeResult()
    {
        var dna = ConverterState.DocumentNodeArray;
        var nAt = dna.FindPending(DocumentNodeType.dnShape);

        if (nAt >= 0)
        {
            // Make sure any pending inlines are wrapped.
            var formatState = ConverterState.TopFormatState;
            if (formatState != null) WrapPendingInlineInParagraph(null, formatState);

            // No structures should leak out of a shape result
            dna.CloseAt(nAt);
        }
    }

    private void ProcessRtfDestination(FormatState fsCur)
    {
        var dna = ConverterState.DocumentNodeArray;
        int nAt;

        switch (fsCur.RtfDestination)
        {
            case RtfDestination.DestField:
                nAt = dna.FindUnmatched(DocumentNodeType.dnFieldBegin);
                if (nAt >= 0)
                {
                    DocumentNode dnEnd = new(DocumentNodeType.dnFieldEnd)
                    {
                        FormatState = new FormatState(fsCur),
                        IsPending = false
                    };
                    dna.Push(dnEnd);
                    dna.EntryAt(nAt).IsMatched = true;
                    ProcessField();
                }

                break;
            case RtfDestination.DestFieldInstruction:
            case RtfDestination.DestFieldPrivate:
            case RtfDestination.DestFieldResult:
                nAt = dna.FindUnmatched(DocumentNodeType.dnFieldBegin);
                if (nAt >= 0)
                {
                    DocumentNode dnEnd = new(DocumentNodeType.dnFieldEnd)
                    {
                        FormatState = new FormatState(fsCur),
                        IsPending = false
                    };
                    dna.Push(dnEnd);
                    dna.EntryAt(nAt).IsMatched = true;
                }

                break;

            // The DestShape destination is only to distinguish the case of leaving a shaperesult destination
            // when shapes were nested.  No processing is actually necessary here.
            case RtfDestination.DestShape:
                break;

            case RtfDestination.DestShapeResult:
                ProcessShapeResult();
                break;

            case RtfDestination.DestListText:
                ProcessListText();
                break;

            case RtfDestination.DestListLevel:
            {
                var listTableEntry = ConverterState.ListTable.CurrentEntry;
                if (listTableEntry != null)
                {
                    var listLevel = listTableEntry.Levels.CurrentEntry;
                    listLevel.FormatState = new FormatState(fsCur);
                }
            }
                break;

            case RtfDestination.DestListOverride:
                break;

            case RtfDestination.DestList:
                break;

            case RtfDestination.DestFontName:
                var entry = ConverterState.FontTable.CurrentEntry;
                if (entry != null)
                {
                    entry.IsNameSealed = true;
                    entry.IsPending = false;
                }

                break;

            case RtfDestination.DestFontTable:
                ConverterState.FontTable.MapFonts();
                break;
        }
    }

    internal void ProcessGroupEnd()
    {
        // Pop the state for this group.  Don't overpop if we are handed bad input
        if (ConverterState.RtfFormatStack.Count > 2)
        {
            var dna = ConverterState.DocumentNodeArray;
            var fsCur = ConverterState.PreviousTopFormatState(0);
            var fsNew = ConverterState.PreviousTopFormatState(1);

            // Various interesting actions are taken when the destination changes
            if (fsCur.RtfDestination != fsNew.RtfDestination)
            {
                ProcessRtfDestination(fsCur);
            }
            else if (fsNew.RtfDestination == RtfDestination.DestFontTable)
            {
                var entry = ConverterState.FontTable.CurrentEntry;
                entry?.IsPending = false;
            }

            ConverterState.RtfFormatStack.Pop();
            if (fsNew.CodePage == -1)
                _lexer.CodePage = ConverterState.CodePage;
            else
                _lexer.CodePage = fsNew.CodePage;

            // After seeing font table, setup default font for current state.
            if (fsCur.RtfDestination == RtfDestination.DestFontTable
                && ConverterState.DefaultFont >= 0)
                SelectFont(ConverterState.DefaultFont);

            // If we ever pop to a state without a default font, re-assert it.
            else if (fsCur.Font < 0 && ConverterState.DefaultFont >= 0) SelectFont(ConverterState.DefaultFont);
        }
    }

    internal void SelectFont(long nFont)
    {
        var formatState = ConverterState.TopFormatState;

        if (formatState == null) return;

        formatState.Font = nFont;
        var entry = ConverterState.FontTable.FindEntryByIndex((int)formatState.Font);
        if (entry != null)
        {
            if (entry.CodePage == -1)
                formatState.CodePage = ConverterState.CodePage;
            else
                formatState.CodePage = entry.CodePage;
            _lexer.CodePage = formatState.CodePage;
        }
    }

    internal void HandleControl(RtfToken token, RtfControlWordInfo controlWordInfo)
    {
        var formatState = ConverterState.TopFormatState;

        if (formatState == null) return;

        switch (controlWordInfo.Control)
        {
            case RtfControlWord.Ctrl_V:
                formatState.IsHidden = token.ToggleValue > 0;
                break;
            case RtfControlWord.Ctrl_DELETED:
                formatState.IsHidden = true;
                break;
            case RtfControlWord.Ctrl_B:
                formatState.Bold = token.ToggleValue > 0;
                break;
            case RtfControlWord.Ctrl_I:
                formatState.Italic = token.ToggleValue > 0;
                break;
            case RtfControlWord.Ctrl_IMPR:
                formatState.Engrave = token.ToggleValue > 0;
                break;
            case RtfControlWord.Ctrl_OUTL:
                formatState.Outline = token.ToggleValue > 0;
                break;
            case RtfControlWord.Ctrl_SHAD:
                formatState.Shadow = token.ToggleValue > 0;
                break;
            case RtfControlWord.Ctrl_SCAPS:
                formatState.SCaps = token.ToggleValue > 0;
                break;
            case RtfControlWord.Ctrl_FS:
                if (Validators.IsValidFontSize(token.Parameter))
                    formatState.FontSize = token.Parameter;
                break;
            case RtfControlWord.Ctrl_EXPND:
            case RtfControlWord.Ctrl_EXPNDTW:
                formatState.Expand = token.Parameter;
                break;
            case RtfControlWord.Ctrl_F:
                if (token.HasParameter)
                    if (formatState.RtfDestination == RtfDestination.DestFontTable)
                    {
                        ConverterState.FontTable.DefineEntry((int)token.Parameter);
                    }
                    else
                    {
                        SelectFont(token.Parameter);

                        // Setting font also sets current language in effect
                        if (formatState.FontSlot == FontSlot.DBCH)
                        {
                            if (formatState.LangFE > 0)
                                formatState.LangCur = formatState.LangFE;
                            else if (ConverterState.DefaultLangFE > 0)
                                formatState.LangCur = ConverterState.DefaultLangFE;
                        }
                        else
                        {
                            if (formatState.Lang > 0)
                                formatState.LangCur = formatState.Lang;
                            else if (ConverterState.DefaultLang > 0) formatState.LangCur = ConverterState.DefaultLang;
                        }
                    }

                break;
            case RtfControlWord.Ctrl_DBCH:
                formatState.FontSlot = FontSlot.DBCH;
                break;
            case RtfControlWord.Ctrl_LOCH:
                formatState.FontSlot = FontSlot.LOCH;
                break;
            case RtfControlWord.Ctrl_HICH:
                formatState.FontSlot = FontSlot.HICH;
                break;
            case RtfControlWord.Ctrl_LANG:
                formatState.Lang = token.Parameter;
                formatState.LangCur = token.Parameter;
                break;
            case RtfControlWord.Ctrl_LANGFE:
                formatState.LangFE = token.Parameter;
                break;
            case RtfControlWord.Ctrl_DEFLANG:
                ConverterState.DefaultLang = token.Parameter;
                break;
            case RtfControlWord.Ctrl_DEFLANGFE:
                ConverterState.DefaultLangFE = token.Parameter;
                break;
            case RtfControlWord.Ctrl_DEFF:
                ConverterState.DefaultFont = token.Parameter;
                break;
            case RtfControlWord.Ctrl_FNAME:
            {
                var previousFormatState = ConverterState.PreviousTopFormatState(1);
                if (previousFormatState.RtfDestination == RtfDestination.DestFontTable)
                {
                    formatState.RtfDestination = RtfDestination.DestFontName;
                    var entry = ConverterState.FontTable.CurrentEntry;
                    entry?.Name = null;
                }
            }
                break;
            case RtfControlWord.Ctrl_FCHARSET:
                if (formatState.RtfDestination == RtfDestination.DestFontTable) HandleFontTableTokens(token);
                break;
            case RtfControlWord.Ctrl_HIGHLIGHT:
                formatState.CB = token.Parameter;
                break;
            case RtfControlWord.Ctrl_CB:
                formatState.CB = token.Parameter;
                break;
            case RtfControlWord.Ctrl_CF:
                formatState.CF = token.Parameter;
                break;
            case RtfControlWord.Ctrl_SUB:
                formatState.Sub = token.FlagValue;
                if (formatState.Sub) formatState.Super = false;
                break;
            case RtfControlWord.Ctrl_SUPER:
                formatState.Super = token.FlagValue;
                if (formatState.Super) formatState.Sub = false;
                break;
            case RtfControlWord.Ctrl_NOSUPERSUB:
                formatState.Sub = false;
                formatState.Super = false;

                formatState.SuperOffset = 0;
                break;
            case RtfControlWord.Ctrl_UP:
                formatState.SuperOffset = token.Parameter;
                break;
            case RtfControlWord.Ctrl_ULC:
                // NB: underline color not implemented
                break;
            case RtfControlWord.Ctrl_UL:
            case RtfControlWord.Ctrl_ULD:
            case RtfControlWord.Ctrl_ULDASH:
            case RtfControlWord.Ctrl_ULDASHD:
            case RtfControlWord.Ctrl_ULDASHDD:
            case RtfControlWord.Ctrl_ULDB:
            case RtfControlWord.Ctrl_ULHAIR:
            case RtfControlWord.Ctrl_ULHWAVE:
            case RtfControlWord.Ctrl_ULLDASH:
            case RtfControlWord.Ctrl_ULTH:
            case RtfControlWord.Ctrl_ULTHD:
            case RtfControlWord.Ctrl_ULTHDASH:
            case RtfControlWord.Ctrl_ULTHDASHD:
            case RtfControlWord.Ctrl_ULTHDASHDD:
            case RtfControlWord.Ctrl_ULTHLDASH:
            case RtfControlWord.Ctrl_ULULDBWAVE:
            case RtfControlWord.Ctrl_ULWAVE:
            case RtfControlWord.Ctrl_ULW:
                formatState.UL = token.ToggleValue > 0 ? ULState.ULNormal : ULState.ULNone;
                break;
            case RtfControlWord.Ctrl_ULNONE:
                formatState.UL = ULState.ULNone;
                break;
            case RtfControlWord.Ctrl_STRIKE:
                formatState.Strike = token.ToggleValue > 0 ? StrikeState.StrikeNormal : StrikeState.StrikeNone;
                break;
            case RtfControlWord.Ctrl_STRIKED:
                formatState.Strike = token.ToggleValue > 0 ? StrikeState.StrikeDouble : StrikeState.StrikeNone;
                break;
            case RtfControlWord.Ctrl_PLAIN:
                formatState.SetCharDefaults();
                if (ConverterState.DefaultFont >= 0) SelectFont(ConverterState.DefaultFont);
                break;

            // Paragraph settings
            case RtfControlWord.Ctrl_PARD:
                formatState.SetParaDefaults();
                break;
            case RtfControlWord.Ctrl_SB:
                formatState.SB = token.Parameter;
                break;
            case RtfControlWord.Ctrl_SA:
                formatState.SA = token.Parameter;
                break;
            case RtfControlWord.Ctrl_FI:
                // Word first indent(\fiN) and Avalon TextIndent concept is the different.
                // So we ignore the negative first indent safely which can make the content invisible.
                // Word: \fi-200        -200    0   200
                //                              abc
                //                                  xyz
                // Word: \fi200         -200    0   200
                //                                  abc
                //                              xyz
                if (token.Parameter > 0) formatState.FI = token.Parameter;
                break;
            case RtfControlWord.Ctrl_LIN:
                // We ignore \lin and do RTL fixup on margins outselves.
                // formatState.LI = token.Parameter;
                break;
            case RtfControlWord.Ctrl_LI:
                formatState.LI = token.Parameter;
                break;
            case RtfControlWord.Ctrl_RIN:
                // We ignore \rin and do RTL fixup on margins outselves.
                // formatState.RI = token.Parameter;
                break;
            case RtfControlWord.Ctrl_RI:
                formatState.RI = token.Parameter;
                break;
            case RtfControlWord.Ctrl_QC:
                formatState.HAlign = HAlign.AlignCenter;
                break;
            case RtfControlWord.Ctrl_QJ:
                formatState.HAlign = HAlign.AlignJustify;
                break;
            case RtfControlWord.Ctrl_QL:
                formatState.HAlign = HAlign.AlignLeft;
                break;
            case RtfControlWord.Ctrl_QR:
                formatState.HAlign = HAlign.AlignRight;
                break;
            case RtfControlWord.Ctrl_CFPAT:
                formatState.CFPara = token.Parameter;
                break;
            case RtfControlWord.Ctrl_SHADING:
                // Shading of the CFPAT color, in 100's of a percent.
                formatState.ParaShading = token.Parameter;
                break;
            case RtfControlWord.Ctrl_CBPAT:
                formatState.CBPara = token.Parameter;
                break;
            case RtfControlWord.Ctrl_SL:
                formatState.SL = token.Parameter;
                break;
            case RtfControlWord.Ctrl_SLMULT:
                formatState.SLMult = token.ToggleValue > 0;
                break;

            // Special text
            case RtfControlWord.Ctrl_LINE:
                ProcessHardLine(token, formatState);
                break;

            // LTR-RTL stuff
            case RtfControlWord.Ctrl_LTRCH:
                formatState.DirChar = DirState.DirLTR;
                break;
            case RtfControlWord.Ctrl_LTRPAR:
            case RtfControlWord.Ctrl_LTRDOC:
            case RtfControlWord.Ctrl_LTRSECT:
                formatState.DirPara = DirState.DirLTR;
                break;
            case RtfControlWord.Ctrl_RTLCH:
                formatState.DirChar = DirState.DirRTL;
                break;
            case RtfControlWord.Ctrl_RTLPAR:
            case RtfControlWord.Ctrl_RTLDOC:
            case RtfControlWord.Ctrl_RTLSECT:
                formatState.DirPara = DirState.DirRTL;
                // RTF defaults paragraph alignment to left for both RTL and LTR paragraphs, but
                // Avalon switches the default.  Hard-code the alignment here when dealing with RTL
                // paragraphs so that the distinction doesn't result in different defaults.
                if (formatState.HAlign == HAlign.AlignDefault) formatState.HAlign = HAlign.AlignLeft;
                break;
            case RtfControlWord.Ctrl_LTRMARK:
                ProcessText(new string('\x200e', 1));
                break;
            case RtfControlWord.Ctrl_RTLMARK:
                ProcessText(new string('\x200f', 1));
                break;

            // Structure output
            case RtfControlWord.Ctrl_PAR:
            case RtfControlWord.Ctrl_SECT:
                HandlePara(token, formatState);
                break;

            case RtfControlWord.Ctrl_PAGE:
                HandlePage(token, formatState);
                break;

            // Table Tokens
            case RtfControlWord.Ctrl_CELL:
            case RtfControlWord.Ctrl_NESTCELL:
            case RtfControlWord.Ctrl_ROW:
            case RtfControlWord.Ctrl_TROWD:
            case RtfControlWord.Ctrl_NESTROW:
            case RtfControlWord.Ctrl_NESTTABLEPROPS:
                HandleTableTokens(token, formatState);
                break;

            // Table property tokens
            case RtfControlWord.Ctrl_TRGAPH:
            case RtfControlWord.Ctrl_TRLEFT:
            case RtfControlWord.Ctrl_TRQC:
            case RtfControlWord.Ctrl_TRQL:
            case RtfControlWord.Ctrl_TRQR:
            case RtfControlWord.Ctrl_TRPADDL:
            case RtfControlWord.Ctrl_TRPADDR:
            case RtfControlWord.Ctrl_TRPADDB:
            case RtfControlWord.Ctrl_TRPADDT:
            case RtfControlWord.Ctrl_TRPADDFL:
            case RtfControlWord.Ctrl_TRPADDFT:
            case RtfControlWord.Ctrl_TRPADDFB:
            case RtfControlWord.Ctrl_TRPADDFR:
            case RtfControlWord.Ctrl_TRFTSWIDTH:
            case RtfControlWord.Ctrl_TRFTSWIDTHB:
            case RtfControlWord.Ctrl_TRFTSWIDTHA:
            case RtfControlWord.Ctrl_TRWWIDTH:
            case RtfControlWord.Ctrl_TRWWIDTHB:
            case RtfControlWord.Ctrl_TRWWIDTHA:
            case RtfControlWord.Ctrl_TRAUTOFIT:
            case RtfControlWord.Ctrl_CLWWIDTH:
            case RtfControlWord.Ctrl_CLFTSWIDTH:
            case RtfControlWord.Ctrl_TRBRDRT:
            case RtfControlWord.Ctrl_TRBRDRB:
            case RtfControlWord.Ctrl_TRBRDRR:
            case RtfControlWord.Ctrl_TRBRDRL:
            case RtfControlWord.Ctrl_TRBRDRV:
            case RtfControlWord.Ctrl_TRBRDRH:
            case RtfControlWord.Ctrl_CLVERTALT:
            case RtfControlWord.Ctrl_CLVERTALB:
            case RtfControlWord.Ctrl_CLVERTALC:
            case RtfControlWord.Ctrl_CLSHDRAWNIL:
            case RtfControlWord.Ctrl_CLSHDNG:
            case RtfControlWord.Ctrl_CLBRDRB:
            case RtfControlWord.Ctrl_CLBRDRR:
            case RtfControlWord.Ctrl_CLBRDRT:
            case RtfControlWord.Ctrl_CLBRDRL:
            case RtfControlWord.Ctrl_CLCBPAT:
            case RtfControlWord.Ctrl_CLCFPAT:
            case RtfControlWord.Ctrl_CLPADL:
            case RtfControlWord.Ctrl_CLPADFL:
            case RtfControlWord.Ctrl_CLPADR:
            case RtfControlWord.Ctrl_CLPADFR:
            case RtfControlWord.Ctrl_CLPADT:
            case RtfControlWord.Ctrl_CLPADFT:
            case RtfControlWord.Ctrl_CLPADB:
            case RtfControlWord.Ctrl_CLPADFB:
            case RtfControlWord.Ctrl_CELLX:
            case RtfControlWord.Ctrl_BRDRART:
            case RtfControlWord.Ctrl_BRDRB:
            case RtfControlWord.Ctrl_BRDRNIL:
            case RtfControlWord.Ctrl_BRDRNONE:
            case RtfControlWord.Ctrl_BRDRTBL:
            case RtfControlWord.Ctrl_BRDRBAR:
            case RtfControlWord.Ctrl_BRDRBTW:
            case RtfControlWord.Ctrl_BRDRCF:
            case RtfControlWord.Ctrl_BRDRDASH:
            case RtfControlWord.Ctrl_BRDRDASHD:
            case RtfControlWord.Ctrl_BRDRDASHDD:
            case RtfControlWord.Ctrl_BRDRDASHDOTSTR:
            case RtfControlWord.Ctrl_BRDRDASHSM:
            case RtfControlWord.Ctrl_BRDRDB:
            case RtfControlWord.Ctrl_BRDRDOT:
            case RtfControlWord.Ctrl_BRDREMBOSS:
            case RtfControlWord.Ctrl_BRDRENGRAVE:
            case RtfControlWord.Ctrl_BRDRFRAME:
            case RtfControlWord.Ctrl_BRDRHAIR:
            case RtfControlWord.Ctrl_BRDRINSET:
            case RtfControlWord.Ctrl_BRDRL:
            case RtfControlWord.Ctrl_BRDROUTSET:
            case RtfControlWord.Ctrl_BRDRR:
            case RtfControlWord.Ctrl_BRDRS:
            case RtfControlWord.Ctrl_BRDRSH:
            case RtfControlWord.Ctrl_BRDRT:
            case RtfControlWord.Ctrl_BRDRTH:
            case RtfControlWord.Ctrl_BRDRTHTNLG:
            case RtfControlWord.Ctrl_BRDRTHTNMG:
            case RtfControlWord.Ctrl_BRDRTHTNSG:
            case RtfControlWord.Ctrl_BRDRTNTHLG:
            case RtfControlWord.Ctrl_BRDRTNTHMG:
            case RtfControlWord.Ctrl_BRDRTNTHSG:
            case RtfControlWord.Ctrl_BRDRTNTHTNLG:
            case RtfControlWord.Ctrl_BRDRTNTHTNMG:
            case RtfControlWord.Ctrl_BRDRTNTHTNSG:
            case RtfControlWord.Ctrl_BRDRTRIPLE:
            case RtfControlWord.Ctrl_BRDRW:
            case RtfControlWord.Ctrl_BRDRWAVY:
            case RtfControlWord.Ctrl_BRDRWAVYDB:
            case RtfControlWord.Ctrl_BRSP:
            case RtfControlWord.Ctrl_BOX:
            case RtfControlWord.Ctrl_RTLROW:
            case RtfControlWord.Ctrl_LTRROW:
            case RtfControlWord.Ctrl_TRSPDB:
            case RtfControlWord.Ctrl_TRSPDFB:
            case RtfControlWord.Ctrl_TRSPDFL:
            case RtfControlWord.Ctrl_TRSPDFR:
            case RtfControlWord.Ctrl_TRSPDFT:
            case RtfControlWord.Ctrl_TRSPDL:
            case RtfControlWord.Ctrl_TRSPDR:
            case RtfControlWord.Ctrl_TRSPDT:
            case RtfControlWord.Ctrl_CLMGF:
            case RtfControlWord.Ctrl_CLMRG:
            case RtfControlWord.Ctrl_CLVMGF:
            case RtfControlWord.Ctrl_CLVMRG:
                HandleTableProperties(token, formatState);
                break;

            // Symbols
            case RtfControlWord.Ctrl_TAB:
                ProcessText("\t");
                break;
            case RtfControlWord.Ctrl_EMDASH:
                ProcessText("\x2014");
                break;
            case RtfControlWord.Ctrl_ENDASH:
                ProcessText("\x2013");
                break;
            case RtfControlWord.Ctrl_EMSPACE:
                ProcessText("\x2003");
                break;
            case RtfControlWord.Ctrl_ENSPACE:
                ProcessText("\x2002");
                break;
            case RtfControlWord.Ctrl_QMSPACE:
                ProcessText("\x2005");
                break;
            case RtfControlWord.Ctrl_BULLET:
                ProcessText("\x2022"); // Unicode bullet
                break;
            case RtfControlWord.Ctrl_LQUOTE:
                ProcessText("\x2018");
                break;
            case RtfControlWord.Ctrl_RQUOTE:
                ProcessText("\x2019");
                break;
            case RtfControlWord.Ctrl_LDBLQUOTE:
                ProcessText("\x201c");
                break;
            case RtfControlWord.Ctrl_RDBLQUOTE:
                ProcessText("\x201d");
                break;
            case RtfControlWord.Ctrl_ZWJ: // zero-width-joiner
                ProcessText("\x200d");
                break;
            case RtfControlWord.Ctrl_ZWNJ: // zero-width-non-joiner
                ProcessText("\x200c");
                break;

            case RtfControlWord.Ctrl_ANSICPG:
                // This is just a hint for RTF output roundtripping - ignore.
                break;

            // CodePage Tokens
            case RtfControlWord.Ctrl_ANSI:
            case RtfControlWord.Ctrl_MAC:
            case RtfControlWord.Ctrl_PC:
            case RtfControlWord.Ctrl_PCA:
            case RtfControlWord.Ctrl_UPR:
            case RtfControlWord.Ctrl_UD:
            case RtfControlWord.Ctrl_UC:
                HandleCodePageTokens(token, formatState);
                break;
            case RtfControlWord.Ctrl_U:
                HandleCodePageTokens(token, formatState);
                _lexer.AdvanceForUnicode(formatState.UnicodeSkip);
                break;

            // Field (hyperlink) commands
            case RtfControlWord.Ctrl_FIELD:
            case RtfControlWord.Ctrl_FLDRSLT:
            case RtfControlWord.Ctrl_FLDINST:
            case RtfControlWord.Ctrl_FLDPRIV:
                HandleFieldTokens(token, formatState);
                break;

            // Structure commands
            case RtfControlWord.Ctrl_ILVL:
                formatState.ILVL = token.Parameter;
                break;
            case RtfControlWord.Ctrl_INTBL:
                formatState.IsInTable = token.FlagValue;
                break;

            case RtfControlWord.Ctrl_LS:
                if (formatState.RtfDestination == RtfDestination.DestListOverride)
                    HandleListTokens(token, formatState);
                else
                    formatState.ILS = token.Parameter;
                break;

            case RtfControlWord.Ctrl_ITAP:
                formatState.ITAP = token.Parameter;
                break;

            // Other special parsing commands
            case RtfControlWord.Ctrl_BIN:
                HandleBinControl(token, formatState);
                break;

            // List Table commands
            case RtfControlWord.Ctrl_LIST:
            case RtfControlWord.Ctrl_LISTTEMPLATEID:
            case RtfControlWord.Ctrl_LISTHYBRID:
            case RtfControlWord.Ctrl_LISTSIMPLE:
            case RtfControlWord.Ctrl_LISTLEVEL:
            case RtfControlWord.Ctrl_LISTTEXT:
            case RtfControlWord.Ctrl_LEVELNFC:
            case RtfControlWord.Ctrl_LEVELNFCN:
            case RtfControlWord.Ctrl_LEVELJC:
            case RtfControlWord.Ctrl_LEVELJCN:
            case RtfControlWord.Ctrl_LEVELFOLLOW:
            case RtfControlWord.Ctrl_LEVELSTARTAT:
            case RtfControlWord.Ctrl_LEVELSPACE:
            case RtfControlWord.Ctrl_LEVELINDENT:
            case RtfControlWord.Ctrl_LEVELTEXT:
            case RtfControlWord.Ctrl_LEVELTEMPLATEID:
            case RtfControlWord.Ctrl_LISTID:
            case RtfControlWord.Ctrl_LEVELNUMBERS:
            case RtfControlWord.Ctrl_LISTOVERRIDE:
                HandleListTokens(token, formatState);
                break;

            case RtfControlWord.Ctrl_LISTPICTURE:
                formatState.RtfDestination = RtfDestination.DestListPicture;
                break;

            // Old-style list info
            case RtfControlWord.Ctrl_PNLVL:
            case RtfControlWord.Ctrl_PNLVLBLT:
            case RtfControlWord.Ctrl_PNLVLBODY:
            case RtfControlWord.Ctrl_PNLVLCONT:
            case RtfControlWord.Ctrl_PNCARD:
            case RtfControlWord.Ctrl_PNDEC:
            case RtfControlWord.Ctrl_PNUCLTR:
            case RtfControlWord.Ctrl_PNUCRM:
            case RtfControlWord.Ctrl_PNLCLTR:
            case RtfControlWord.Ctrl_PNLCRM:
            case RtfControlWord.Ctrl_PNORD:
            case RtfControlWord.Ctrl_PNORDT:
            case RtfControlWord.Ctrl_PNBIDIA:
            case RtfControlWord.Ctrl_PNBIDIB:
            case RtfControlWord.Ctrl_PN:
            case RtfControlWord.Ctrl_PNTXTA:
            case RtfControlWord.Ctrl_PNTXTB:
            case RtfControlWord.Ctrl_PNTEXT:
            case RtfControlWord.Ctrl_PNSTART:
                HandleOldListTokens(token, formatState);
                break;

            // Shapes (we only read down-level info)
            case RtfControlWord.Ctrl_DO:
            case RtfControlWord.Ctrl_SHPRSLT:
            case RtfControlWord.Ctrl_DPTXBXTEXT:
            case RtfControlWord.Ctrl_SHPPICT:
            case RtfControlWord.Ctrl_NONSHPPICT:
                HandleShapeTokens(token, formatState);
                break;

            // Document tables
            case RtfControlWord.Ctrl_FONTTBL:
                formatState.RtfDestination = RtfDestination.DestFontTable;
                break;

            case RtfControlWord.Ctrl_COLORTBL:
                formatState.RtfDestination = RtfDestination.DestColorTable;
                break;

            case RtfControlWord.Ctrl_LISTTABLE:
                formatState.RtfDestination = RtfDestination.DestListTable;
                break;

            case RtfControlWord.Ctrl_LISTOVERRIDETABLE:
                formatState.RtfDestination = RtfDestination.DestListOverrideTable;
                break;

            case RtfControlWord.Ctrl_RED:
                if (formatState.RtfDestination == RtfDestination.DestColorTable)
                    ConverterState.ColorTable.NewRed = (byte)token.Parameter;
                break;
            case RtfControlWord.Ctrl_GREEN:
                if (formatState.RtfDestination == RtfDestination.DestColorTable)
                    ConverterState.ColorTable.NewGreen = (byte)token.Parameter;
                break;
            case RtfControlWord.Ctrl_BLUE:
                if (formatState.RtfDestination == RtfDestination.DestColorTable)
                    ConverterState.ColorTable.NewBlue = (byte)token.Parameter;
                break;
            case RtfControlWord.Ctrl_SHPINST:
                formatState.RtfDestination = RtfDestination.DestShapeInstruction;
                break;
            case RtfControlWord.Ctrl_PICT:
            {
                var previousFormatState = ConverterState.PreviousTopFormatState(1);

                // Filter the redundant picture or list picture
                if (previousFormatState.RtfDestination is RtfDestination.DestShapePicture or
                    RtfDestination.DestShapeInstruction or
                    not RtfDestination.DestNoneShapePicture and
                    not RtfDestination.DestShape and
                    not RtfDestination.DestListPicture)
                    formatState.RtfDestination = RtfDestination.DestPicture;
            }
                break;
            case RtfControlWord.Ctrl_PNGBLIP:
                if (formatState.RtfDestination == RtfDestination.DestPicture)
                    formatState.ImageFormat = RtfImageFormat.Png;
                break;
            case RtfControlWord.Ctrl_JPEGBLIP:
                if (formatState.RtfDestination == RtfDestination.DestPicture)
                    formatState.ImageFormat = RtfImageFormat.Jpeg;
                break;
            case RtfControlWord.Ctrl_WMETAFILE:
                if (formatState.RtfDestination == RtfDestination.DestPicture)
                    formatState.ImageFormat = RtfImageFormat.Wmf;
                break;
            case RtfControlWord.Ctrl_DN:
                if (formatState.RtfDestination == RtfDestination.DestPicture)
                {
                    // DN comes in half points
                    formatState.ImageBaselineOffset = Converters.HalfPointToPositivePx(token.Parameter);
                    formatState.IncludeImageBaselineOffset = true;
                }

                break;
            case RtfControlWord.Ctrl_PICHGOAL:
                if (formatState.RtfDestination == RtfDestination.DestPicture)
                    formatState.ImageHeight = Converters.TwipToPositivePx(token.Parameter);
                break;
            case RtfControlWord.Ctrl_PICWGOAL:
                if (formatState.RtfDestination == RtfDestination.DestPicture)
                    formatState.ImageWidth = Converters.TwipToPositivePx(token.Parameter);
                break;
            case RtfControlWord.Ctrl_PICSCALEX:
                if (formatState.RtfDestination == RtfDestination.DestPicture)
                    formatState.ImageScaleWidth = token.Parameter;
                break;
            case RtfControlWord.Ctrl_PICSCALEY:
                if (formatState.RtfDestination == RtfDestination.DestPicture)
                    formatState.ImageScaleHeight = token.Parameter;
                break;
        }
    }

    internal void ProcessText(RtfToken token)
    {
        var fs = ConverterState.TopFormatState;
        if (fs.IsHidden) return;

        switch (fs.RtfDestination)
        {
            case RtfDestination.DestFieldResult:
            case RtfDestination.DestShapeResult:
            case RtfDestination.DestNormal:
            case RtfDestination.DestListText:
                HandleNormalText(token.Text, fs);
                break;
            case RtfDestination.DestFontTable:
            case RtfDestination.DestFontName:
                ProcessFontTableText(token);
                break;
            case RtfDestination.DestColorTable:
                ProcessColorTableText(token);
                break;
            case RtfDestination.DestField:
            case RtfDestination.DestFieldInstruction:
            case RtfDestination.DestFieldPrivate:
                ProcessFieldText(token);
                break;
        }
    }

    internal void ProcessTextSymbol(RtfToken token)
    {
        // Quoted control character (be generous) - should be limited to "'-*;\_{|}~"

        if (token.Text.Length == 0) return;

        // Set token text with the quoted control character
        SetTokenTextWithControlCharacter(token);

        switch (ConverterState.TopFormatState.RtfDestination)
        {
            case RtfDestination.DestNormal:
            case RtfDestination.DestFieldResult:
            case RtfDestination.DestShapeResult:
            case RtfDestination.DestListText:
                HandleNormalText(token.Text, ConverterState.TopFormatState);
                break;
            case RtfDestination.DestFontTable:
                ProcessFontTableText(token);
                break;
            case RtfDestination.DestColorTable:
                ProcessColorTableText(token);
                break;
            case RtfDestination.DestField:
            case RtfDestination.DestFieldInstruction:
            case RtfDestination.DestFieldPrivate:
                ProcessFieldText(token);
                break;
        }
    }

    internal void HandleBinControl(RtfToken token, FormatState formatState)
    {
        if (token.Parameter > 0)
        {
            if (formatState.RtfDestination == RtfDestination.DestPicture)
                formatState.IsImageDataBinary = true;
            else
                _lexer.AdvanceForBinary((int)token.Parameter);
        }
    }

    internal void HandlePara(RtfToken token, FormatState formatState)
    {
        // Ignore \par in other destinations
        if (!formatState.IsContentDestination || formatState.IsHidden) return;

        // Arrival of paragraph tag allows us to rationalize structure information.
        // Various tags have told us things about this paragraph:
        //        \INTBL:        Paragraph is inside a table cell.
        //        \ITAP{N}:    Nesting level for table.  Note that I may not have yet
        //                    seen any tags that start the nested table.
        //        \LS{N}:        Listtable override index.  Any value indicates this paragraph
        //                    is in a list.
        //        \ILVL:        Nesting level for list.

        // If we're in a throw-away destination, just return.
        HandleParagraphFromText(formatState);

        // Make sure proper number of tables are open to reflect this paragraphs nest level
        HandleTableNesting(formatState);

        // Now handle lists, which always behave as if they are inside tables.
        HandleListNesting(formatState);
    }

    internal void WrapPendingInlineInParagraph(RtfToken token, FormatState formatState)
    {
        // Ignore \par in other destinations
        if (!formatState.IsContentDestination || formatState.IsHidden) return;

        // Only treat \page as \par if there is already some inline content.  In normal cases,
        // (e.g. Word output) a page break comes between paragraphs and we don't want to emit
        // anything extra in that case.
        var dna = ConverterState.DocumentNodeArray;
        DocumentNode dn;

        // Insert the paragraph before any text or inline nodes at the top of the stack.
        var nNoOpValue = dna.Count;
        var nInsertAt = dna.Count; // Default insertion location
        for (; nInsertAt > 0; nInsertAt--)
        {
            dn = dna.EntryAt(nInsertAt - 1);
            if (!dn.IsInline || dn.ClosedParent != null || !dn.IsMatched) break;
            // If we only have listtext on the stack, don't force a para.
            if (dn.Type == DocumentNodeType.dnListText && !dn.IsPending
                                                       && nInsertAt + dn.ChildCount == dna.Count)
                nNoOpValue = nInsertAt - 1;
        }

        // If there are no inline nodes, don't generate extra content.
        if (nInsertAt == nNoOpValue) return;

        // Otherwise, just treat as paragraph mark
        HandlePara(token, formatState);
    }

    internal void HandlePage(RtfToken token, FormatState formatState)
    {
        WrapPendingInlineInParagraph(token, formatState);
    }

    internal void HandleParagraphFromText(FormatState formatState)
    {
        var dna = ConverterState.DocumentNodeArray;
        DocumentNode dn;

        // Insert the paragraph before any text or inline nodes at the top of the stack.
        var nInsertAt = dna.Count; // Default insertion location
        for (; nInsertAt > 0; nInsertAt--)
        {
            dn = dna.EntryAt(nInsertAt - 1);
            if (!dn.IsInline
                || (dn.ClosedParent != null && !dn.ClosedParent.IsInline)
                || !dn.IsMatched)
                break;
        }

        dn = new DocumentNode(DocumentNodeType.dnParagraph)
        {
            FormatState = new FormatState(formatState)
        };
        dn.ConstrainFontPropagation(formatState);
        dna.InsertNode(nInsertAt, dn);

        // Now close immediately.
        dna.CloseAt(nInsertAt);
        dna.CoalesceOnlyChildren(ConverterState, nInsertAt);
    }

    internal void WrapInlineInParagraph(int nInsertAt, int nChildren)
    {
        var dna = ConverterState.DocumentNodeArray;

        Debug.Assert(nInsertAt >= 0 && nChildren > 0 && nInsertAt + nChildren - 1 < dna.Count);

        var dnChild = dna.EntryAt(nInsertAt + nChildren - 1);
        DocumentNode dn = new(DocumentNodeType.dnParagraph)
        {
            FormatState = new FormatState(dnChild.FormatState)
        };
        dn.ConstrainFontPropagation(dn.FormatState);

        DocumentNode dnParent = null;

        // Parent shouldn't be the child of new inserted document node
        // to avoid the infinite loop on InsertChildAt()
        if (dnChild.ClosedParent != null
            && dnChild.ClosedParent.Index < nInsertAt
            && dnChild.ClosedParent.Index > nInsertAt + nChildren - 1)
            dnParent = dnChild.ClosedParent;

        dna.InsertChildAt(dnParent, dn, nInsertAt, nChildren);
        dna.CoalesceOnlyChildren(ConverterState, nInsertAt);
    }

    internal void ProcessPendingTextAtRowEnd()
    {
        var dna = ConverterState.DocumentNodeArray;

        // Remove any pending inline content before closing the row.
        var nExcise = 0;
        for (var i = dna.Count - 1; i >= 0; i--)
        {
            var dn = dna.EntryAt(i);

            if (dn.IsInline && dn.ClosedParent == null)
                nExcise++;
            else
                break;
        }

        if (nExcise > 0) dna.Excise(dna.Count - nExcise, nExcise);
    }

    internal void HandleTableTokens(RtfToken token, FormatState formatState)
    {
        var fsCur = ConverterState.PreviousTopFormatState(0);
        var fsOld = ConverterState.PreviousTopFormatState(1);
        if (fsCur == null || fsOld == null) return;

        // Propagate current destination into nested table props destination keyword
        if (token.RtfControlWordInfo.Control == RtfControlWord.Ctrl_NESTTABLEPROPS)
            fsCur.RtfDestination = fsOld.RtfDestination;

        if (!formatState.IsContentDestination) return;

        var dna = ConverterState.DocumentNodeArray;
        int nCellAt;
        var bOldHide = formatState.IsHidden;

        switch (token.RtfControlWordInfo.Control)
        {
            case RtfControlWord.Ctrl_CELL:
                // Force a paragraph
                // Set intbl and itap values, then use paragraph code.
                formatState.IsInTable = true;
                formatState.ITAP = 1;
                formatState.IsHidden = false;
                HandlePara(token, formatState);
                formatState.IsHidden = bOldHide;
                nCellAt = dna.FindPending(DocumentNodeType.dnCell);
                if (nCellAt >= 0) dna.CloseAt(nCellAt);
                // Don't coalesce cell tag itself, since I might not have yet read the properties
                // I need for writing out the cell attributes.
                // Actually, even paragraph tags inside cell needs to have table info.
                // dna.CoalesceOnlyChildren(_converterState, nCellAt);
                break;

            case RtfControlWord.Ctrl_NESTCELL:
                // Force a paragraph out.
                formatState.IsHidden = false;
                HandlePara(token, formatState);
                formatState.IsHidden = bOldHide;

                // If we encounter an open row before an open cell, we need to open a new cell.
                // Or if we only have one level of table currently open.
                var nOpenCells = dna.CountOpenCells();
                var scope = dna.GetTableScope();

                if (scope != DocumentNodeType.dnCell || nOpenCells < 2) HandlePara(token, formatState);

                // Now close the currently open cell
                nCellAt = dna.FindPending(DocumentNodeType.dnCell);
                if (nCellAt >= 0) dna.CloseAt(nCellAt);
                // Don't coalesce cell tag itself, since I might not have yet read the properties
                // I need for writing out the cell attributes.
                // Actually, even paragraph tags inside cell needs to have table info.
                // dna.CoalesceOnlyChildren(_converterState, nCellAt);
                break;

            case RtfControlWord.Ctrl_TROWD:
                formatState.IsHidden = false;
                formatState.SetRowDefaults();
                formatState.IsHidden = bOldHide;
                break;

            case RtfControlWord.Ctrl_ROW:
            case RtfControlWord.Ctrl_NESTROW:
                // Word puts out \row properties both before and after the cell contents.
                // \nestrow properties are only put out *after* the cell contents.
                formatState.IsHidden = false;
                var nRowAt = dna.FindPending(DocumentNodeType.dnRow);
                if (nRowAt >= 0)
                {
                    var dnRow = dna.EntryAt(nRowAt);
                    if (formatState.RowFormat != null)
                    {
                        dnRow.FormatState.RowFormat = new RowFormat(formatState.RowFormat);
                        dnRow.FormatState.RowFormat.CanonicalizeWidthsFromRTF();

                        // Also cache the row information in the table node
                        var nTable = dna.FindPendingFrom(DocumentNodeType.dnTable, nRowAt - 1, -1);
                        if (nTable >= 0)
                        {
                            var dnTable = dna.EntryAt(nTable);
                            if (!dnTable.FormatState.HasRowFormat)
                                dnTable.FormatState.RowFormat = dnRow.FormatState.RowFormat;
                        }
                    }

                    // Anomalous, but possible for illegal content.
                    ProcessPendingTextAtRowEnd();

                    dna.CloseAt(nRowAt);

                    // Don't coalesce - I need to examine all cells before writing things out
                    // dna.CoalesceChildren(_converterState, nRowAt);
                }

                formatState.IsHidden = bOldHide;
                break;

            case RtfControlWord.Ctrl_NESTTABLEPROPS:
                // Handled above.
                break;
        }
    }

    internal ListOverride GetControllingListOverride()
    {
        var lt = ConverterState.ListTable;
        var lot = ConverterState.ListOverrideTable;
        var formats = ConverterState.RtfFormatStack;

        for (var i = formats.Count - 1; i >= 0; i--)
        {
            var fs = formats.EntryAt(i);

            if (fs.RtfDestination == RtfDestination.DestListOverride) return lot.CurrentEntry;

            if (fs.RtfDestination == RtfDestination.DestListTable) return null;
        }

        return null;
    }

    internal ListLevelTable GetControllingLevelTable()
    {
        var lt = ConverterState.ListTable;
        var lot = ConverterState.ListOverrideTable;
        var formats = ConverterState.RtfFormatStack;

        for (var i = formats.Count - 1; i >= 0; i--)
        {
            var fs = formats.EntryAt(i);

            if (fs.RtfDestination == RtfDestination.DestListOverride)
            {
                var lo = lot.CurrentEntry;

                lo.Levels ??= new ListLevelTable();
                return lo.Levels;
            }

            if (fs.RtfDestination == RtfDestination.DestListTable)
            {
                var lte = lt.CurrentEntry;

                if (lte != null) return lte.Levels;
            }
        }

        return null;
    }

    internal void HandleListTokens(RtfToken token, FormatState formatState)
    {
        var listTable = ConverterState.ListTable;
        var listOverrideTable = ConverterState.ListOverrideTable;

        var fsCur = ConverterState.PreviousTopFormatState(0);
        var fsOld = ConverterState.PreviousTopFormatState(1);
        if (fsCur == null || fsOld == null) return;

        switch (token.RtfControlWordInfo.Control)
        {
            case RtfControlWord.Ctrl_LIST:
                if (formatState.RtfDestination == RtfDestination.DestListTable)
                {
                    var listTableEntry = listTable.AddEntry();
                }

                break;

            case RtfControlWord.Ctrl_LISTTEMPLATEID:
            {
                var listTableEntry = listTable.CurrentEntry;
                listTableEntry?.TemplateID = token.Parameter;
            }
                break;

            case RtfControlWord.Ctrl_LISTHYBRID:
            case RtfControlWord.Ctrl_LISTSIMPLE:
            {
                var listTableEntry = listTable.CurrentEntry;
                listTableEntry?.Simple = token.RtfControlWordInfo.Control == RtfControlWord.Ctrl_LISTSIMPLE;
            }
                break;

            case RtfControlWord.Ctrl_LISTLEVEL:
            {
                formatState.RtfDestination = RtfDestination.DestListLevel;
                var levels = GetControllingLevelTable();
                if (levels != null)
                {
                    var listLevel = levels.AddEntry();
                }
            }
                break;

            case RtfControlWord.Ctrl_LISTTEXT:
                if (fsOld.IsContentDestination || formatState.IsHidden)
                {
                    formatState.RtfDestination = RtfDestination.DestListText;
                    var dna = ConverterState.DocumentNodeArray;
                    DocumentNode dnl = new(DocumentNodeType.dnListText)
                    {
                        FormatState = new FormatState(formatState)
                    };
                    dna.Push(dnl);
                }

                break;

            case RtfControlWord.Ctrl_LEVELNFC:
            case RtfControlWord.Ctrl_LEVELNFCN:
            {
                var levels = GetControllingLevelTable();
                if (levels != null)
                {
                    var listLevel = levels.CurrentEntry;
                    listLevel?.Marker = (MarkerStyle)token.Parameter;
                }
            }
                break;
            case RtfControlWord.Ctrl_LEVELJC:
            case RtfControlWord.Ctrl_LEVELJCN:
                // NB: Marker alignment not supported in XAML.
                break;

            case RtfControlWord.Ctrl_LEVELFOLLOW:
                break;

            case RtfControlWord.Ctrl_LEVELSTARTAT:
            {
                var levels = GetControllingLevelTable();
                if (levels != null)
                {
                    var listLevel = levels.CurrentEntry;
                    if (listLevel != null)
                    {
                        listLevel.StartIndex = token.Parameter;
                    }
                    else
                    {
                        // This is the case where the list override *only* specifies startat override.
                        var lo = GetControllingListOverride();

                        lo?.StartIndex = token.Parameter;
                    }
                }
            }
                break;

            case RtfControlWord.Ctrl_LEVELSPACE:
                break;
            case RtfControlWord.Ctrl_LEVELINDENT:
                break;
            case RtfControlWord.Ctrl_LEVELTEXT:
                break;
            case RtfControlWord.Ctrl_LEVELTEMPLATEID:
                break;

            case RtfControlWord.Ctrl_LISTID:
            {
                if (formatState.RtfDestination == RtfDestination.DestListOverride)
                {
                    var listOverride = listOverrideTable.CurrentEntry;
                    listOverride?.ID = token.Parameter;
                }
                else
                {
                    var listTableEntry = listTable.CurrentEntry;
                    listTableEntry?.ID = token.Parameter;
                }
            }
                break;

            case RtfControlWord.Ctrl_LEVELNUMBERS:
                break;

            case RtfControlWord.Ctrl_LISTOVERRIDE:
            {
                var previousFormatState = ConverterState.PreviousTopFormatState(1);

                if (previousFormatState.RtfDestination == RtfDestination.DestListOverrideTable)
                {
                    formatState.RtfDestination = RtfDestination.DestListOverride;

                    var listOverride = listOverrideTable.AddEntry();
                }
            }
                break;

            case RtfControlWord.Ctrl_LS:
                if (formatState.RtfDestination == RtfDestination.DestListOverride)
                {
                    var listOverride = listOverrideTable.CurrentEntry;
                    listOverride?.Index = token.Parameter;
                }

                break;
        }
    }

    internal void HandleShapeTokens(RtfToken token, FormatState formatState)
    {
        var dna = ConverterState.DocumentNodeArray;
        var fsCur = ConverterState.PreviousTopFormatState(0);
        var fsOld = ConverterState.PreviousTopFormatState(1);
        if (fsCur == null || fsOld == null) return;

        switch (token.RtfControlWordInfo.Control)
        {
            case RtfControlWord.Ctrl_DO:
                // Just propagate destination through this keyword.
                fsCur.RtfDestination = fsOld.RtfDestination;
                break;
            case RtfControlWord.Ctrl_SHPRSLT:
                if (fsOld.IsContentDestination) fsCur.RtfDestination = RtfDestination.DestShape;
                break;
            case RtfControlWord.Ctrl_DPTXBXTEXT:
                if (fsOld.IsContentDestination)
                {
                    // Track the destination so I can recognize when we leave this scope.
                    fsCur.RtfDestination = RtfDestination.DestShapeResult;

                    // Wrap any inline content that occurs before this shape anchor in a paragraph,
                    // since the shape content itself will be block level.
                    WrapPendingInlineInParagraph(token, formatState);

                    var t = dna.GetTableScope();
                    if (t != DocumentNodeType.dnParagraph)
                    {
                        if (t == DocumentNodeType.dnTableBody)
                        {
                            // If row has been closed, close overall table as well.
                            var nAt = dna.FindPending(DocumentNodeType.dnTable);
                            if (nAt >= 0)
                            {
                                dna.CloseAt(nAt);
                                dna.CoalesceChildren(ConverterState, nAt);
                            }
                        }
                        else
                        {
                            // If I'm inside a table, reopen last cell to insert shape contents.  Otherwise
                            // table gets torqued.
                            dna.OpenLastCell();
                        }
                    }

                    // The shape node generates no output but plays a large role in changing the
                    // behavior of the "FindPending" routines to keep from looking outside this scope.
                    DocumentNode dn = new(DocumentNodeType.dnShape);
                    formatState.SetParaDefaults();
                    formatState.SetCharDefaults();
                    dn.FormatState = new FormatState(formatState);
                    dna.Push(dn);
                }

                break;
            case RtfControlWord.Ctrl_SHPPICT:
                // If this occurs in listtext context, mark listtext as non-empty.
                var ndnListText = dna.FindPending(DocumentNodeType.dnListText);
                if (ndnListText >= 0)
                {
                    var dnListText = dna.EntryAt(ndnListText);

                    dnListText.HasMarkerContent = true;
                }

                // Keep the rtf destination as the list picture to skip the list picture
                if (fsOld.RtfDestination == RtfDestination.DestListPicture)
                    formatState.RtfDestination = RtfDestination.DestListPicture;
                else
                    formatState.RtfDestination = RtfDestination.DestShapePicture;

                break;
            case RtfControlWord.Ctrl_NONSHPPICT:
                formatState.RtfDestination = RtfDestination.DestNoneShapePicture;
                break;
        }
    }

    internal void HandleOldListTokens(RtfToken token, FormatState formatState)
    {
        var fsCur = ConverterState.PreviousTopFormatState(0);
        var fsOld = ConverterState.PreviousTopFormatState(1);
        if (fsCur == null || fsOld == null) return;

        // If we're in the PN destination, we push marker setting into the previous format state.
        if (formatState.RtfDestination == RtfDestination.DestPN) formatState = fsOld;

        switch (token.RtfControlWordInfo.Control)
        {
            case RtfControlWord.Ctrl_PNLVL:
                formatState.PNLVL = token.Parameter;
                break;
            case RtfControlWord.Ctrl_PNLVLBLT:
                formatState.Marker = MarkerStyle.MarkerBullet;
                formatState.IsContinue = false;
                break;
            case RtfControlWord.Ctrl_PNLVLBODY:
                formatState.Marker = MarkerStyle.MarkerArabic;
                formatState.IsContinue = false;
                break;
            case RtfControlWord.Ctrl_PNLVLCONT:
                formatState.IsContinue = true;
                break;
            case RtfControlWord.Ctrl_PNCARD:
                formatState.Marker = MarkerStyle.MarkerCardinal;
                break;
            case RtfControlWord.Ctrl_PNDEC:
                formatState.Marker = MarkerStyle.MarkerArabic;
                break;
            case RtfControlWord.Ctrl_PNUCLTR:
                formatState.Marker = MarkerStyle.MarkerUpperAlpha;
                break;
            case RtfControlWord.Ctrl_PNUCRM:
                formatState.Marker = MarkerStyle.MarkerUpperRoman;
                break;
            case RtfControlWord.Ctrl_PNLCLTR:
                formatState.Marker = MarkerStyle.MarkerLowerAlpha;
                break;
            case RtfControlWord.Ctrl_PNLCRM:
                formatState.Marker = MarkerStyle.MarkerLowerRoman;
                break;
            case RtfControlWord.Ctrl_PNORD:
                formatState.Marker = MarkerStyle.MarkerOrdinal;
                break;
            case RtfControlWord.Ctrl_PNORDT:
                formatState.Marker = MarkerStyle.MarkerOrdinal;
                break;
            case RtfControlWord.Ctrl_PNBIDIA:
                formatState.Marker = MarkerStyle.MarkerArabic;
                break;
            case RtfControlWord.Ctrl_PNBIDIB:
                formatState.Marker = MarkerStyle.MarkerArabic;
                break;
            case RtfControlWord.Ctrl_PN:
                formatState.RtfDestination = RtfDestination.DestPN;
                fsOld.Marker = MarkerStyle.MarkerBullet;
                break;
            case RtfControlWord.Ctrl_PNTXTA:
                // Leave with unknown destination so text is tossed.
                break;
            case RtfControlWord.Ctrl_PNTXTB:
                // Leave with unknown destination so text is tossed.
                break;
            case RtfControlWord.Ctrl_PNTEXT:
                if (fsOld.IsContentDestination || formatState.IsHidden)
                {
                    fsCur.RtfDestination = RtfDestination.DestListText;
                    var dna = ConverterState.DocumentNodeArray;
                    DocumentNode dnl = new(DocumentNodeType.dnListText)
                    {
                        FormatState = new FormatState(formatState)
                    };
                    dna.Push(dnl);
                }

                break;
            case RtfControlWord.Ctrl_PNSTART:
                formatState.StartIndex = token.Parameter;
                break;

            default:
                formatState.Marker = MarkerStyle.MarkerBullet;
                break;
        }
    }

    internal void HandleTableProperties(RtfToken token, FormatState formatState)
    {
        if (!formatState.IsContentDestination) return;

        CellFormat cf = null;

        switch (token.RtfControlWordInfo.Control)
        {
            case RtfControlWord.Ctrl_TRGAPH:
                break;
            case RtfControlWord.Ctrl_TRLEFT:
                formatState.RowFormat.Trleft = token.Parameter;
                break;
            case RtfControlWord.Ctrl_TRQC:
                // Specifies overall alignment of the table row - ignore for now.
                break;
            case RtfControlWord.Ctrl_TRQL:
                // Specifies overall alignment of the table row - ignore for now.
                break;
            case RtfControlWord.Ctrl_TRQR:
                // Specifies overall alignment of the table row - ignore for now.
                break;
            case RtfControlWord.Ctrl_TRPADDL:
                formatState.RowFormat.RowCellFormat.PaddingLeft = token.Parameter;
                break;
            case RtfControlWord.Ctrl_TRPADDR:
                formatState.RowFormat.RowCellFormat.PaddingRight = token.Parameter;
                break;
            case RtfControlWord.Ctrl_TRPADDB:
                formatState.RowFormat.RowCellFormat.PaddingBottom = token.Parameter;
                break;
            case RtfControlWord.Ctrl_TRPADDT:
                formatState.RowFormat.RowCellFormat.PaddingTop = token.Parameter;
                break;
            case RtfControlWord.Ctrl_TRPADDFL:
                // zero value indicates ignore trpaddl, three means treat it as twips
                break;
            case RtfControlWord.Ctrl_TRPADDFT:
                // zero value indicates ignore trpaddt, three means treat it as twips
                break;
            case RtfControlWord.Ctrl_TRPADDFB:
                // zero value indicates ignore trpaddb, three means treat it as twips
                break;
            case RtfControlWord.Ctrl_TRPADDFR:
                // zero value indicates ignore trpaddr, three means treat it as twips
                break;
            case RtfControlWord.Ctrl_TRSPDFB:
                if (token.Parameter == 0)
                    formatState.RowFormat.RowCellFormat.SpacingBottom = 0;
                break;
            case RtfControlWord.Ctrl_TRSPDFL:
                if (token.Parameter == 0)
                    formatState.RowFormat.RowCellFormat.SpacingLeft = 0;
                break;
            case RtfControlWord.Ctrl_TRSPDFR:
                if (token.Parameter == 0)
                    formatState.RowFormat.RowCellFormat.SpacingRight = 0;
                break;
            case RtfControlWord.Ctrl_TRSPDFT:
                if (token.Parameter == 0)
                    formatState.RowFormat.RowCellFormat.SpacingTop = 0;
                break;
            case RtfControlWord.Ctrl_TRSPDB:
                formatState.RowFormat.RowCellFormat.SpacingBottom = token.Parameter;
                break;
            case RtfControlWord.Ctrl_TRSPDL:
                formatState.RowFormat.RowCellFormat.SpacingLeft = token.Parameter;
                break;
            case RtfControlWord.Ctrl_TRSPDR:
                formatState.RowFormat.RowCellFormat.SpacingRight = token.Parameter;
                break;
            case RtfControlWord.Ctrl_TRSPDT:
                formatState.RowFormat.RowCellFormat.SpacingTop = token.Parameter;
                break;
            case RtfControlWord.Ctrl_TRWWIDTH:
                // Row (table) width
                formatState.RowFormat.WidthRow.Value = token.Parameter;
                break;
            case RtfControlWord.Ctrl_TRFTSWIDTH:
                // Units for WWIDTH (0 - ignore, 1 - auto, 2 - 50ths of a percent, 3 - twips)
                if (Validators.IsValidWidthType(token.Parameter))
                    formatState.RowFormat.WidthRow.Type = (WidthType)token.Parameter;
                break;
            case RtfControlWord.Ctrl_TRWWIDTHB:
                // Space before row width
                break;
            case RtfControlWord.Ctrl_TRFTSWIDTHB:
                break;
            case RtfControlWord.Ctrl_TRWWIDTHA:
                // Space after row width
                formatState.RowFormat.WidthA.Value = token.Parameter;
                break;
            case RtfControlWord.Ctrl_TRFTSWIDTHA:
                if (Validators.IsValidWidthType(token.Parameter))
                    formatState.RowFormat.WidthA.Type = (WidthType)token.Parameter;
                break;
            case RtfControlWord.Ctrl_TRAUTOFIT:
                if (token.ToggleValue > 0)
                    formatState.RowFormat.WidthRow.SetDefaults();
                break;
            case RtfControlWord.Ctrl_CLWWIDTH:
                cf = formatState.RowFormat.CurrentCellFormat();
                cf.Width.Value = token.Parameter;
                break;
            case RtfControlWord.Ctrl_CLFTSWIDTH:
                cf = formatState.RowFormat.CurrentCellFormat();
                if (Validators.IsValidWidthType(token.Parameter))
                    cf.Width.Type = (WidthType)token.Parameter;
                break;
            case RtfControlWord.Ctrl_TRBRDRT:
                ConverterState.CurrentBorder = formatState.RowFormat.RowCellFormat.BorderTop;
                break;
            case RtfControlWord.Ctrl_TRBRDRB:
                ConverterState.CurrentBorder = formatState.RowFormat.RowCellFormat.BorderBottom;
                break;
            case RtfControlWord.Ctrl_TRBRDRR:
                ConverterState.CurrentBorder = formatState.RowFormat.RowCellFormat.BorderRight;
                break;
            case RtfControlWord.Ctrl_TRBRDRL:
                ConverterState.CurrentBorder = formatState.RowFormat.RowCellFormat.BorderLeft;
                break;
            case RtfControlWord.Ctrl_TRBRDRV:
                ConverterState.CurrentBorder = formatState.RowFormat.RowCellFormat.BorderLeft;
                break;
            case RtfControlWord.Ctrl_TRBRDRH:
                ConverterState.CurrentBorder = formatState.RowFormat.RowCellFormat.BorderTop;
                break;
            case RtfControlWord.Ctrl_CLVERTALT:
                cf = formatState.RowFormat.CurrentCellFormat();
                cf.VAlign = VAlign.AlignTop;
                break;
            case RtfControlWord.Ctrl_CLVERTALB:
                cf = formatState.RowFormat.CurrentCellFormat();
                cf.VAlign = VAlign.AlignBottom;
                break;
            case RtfControlWord.Ctrl_CLVERTALC:
                cf = formatState.RowFormat.CurrentCellFormat();
                cf.VAlign = VAlign.AlignCenter;
                break;
            case RtfControlWord.Ctrl_CLSHDNG:
                // Cell shading in 100's of a percent
                cf = formatState.RowFormat.CurrentCellFormat();
                cf.Shading = token.Parameter;
                break;
            case RtfControlWord.Ctrl_CLSHDRAWNIL:
                // No cell shading - clear color for now
                cf = formatState.RowFormat.CurrentCellFormat();
                cf.Shading = -1;
                cf.CB = -1;
                cf.CF = -1;
                break;
            case RtfControlWord.Ctrl_CLBRDRB:
                cf = formatState.RowFormat.CurrentCellFormat();
                ConverterState.CurrentBorder = cf.BorderBottom;
                break;
            case RtfControlWord.Ctrl_CLBRDRR:
                cf = formatState.RowFormat.CurrentCellFormat();
                ConverterState.CurrentBorder = cf.BorderRight;
                break;
            case RtfControlWord.Ctrl_CLBRDRT:
                cf = formatState.RowFormat.CurrentCellFormat();
                ConverterState.CurrentBorder = cf.BorderTop;
                break;
            case RtfControlWord.Ctrl_CLBRDRL:
                cf = formatState.RowFormat.CurrentCellFormat();
                ConverterState.CurrentBorder = cf.BorderLeft;
                break;
            case RtfControlWord.Ctrl_CLCBPAT:
                cf = formatState.RowFormat.CurrentCellFormat();
                cf.CB = token.Parameter;
                break;
            case RtfControlWord.Ctrl_CLCFPAT:
                cf = formatState.RowFormat.CurrentCellFormat();
                cf.CF = token.Parameter;
                break;
            case RtfControlWord.Ctrl_CLPADL:
                cf = formatState.RowFormat.CurrentCellFormat();
                cf.PaddingLeft = token.Parameter;
                break;
            case RtfControlWord.Ctrl_CLPADR:
                cf = formatState.RowFormat.CurrentCellFormat();
                cf.PaddingRight = token.Parameter;
                break;
            case RtfControlWord.Ctrl_CLPADB:
                cf = formatState.RowFormat.CurrentCellFormat();
                cf.PaddingBottom = token.Parameter;
                break;
            case RtfControlWord.Ctrl_CLPADT:
                cf = formatState.RowFormat.CurrentCellFormat();
                cf.PaddingTop = token.Parameter;
                break;
            case RtfControlWord.Ctrl_CLPADFL:
                // zero value indicates ignore clpadl, three means treat it as twips
                break;
            case RtfControlWord.Ctrl_CLPADFT:
                // zero value indicates ignore clpadt, three means treat it as twips
                break;
            case RtfControlWord.Ctrl_CLPADFB:
                // zero value indicates ignore clpadb, three means treat it as twips
                break;
            case RtfControlWord.Ctrl_CLPADFR:
                // zero value indicates ignore clpadr, three means treat it as twips
                break;
            case RtfControlWord.Ctrl_CELLX:
                cf = formatState.RowFormat.CurrentCellFormat();
                cf.CellX = token.Parameter;
                cf.IsPending = false;
                break;
            case RtfControlWord.Ctrl_RTLROW:
                formatState.RowFormat.Dir = DirState.DirRTL;
                break;
            case RtfControlWord.Ctrl_LTRROW:
                formatState.RowFormat.Dir = DirState.DirLTR;
                break;

            // Cell merging
            case RtfControlWord.Ctrl_CLMGF:
                // First cell in range of table cells to be merged.
                cf = formatState.RowFormat.CurrentCellFormat();
                cf.IsHMergeFirst = true;
                break;
            case RtfControlWord.Ctrl_CLMRG:
                // Contents of this cell are merged with those of the preceding cell.
                cf = formatState.RowFormat.CurrentCellFormat();
                cf.IsHMerge = true;
                break;
            case RtfControlWord.Ctrl_CLVMGF:
                // First cell in range of cells to be vertically merged.
                cf = formatState.RowFormat.CurrentCellFormat();
                cf.IsVMergeFirst = true;
                break;
            case RtfControlWord.Ctrl_CLVMRG:
                // Contents of this cell are vertically merged with those of the preceding cell.
                cf = formatState.RowFormat.CurrentCellFormat();
                cf.IsVMerge = true;
                break;

            // General borders, not just tables
            case RtfControlWord.Ctrl_BRDRL:
                // Left paragraph border
                ConverterState.CurrentBorder = formatState.ParaBorder.BorderLeft;
                break;
            case RtfControlWord.Ctrl_BRDRR:
                // Right paragraph border
                ConverterState.CurrentBorder = formatState.ParaBorder.BorderRight;
                break;
            case RtfControlWord.Ctrl_BRDRT:
                // Top paragraph border
                ConverterState.CurrentBorder = formatState.ParaBorder.BorderTop;
                break;
            case RtfControlWord.Ctrl_BRDRB:
                // Bottom paragraph border
                ConverterState.CurrentBorder = formatState.ParaBorder.BorderBottom;
                break;
            case RtfControlWord.Ctrl_BOX:
                // All four borders
                ConverterState.CurrentBorder = formatState.ParaBorder.BorderAll;
                break;
            case RtfControlWord.Ctrl_BRDRNIL:
                // No borders
                ConverterState.CurrentBorder = null;
                break;
            case RtfControlWord.Ctrl_BRSP:
                // Space in twips between borders and paragraph
                formatState.ParaBorder.Spacing = token.Parameter;
                break;
            case RtfControlWord.Ctrl_BRDRTBL:
                // No cell borders
                ConverterState.CurrentBorder?.Type = BorderType.BorderNone;
                break;
            case RtfControlWord.Ctrl_BRDRART:
                // Art border
                ConverterState.CurrentBorder?.Type = BorderType.BorderSingle;
                break;
            case RtfControlWord.Ctrl_BRDRBAR:
                // Border on outside edge of page (treat as BRDRL for XAML)
                break;
            case RtfControlWord.Ctrl_BRDRBTW:
                break;
            case RtfControlWord.Ctrl_BRDRCF:
                ConverterState.CurrentBorder?.CF = token.Parameter;
                break;
            case RtfControlWord.Ctrl_BRDRDASH:
                // Dashed border
                ConverterState.CurrentBorder?.Type = BorderType.BorderSingle;
                break;
            case RtfControlWord.Ctrl_BRDRDASHD:
                // Dash dot border
                ConverterState.CurrentBorder?.Type = BorderType.BorderSingle;
                break;
            case RtfControlWord.Ctrl_BRDRDASHDD:
                // Dot dot dash border
                ConverterState.CurrentBorder?.Type = BorderType.BorderSingle;
                break;
            case RtfControlWord.Ctrl_BRDRDASHDOTSTR:
                // Dash-dot border
                ConverterState.CurrentBorder?.Type = BorderType.BorderSingle;
                break;
            case RtfControlWord.Ctrl_BRDRDASHSM:
                // Small dash border
                ConverterState.CurrentBorder?.Type = BorderType.BorderSingle;
                break;
            case RtfControlWord.Ctrl_BRDRDB:
                // Double border
                ConverterState.CurrentBorder?.Type = BorderType.BorderDouble;
                break;
            case RtfControlWord.Ctrl_BRDRDOT:
                // Dotted border
                ConverterState.CurrentBorder?.Type = BorderType.BorderSingle;
                break;
            case RtfControlWord.Ctrl_BRDREMBOSS:
                // Emboss-style border
                ConverterState.CurrentBorder?.Type = BorderType.BorderSingle;
                break;
            case RtfControlWord.Ctrl_BRDRENGRAVE:
                // Engrave-style border
                ConverterState.CurrentBorder?.Type = BorderType.BorderSingle;
                break;
            case RtfControlWord.Ctrl_BRDRFRAME:
                // Frame-style border
                ConverterState.CurrentBorder?.Type = BorderType.BorderSingle;
                break;
            case RtfControlWord.Ctrl_BRDRHAIR:
                // Hairline border
                ConverterState.CurrentBorder?.Type = BorderType.BorderSingle;
                break;
            case RtfControlWord.Ctrl_BRDRINSET:
                // Inset border
                ConverterState.CurrentBorder?.Type = BorderType.BorderSingle;
                break;
            case RtfControlWord.Ctrl_BRDROUTSET:
                // Outset border
                ConverterState.CurrentBorder?.Type = BorderType.BorderSingle;
                break;
            case RtfControlWord.Ctrl_BRDRS:
                ConverterState.CurrentBorder?.Type = BorderType.BorderSingle;
                break;
            case RtfControlWord.Ctrl_BRDRSH:
                // Shadow border
                ConverterState.CurrentBorder?.Type = BorderType.BorderSingle;
                break;
            case RtfControlWord.Ctrl_BRDRTH:
                ConverterState.CurrentBorder?.Type = BorderType.BorderDouble;
                break;
            case RtfControlWord.Ctrl_BRDRTHTNLG:
                // Thick-thin (large) border
                ConverterState.CurrentBorder?.Type = BorderType.BorderSingle;
                break;
            case RtfControlWord.Ctrl_BRDRTHTNMG:
                // Thick-thin (medium) border
                ConverterState.CurrentBorder?.Type = BorderType.BorderSingle;
                break;
            case RtfControlWord.Ctrl_BRDRTHTNSG:
                // Thick-thin-thin (thin) border
                ConverterState.CurrentBorder?.Type = BorderType.BorderSingle;
                break;
            case RtfControlWord.Ctrl_BRDRTNTHLG:
                // Thin-thick (large) border
                ConverterState.CurrentBorder?.Type = BorderType.BorderSingle;
                break;
            case RtfControlWord.Ctrl_BRDRTNTHMG:
                // Thick-thin-thin (medium) border
                ConverterState.CurrentBorder?.Type = BorderType.BorderSingle;
                break;
            case RtfControlWord.Ctrl_BRDRTNTHSG:
                // Thick-thin-thin (small) border
                ConverterState.CurrentBorder?.Type = BorderType.BorderSingle;
                break;
            case RtfControlWord.Ctrl_BRDRTNTHTNLG:
                // Thick-thin-thin (large) border
                ConverterState.CurrentBorder?.Type = BorderType.BorderSingle;
                break;
            case RtfControlWord.Ctrl_BRDRTNTHTNMG:
                // Thin-thick-thin (medium) border
                ConverterState.CurrentBorder?.Type = BorderType.BorderSingle;
                break;
            case RtfControlWord.Ctrl_BRDRTNTHTNSG:
                // Thick-thin-thin (small) border
                ConverterState.CurrentBorder?.Type = BorderType.BorderSingle;
                break;
            case RtfControlWord.Ctrl_BRDRTRIPLE:
                // Triple border
                ConverterState.CurrentBorder?.Type = BorderType.BorderSingle;
                break;
            case RtfControlWord.Ctrl_BRDRW:
                // Border thickness
                // Note that propset does validation
                ConverterState.CurrentBorder?.Width = token.Parameter;
                break;
            case RtfControlWord.Ctrl_BRDRNONE:
                // No borders
                // Note that propset does validation
                ConverterState.CurrentBorder?.SetDefaults();
                break;
            case RtfControlWord.Ctrl_BRDRWAVY:
                // Wavy border
                ConverterState.CurrentBorder?.Type = BorderType.BorderSingle;
                break;
            case RtfControlWord.Ctrl_BRDRWAVYDB:
                // Double border
                ConverterState.CurrentBorder?.Type = BorderType.BorderDouble;
                break;
        }
    }

    internal void HandleFieldTokens(RtfToken token, FormatState formatState)
    {
        // Don't start processing fields in non-normal destinatations
        var fsCur = ConverterState.PreviousTopFormatState(0);
        var fsOld = ConverterState.PreviousTopFormatState(1);
        if (fsCur == null || fsOld == null) return;

        switch (token.RtfControlWordInfo.Control)
        {
            case RtfControlWord.Ctrl_FIELD:
                // Process fields in normal content or nested fields
                if (!fsOld.IsContentDestination || formatState.IsHidden) return;
                formatState.RtfDestination = RtfDestination.DestField;
                break;
            case RtfControlWord.Ctrl_FLDRSLT:
                if (fsOld.RtfDestination != RtfDestination.DestField) return;
                formatState.RtfDestination = RtfDestination.DestFieldResult;
                break;
            case RtfControlWord.Ctrl_FLDPRIV:
                if (fsOld.RtfDestination != RtfDestination.DestField) return;
                formatState.RtfDestination = RtfDestination.DestFieldPrivate;
                break;
            case RtfControlWord.Ctrl_FLDINST:
                if (fsOld.RtfDestination != RtfDestination.DestField) return;
                formatState.RtfDestination = RtfDestination.DestFieldInstruction;
                break;
            default:
                return;
        }

        var dna = ConverterState.DocumentNodeArray;
        DocumentNode dnf = new(DocumentNodeType.dnFieldBegin)
        {
            FormatState = new FormatState(formatState),
            IsPending = false, // Field start mark should not impact other tags open/close behavior
            IsTerminated = true
        };
        dna.Push(dnf);
    }

    internal void HandleTableNesting(FormatState formatState)
    {
        var dna = ConverterState.DocumentNodeArray;

        // If we're in a throw-away destination, just return.
        if (!formatState.IsContentDestination || formatState.IsHidden) return;

        // Make sure proper number of tables are open to reflect this paragraphs nest level
        var nTables = dna.CountOpenNodes(DocumentNodeType.dnTable);
        var nLevel = (int)formatState.TableLevel;

        // If we're not in a table, end early
        if (nTables == nLevel && nTables == 0) return;

        if (nTables > nLevel)
        {
            var dnPara = dna.Pop();

            var bInField = dna.FindUnmatched(DocumentNodeType.dnFieldBegin) >= 0;
            while (nTables > nLevel)
            {
                var nOpen = dna.FindPending(DocumentNodeType.dnTable);
                if (nOpen >= 0)
                {
                    dna.CloseAt(nOpen);
                    if (!bInField) dna.CoalesceChildren(ConverterState, nOpen);
                }

                nTables--;
            }

            dna.Push(dnPara);
        }
        else
        {
            // Before opening the table, let's close any open lists.  Word (RTF) allows somewhat
            // arbitrary interleaving (because there's no explicit nesting), but when converting to
            // XAML we have to choose an explicit nesting.  We never create a table *inside* a list, so
            // let's just terminate any open lists right now.
            if (nTables < nLevel)
            {
                var nListAt = dna.FindPending(DocumentNodeType.dnList);
                if (nListAt >= 0)
                {
                    // I want the currently pending paragraph to be part of the table, not part of the list
                    // I'm going to close.  So I temporarily pop it off while closing off the list and then
                    // push it back on before inserting the table(s).
                    var dnPara = dna.Pop();

                    while (nListAt >= 0)
                    {
                        dna.CloseAt(nListAt);
                        nListAt = dna.FindPending(DocumentNodeType.dnList);
                    }

                    dna.Push(dnPara);
                }
            }

            // Ensure sufficient tables are open - this may be our first indication
            // Insert the table nodes right before the current paragraph.
            Debug.Assert(dna.Count > 0 && dna.EntryAt(dna.Count - 1).Type == DocumentNodeType.dnParagraph);

            var nInsertAt = dna.Count - 1;

            // Ensure row is open
            var nTable = dna.FindPending(DocumentNodeType.dnTable);
            if (nTable >= 0)
            {
                var nRow = dna.FindPending(DocumentNodeType.dnRow, nTable);
                if (nRow == -1)
                {
                    DocumentNode dnRow = new(DocumentNodeType.dnRow);
                    dna.InsertNode(nInsertAt++, dnRow);
                    nRow = nInsertAt - 1;
                }

                var nCell = dna.FindPending(DocumentNodeType.dnCell, nRow);
                if (nCell == -1)
                {
                    DocumentNode dnCell = new(DocumentNodeType.dnCell);
                    dna.InsertNode(nInsertAt, dnCell);
                }
            }

            nInsertAt = dna.Count - 1;
            while (nTables < nLevel)
            {
                DocumentNode dnTable = new(DocumentNodeType.dnTable);
                DocumentNode dnTableBody = new(DocumentNodeType.dnTableBody);
                DocumentNode dnRow = new(DocumentNodeType.dnRow);
                DocumentNode dnCell = new(DocumentNodeType.dnCell);

                dna.InsertNode(nInsertAt, dnCell);
                dna.InsertNode(nInsertAt, dnRow);
                dna.InsertNode(nInsertAt, dnTableBody);
                dna.InsertNode(nInsertAt, dnTable);

                nTables++;
            }
        }

        dna.AssertTreeSemanticInvariants();
    }

    internal MarkerList GetMarkerStylesOfParagraph(MarkerList mlHave, FormatState fs, bool bMarkerPresent)
    {
        MarkerList mlWant = new();
        var nVirtualListLevel = fs.ListLevel;
        long nStartIndexOverride = -1;

        // No list?
        if (nVirtualListLevel < 1) return mlWant;

        // Use currently open list styles for all levels below requested one
        for (var i = 0; i < mlHave.Count; i++)
            if (mlHave.EntryAt(i).VirtualListLevel < nVirtualListLevel || fs.IsContinue)
            {
                var mle = mlHave.EntryAt(i);
                mlWant.AddEntry(mle.Marker, mle.ILS, -1, mle.StartIndexDefault, mle.VirtualListLevel);
            }
            else
            {
                break;
            }

        // If I'm a continuation paragraph, I'm done.
        if (fs.IsContinue) return mlWant;

        // Now determine the list style for the list level I'm going to add.
        var lot = ConverterState.ListOverrideTable;
        var lo = lot.FindEntry((int)fs.ILS);
        if (lo != null)
        {
            var levels = lo.Levels;
            if (levels == null || levels.Count == 0)
            {
                var lte = ConverterState.ListTable.FindEntry(lo.ID);
                if (lte != null) levels = lte.Levels;

                // Did the list override specify a start index?
                if (lo.StartIndex > 0) nStartIndexOverride = lo.StartIndex;
            }

            if (levels != null)
            {
                var listLevel = levels.EntryAt((int)nVirtualListLevel - 1);
                if (listLevel != null)
                {
                    // If there was a marker present, we ignore the "Hidden" style in the list table.
                    var ms = listLevel.Marker;
                    if (ms == MarkerStyle.MarkerHidden && bMarkerPresent) ms = MarkerStyle.MarkerBullet;

                    mlWant.AddEntry(ms, fs.ILS, nStartIndexOverride, listLevel.StartIndex, nVirtualListLevel);
                    return mlWant;
                }
            }
        }

        // If there wasn't a list definition, use the marker type in the formatstate.
        mlWant.AddEntry(fs.Marker, fs.ILS, nStartIndexOverride, fs.StartIndex, nVirtualListLevel);
        return mlWant;
    }

    internal void HandleListNesting(FormatState formatState)
    {
        var dna = ConverterState.DocumentNodeArray;
        var dnPara = dna.EntryAt(dna.Count - 1);
        var bMarkerPresent = ConverterState.IsMarkerPresent;

        // Test if we encountered list text
        if (ConverterState.IsMarkerPresent) ConverterState.IsMarkerPresent = false;

        // If we're in a throw-away destination, just return.
        if (!formatState.IsContentDestination || formatState.IsHidden) return;

        // Treat no marker text present as a continuation paragraph
        if (!bMarkerPresent && formatState.ListLevel > 0)
        {
            // Allocate a new one here so that this change doesn't propagate beyond here.
            formatState = new FormatState(formatState);

            // If the only thing making this look like a list is the ILVL property, just clear it.
            if (formatState.ILVL > 0 && formatState.ILS < 0)
                formatState.ILVL = 0;
            else // otherwise treat this as a continuation paragraph.
                formatState.IsContinue = true;
        }

        // Make sure proper number of lists are open to reflect this paragraphs nest level
        var mlHave = dna.GetOpenMarkerStyles();
        var mlWant = GetMarkerStylesOfParagraph(mlHave, formatState, bMarkerPresent);

        var nLists = mlHave.Count;
        var nLevel = mlWant.Count;

        // If we're not in a list end early
        if (nLists == nLevel && nLists == 0) return;

        // If we're not in a list and marked as a continuation, ignore this - anomaly.
        if (nLists == 0 && nLevel == 1 && formatState.IsContinue) return;

        // Propagate noticing that the specified text was empty.
        if (ConverterState.IsMarkerWhiteSpace)
        {
            ConverterState.IsMarkerWhiteSpace = false;
            if (nLevel > 0)
            {
                var entry = mlWant.EntryAt(nLevel - 1);
                entry.Marker = MarkerStyle.MarkerHidden;
            }
        }

        // The ones we have are only "good" if the styles match what we want.
        var nMatch = GetMatchedMarkList(formatState, mlHave, mlWant);

        // If none match, we might do better by extending some previously open list.
        if (nMatch == 0)
        {
            var mlCouldHave = dna.GetLastMarkerStyles(mlHave, mlWant);
            var mlCouldWant = GetMarkerStylesOfParagraph(mlCouldHave, formatState, bMarkerPresent);
            nMatch = GetMatchedMarkList(formatState, mlCouldHave, mlCouldWant);

            // If I would re-open a previous list but close some set of them and then reopen another,
            // this is unlikely to be what the user intended.  Instead, don't extend the previous list.
            // (RtfConverter:Spacing between left most edge and marker is incorrect on last list item (RTF-XAML))
            if (nMatch < mlCouldHave.Count && mlCouldWant.Count > nMatch) nMatch = 0;

            if (nMatch > 0)
            {
                mlHave = mlCouldHave;
                mlWant = mlCouldWant;
                dna.OpenLastList();
            }
        }

        // Ensure list and listitem
        EnsureListAndListItem(formatState, dna, mlHave, mlWant, nMatch);

        // To get better results in XAML output, clear the FI for the first para in a list item.
        if (dna.Count > 1 && dna.EntryAt(dna.Count - 2).Type == DocumentNodeType.dnListItem)
        {
            Debug.Assert(!dnPara.IsTerminated);
            dnPara.FormatState.FI = 0;
        }

        dna.AssertTreeSemanticInvariants();
    }

    internal void HandleCodePageTokens(RtfToken token, FormatState formatState)
    {
        switch (token.RtfControlWordInfo.Control)
        {
            case RtfControlWord.Ctrl_ANSI:
                // ANSI apparently means specifically 1252, not ACP.  That makes a lot more sense...
                //_converterState.CodePage = CultureInfo.CurrentCulture.TextInfo.ANSICodePage;
                ConverterState.CodePage = 1252;
                _lexer.CodePage = ConverterState.CodePage;
                break;
            case RtfControlWord.Ctrl_MAC:
                ConverterState.CodePage = 10000;
                _lexer.CodePage = ConverterState.CodePage;
                break;
            case RtfControlWord.Ctrl_PC:
                ConverterState.CodePage = 437;
                _lexer.CodePage = ConverterState.CodePage;
                break;
            case RtfControlWord.Ctrl_PCA:
                ConverterState.CodePage = 850;
                _lexer.CodePage = ConverterState.CodePage;
                break;
            case RtfControlWord.Ctrl_UPR:
                // We discard this ansi representation - \ud will then switch back to current.
                formatState.RtfDestination = RtfDestination.DestUPR;
                break;
            case RtfControlWord.Ctrl_U:
                ProcessText(char.ToString((char)token.Parameter));
                break;
            case RtfControlWord.Ctrl_UD:
            {
                // We are parsing: {\upr ansi stuff{\*\ud unicode stuff }}
                // When we encountered the UPR we set state to a throwaway destination (DestUPR).
                // The nested group pushed a new format state but that now has DestUnknown because of this.
                // Now that we encountered the \ud destination, lets push back the original destination.
                var previous = ConverterState.PreviousTopFormatState(1);
                var previousPrevious = ConverterState.PreviousTopFormatState(2);
                if (previous != null && previousPrevious != null)
                    if (formatState.RtfDestination == RtfDestination.DestUPR &&
                        previous.RtfDestination == RtfDestination.DestUnknown)
                        formatState.RtfDestination = previousPrevious.RtfDestination;
            }
                break;
            case RtfControlWord.Ctrl_UC:
                formatState.UnicodeSkip = (int)token.Parameter;
                break;
        }
    }

    internal void ProcessFieldText(RtfToken token)
    {
        switch (ConverterState.TopFormatState.RtfDestination)
        {
            case RtfDestination.DestField:
                break;
            case RtfDestination.DestFieldInstruction:
                // Gather up for later processing
                HandleNormalText(token.Text, ConverterState.TopFormatState);
                break;
            case RtfDestination.DestFieldPrivate:
                // Discard
                break;
            case RtfDestination.DestFieldResult:
                HandleNormalText(token.Text, ConverterState.TopFormatState);
                break;
        }
    }

    internal void ProcessFontTableText(RtfToken token)
    {
        var tokenName = token.Text;

        // Strip line endings
        tokenName = tokenName.Replace("\r\n", "");
        // Strip trailing semi-colon
        tokenName = tokenName.Replace(";", "");

        var entry = ConverterState.FontTable.CurrentEntry;

        if (entry != null && tokenName.Length > 0 && !entry.IsNameSealed)
        {
            // If name not yet specified, just set it
            if (entry.Name == null)
                entry.Name = tokenName;
            else // Otherwise, append it
                entry.Name += tokenName;
        }
    }

    internal void HandleFontTableTokens(RtfToken token)
    {
        var entry = ConverterState.FontTable.CurrentEntry;
        var formatState = ConverterState.TopFormatState;

        if (entry != null)
            switch (token.RtfControlWordInfo.Control)
            {
                case RtfControlWord.Ctrl_FCHARSET:
                    // Set the codepage to the font table entry
                    entry.CodePageFromCharSet = (int)token.Parameter;

                    // Also set lexer code page
                    if (entry.CodePage == -1)
                        formatState.CodePage = ConverterState.CodePage;
                    else
                        formatState.CodePage = entry.CodePage;
                    _lexer.CodePage = formatState.CodePage;
                    break;
            }
    }

    internal void ProcessColorTableText(RtfToken token)
    {
        // This is just a separator for color table entries
        ConverterState.ColorTable.FinishColor();
    }

    internal void ProcessText(string text)
    {
        var fs = ConverterState.TopFormatState;

        if (fs.IsContentDestination && !fs.IsHidden && text != string.Empty) HandleNormalTextRaw(text, fs);
    }

    internal void HandleNormalText(string text, FormatState formatState)
    {
        // Normal CRLF's are eaten by the RTF lexer.  Any ones that have slipped through here
        // were either escaped or hex-encoded and should be treated as a linebreak.
        var nStart = 0;
        while (nStart < text.Length)
        {
            var nEnd = nStart;
            while (nEnd < text.Length)
            {
                if (text[nEnd] is (char)0x0d or (char)0x0a) break;
                nEnd++;
            }

            // Handle text before newline
            if (nStart == 0 && nEnd == text.Length)
            {
                HandleNormalTextRaw(text, formatState);
            }
            else if (nEnd > nStart)
            {
                var subtext = text[nStart..nEnd];
                HandleNormalTextRaw(subtext, formatState);
            }

            // Handle newlines
            while (nEnd < text.Length && (text[nEnd] == 0x0d || text[nEnd] == 0x0a))
            {
                ProcessNormalHardLine(formatState);

                if (nEnd + 1 < text.Length && text[nEnd] == 0x0d && text[nEnd] == 0x0a)
                    nEnd += 2;
                else
                    nEnd += 1;
            }

            nStart = nEnd;
        }
    }

    internal void HandleNormalTextRaw(string text, FormatState formatState)
    {
        var dna = ConverterState.DocumentNodeArray;
        var dnTop = dna.Top;

        // See if I can just append the text content if the format is the same.
        if (dnTop != null && dnTop.Type == DocumentNodeType.dnText)
            // If the format is not equal, close this text element and we'll open a new one.
            if (!dnTop.FormatState.IsEqual(formatState))
            {
                dna.CloseAt(dna.Count - 1);
                dnTop = null;
            }

        // OK, create a text node if necessary
        if (dnTop == null || dnTop.Type != DocumentNodeType.dnText)
        {
            dnTop = new DocumentNode(DocumentNodeType.dnText)
            {
                FormatState = new FormatState(formatState)
            };
            dna.Push(dnTop);
        }

        Debug.Assert(!dnTop.IsTerminated);
        dnTop.AppendXamlEncoded(text);
        dnTop.IsPending = false;
    }

    internal void ProcessNormalHardLine(FormatState formatState)
    {
        // Close out pending text nodes
        var dna = ConverterState.DocumentNodeArray;

        if (dna.TestTop(DocumentNodeType.dnText)) dna.CloseAt(dna.Count - 1);

        DocumentNode documentNode = new(DocumentNodeType.dnLineBreak)
        {
            FormatState = new FormatState(formatState)
        };
        dna.Push(documentNode);
        dna.CloseAt(dna.Count - 1);
        dna.CoalesceChildren(ConverterState, dna.Count - 1);
    }

    internal void ProcessHardLine(RtfToken token, FormatState formatState)
    {
        switch (ConverterState.TopFormatState.RtfDestination)
        {
            case RtfDestination.DestNormal:
            case RtfDestination.DestFieldResult:
            case RtfDestination.DestShapeResult:
            case RtfDestination.DestListText:
                ProcessNormalHardLine(formatState);
                break;
            case RtfDestination.DestFontTable:
            case RtfDestination.DestFontName:
                break;
            case RtfDestination.DestColorTable:
                break;
            case RtfDestination.DestField:
                break;
            case RtfDestination.DestFieldInstruction:
            case RtfDestination.DestFieldPrivate:
                ProcessNormalHardLine(formatState);
                break;
        }
    }


    private void SetTokenTextWithControlCharacter(RtfToken token)
    {
        switch (token.Text[0])
        {
            case '~':
                // NBSP
                token.Text = new string('\xA0', 1); // Unicode NBSP
                break;
            case '-':
                // Optional hypen (not really in input)
                token.Text = string.Empty;
                break;
            case ':':
                // Sub-entry in index - leave as literal
                break;
            case '_':
                // Non-breaking hypen - convert to real hypen
                token.Text = new string('\x2011', 1);
                break;
            case '|':
                // Formula character - leave as literal (or toss?)
                break;

            // Escaped lexically special RTF characters - leave as literal text
            case '\\':
            case '{':
            case '}':
                break;
        }
    }

    private int GetMatchedMarkList(FormatState formatState, MarkerList mlHave, MarkerList mlWant)
    {
        // The ones we have are only "good" if the styles match what we want.
        var nMatch = 0;
        for (; nMatch < mlHave.Count && nMatch < mlWant.Count; nMatch++)
            if (!formatState.IsContinue)
            {
                var eHave = mlHave.EntryAt(nMatch);
                var eWant = mlWant.EntryAt(nMatch);

                if (eHave.Marker != eWant.Marker
                    || eHave.ILS != eWant.ILS
                    || eHave.StartIndexDefault != eWant.StartIndexDefault
                    || eWant.StartIndexOverride >= 0)
                    break;
            }

        return nMatch;
    }

    private void EnsureListAndListItem(FormatState formatState, DocumentNodeArray dna, MarkerList mlHave,
        MarkerList mlWant, int nMatch)
    {
        int nInsertAt;

        var added = false;

        var nLists = mlHave.Count;
        var nLevel = mlWant.Count;

        // Close any open lists that don't match the ones we want.
        var bInField = dna.FindUnmatched(DocumentNodeType.dnFieldBegin) >= 0;
        if (nLists > nMatch)
        {
            var documentNodePara = dna.Pop();
            while (nLists > nMatch)
            {
                var nOpen = dna.FindPending(DocumentNodeType.dnList);
                if (nOpen >= 0) dna.CloseAt(nOpen);
                // Only coalesce if this is a top-level list.  Otherwise I want to get
                // the full structure to use for margin fixups so I delay coalescing.
                // No, don't coalesce since a later list may need to get merged with this one.
                // if (!bInField && dna.FindPending(DocumentNodeType.dnList) < 0)
                //    dna.CoalesceChildren(_converterState, nOpen);
                nLists--;
                mlHave.RemoveRange(mlHave.Count - 1, 1);
            }

            dna.Push(documentNodePara);
        }

        if (nLists < nLevel)
        {
            // Multiple immediately nested lists are handled poorly in Avalon and are usually an indication
            // of bad input from Word (or some other word processor).  Clip the number of lists we'll create here.
            if (nLevel != nLists + 1)
            {
                // I'm going to truncate, but make the list I create here of the specific type at this level.
                if (nLevel <= mlWant.Count) mlWant[nLists] = mlWant[^1];
                nLevel = nLists + 1;
            }

            // Ensure sufficient lists are open - this may be our first indication
            // Insert the list nodes right before the current paragraph
            nInsertAt = dna.Count - 1;

            while (nLists < nLevel)
            {
                added = true;

                DocumentNode dnList = new(DocumentNodeType.dnList);
                DocumentNode dnLI = new(DocumentNodeType.dnListItem);

                dna.InsertNode(nInsertAt, dnLI);
                dna.InsertNode(nInsertAt, dnList);

                // Set the list properties
                var mle = mlWant.EntryAt(nLists);
                dnList.FormatState.Marker = mle.Marker;
                dnList.FormatState.StartIndex = mle.StartIndexToUse;
                dnList.FormatState.StartIndexDefault = mle.StartIndexDefault;
                dnList.VirtualListLevel = mle.VirtualListLevel;
                dnList.FormatState.ILS = mle.ILS;
                nLists++;
            }
        }

        // Ensure listitem is open
        nInsertAt = dna.Count - 1;
        var nList = dna.FindPending(DocumentNodeType.dnList);
        if (nList >= 0)
        {
            var nLI = dna.FindPending(DocumentNodeType.dnListItem, nList);

            if (nLI >= 0 && !added && !formatState.IsContinue)
            {
                var documentNodePara = dna.Pop();
                dna.CloseAt(nLI);
                // Don't coalesce - I may need to do margin fixup.
                // dna.CoalesceChildren(_converterState, nLI);
                dna.Push(documentNodePara);

                nLI = -1;
                nInsertAt = dna.Count - 1;
            }

            if (nLI == -1)
            {
                DocumentNode dnLI = new(DocumentNodeType.dnListItem);

                dna.InsertNode(nInsertAt, dnLI);
            }
        }
    }


    private enum EncodeType
    {
        Ansi,
        Unicode,
        ShiftJis
    }
}