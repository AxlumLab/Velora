// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Unicode classification entry point
//
//

using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Media.TextFormatting;
using MS.Internal.Text.TextInterface;
using MS.Win32;

namespace MS.Internal;

internal class ClassificationUtility : IClassification
{
    // We have restored this list from WPF 3.x.
    // The original list can be found under
    // $/Dev10/pu/WPF/wpf/src/Core/CSharp/MS/Internal/Shaping/Script.cs
    internal static readonly bool[] ScriptCaretInfo =
    [
        /* Default              */ false,
        /* Arabic               */ false,
        /* Armenian             */ false,
        /* Bengali              */ true,
        /* Bopomofo             */ false,
        /* Braille              */ false,
        /* Buginese             */ true,
        /* Buhid                */ false,
        /* CanadianSyllabics    */ false,
        /* Cherokee             */ false,
        /* CJKIdeographic       */ false,
        /* Coptic               */ false,
        /* CypriotSyllabary     */ false,
        /* Cyrillic             */ false,
        /* Deseret              */ false,
        /* Devanagari           */ true,
        /* Ethiopic             */ false,
        /* Georgian             */ false,
        /* Glagolitic           */ false,
        /* Gothic               */ false,
        /* Greek                */ false,
        /* Gujarati             */ true,
        /* Gurmukhi             */ true,
        /* Hangul               */ true,
        /* Hanunoo              */ false,
        /* Hebrew               */ true,
        /* Kannada              */ true,
        /* Kana                 */ false,
        /* Kharoshthi           */ true,
        /* Khmer                */ true,
        /* Lao                  */ true,
        /* Latin                */ false,
        /* Limbu                */ true,
        /* LinearB              */ false,
        /* Malayalam            */ true,
        /* MathematicalAlphanumericSymbols */ false,
        /* Mongolian            */ true,
        /* MusicalSymbols       */ false,
        /* Myanmar              */ true,
        /* NewTaiLue            */ true,
        /* Ogham                */ false,
        /* OldItalic            */ false,
        /* OldPersianCuneiform  */ false,
        /* Oriya                */ true,
        /* Osmanya              */ false,
        /* Runic                */ false,
        /* Shavian              */ false,
        /* Sinhala              */ true,
        /* SylotiNagri          */ true,
        /* Syriac               */ false,
        /* Tagalog              */ false,
        /* Tagbanwa             */ false,
        /* TaiLe                */ false,
        /* Tamil                */ true,
        /* Telugu               */ true,
        /* Thaana               */ true,
        /* Thai                 */ true,
        /* Tibetan              */ true,
        /* Tifinagh             */ false,
        /* UgariticCuneiform    */ false,
        /* Yi                   */ false,
        /* Digit                */ false,
        /* Control              */ false,
        /* Mirror               */ false
    ];

    internal static ClassificationUtility Instance { get; } = new();

    public void GetCharAttribute(
        int unicodeScalar,
        out bool isCombining,
        out bool needsCaretInfo,
        out bool isIndic,
        out bool isDigit,
        out bool isLatin,
        out bool isStrong
    )
    {
        var charAttribute = Classification.CharAttributeOf(Classification.GetUnicodeClass(unicodeScalar));

        var itemClass = charAttribute.ItemClass;
        isCombining = itemClass == (byte)ItemClass.SimpleMarkClass
                      || itemClass == (byte)ItemClass.ComplexMarkClass
                      || Classification.IsIVS(unicodeScalar);

        isStrong = itemClass == (byte)ItemClass.StrongClass;

        int script = charAttribute.Script;
        needsCaretInfo = ScriptCaretInfo[script];

        var scriptId = (ScriptID)script;
        isDigit = scriptId == ScriptID.Digit;
        isLatin = scriptId == ScriptID.Latin;
        if (isLatin)
            isIndic = false;
        else
            isIndic = IsScriptIndic(scriptId);
    }

    private static bool IsScriptIndic(ScriptID scriptId)
    {
        if (scriptId is ScriptID.Bengali
            or ScriptID.Devanagari
            or ScriptID.Gurmukhi
            or ScriptID.Gujarati
            or ScriptID.Kannada
            or ScriptID.Malayalam
            or ScriptID.Oriya
            or ScriptID.Tamil
            or ScriptID.Telugu)
            return true;

        return false;
    }
}

internal static class Classification
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct CombiningMarksClassificationData
    {
        internal IntPtr CombiningCharsIndexes; // Two dimentional array of base char classes,
        internal int CombiningCharsIndexesTableLength;
        internal int CombiningCharsIndexesTableSegmentLength;

        internal IntPtr CombiningMarkIndexes; // Combining mark classes array, with length = length
        internal int CombiningMarkIndexesTableLength;

        internal IntPtr CombinationChars; // Two dimentional array of combined characters
        internal int CombinationCharsBaseCount;
        internal int CombinationCharsMarkCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal unsafe struct RawClassificationTables
    {
        internal IntPtr UnicodeClasses;
        internal IntPtr CharacterAttributes;
        internal IntPtr Mirroring;
        internal CombiningMarksClassificationData CombiningMarksClassification;
    }

#if WPF_XPLAT
    internal static void MILGetClassificationTables(out RawClassificationTables ct)
    {
        VeloraWin32Trace.LogUnimplemented("presentationnative!MILGetClassificationTables");
        ct = default;
    }
#else
    [DllImport(DllImport.PresentationNative, EntryPoint = "MILGetClassificationTables")]
    internal static extern void MILGetClassificationTables(out RawClassificationTables ct);
#endif
    static Classification()
    {
#if !WPF_XPLAT
        unsafe 
        {
            RawClassificationTables ct = new RawClassificationTables();
            MILGetClassificationTables(out ct);

            _unicodeClassTable = ct.UnicodeClasses;
            _charAttributeTable = ct.CharacterAttributes;
            _mirroredCharTable = ct.Mirroring;
            _combiningMarksClassification = ct.CombiningMarksClassification;
        }
#endif
    }

#if WPF_XPLAT
    private static readonly CharacterAttribute[] s_xplatAttributes =
    [
        new()
        {
            Script = (byte)ScriptID.Latin,
            ItemClass = (byte)ItemClass.StrongClass,
            Flags = (ushort)(CharacterAttributeFlags.CharacterLetter | CharacterAttributeFlags.CharacterFastText),
            BiDi = DirectionClass.Left
        },
        new()
        {
            Script = (byte)ScriptID.Digit,
            ItemClass = (byte)ItemClass.DigitClass,
            Flags = (ushort)CharacterAttributeFlags.CharacterDigit,
            BiDi = DirectionClass.EuropeanNumber
        },
        new()
        {
            Script = (byte)ScriptID.Default,
            ItemClass = (byte)ItemClass.WeakClass,
            Flags = (ushort)(CharacterAttributeFlags.CharacterSpace | CharacterAttributeFlags.CharacterFastText),
            BiDi = DirectionClass.WhiteSpace
        },
        new()
        {
            Script = (byte)ScriptID.Control,
            ItemClass = (byte)ItemClass.ControlClass,
            Flags = (ushort)(CharacterAttributeFlags.CharacterLineBreak | CharacterAttributeFlags.CharacterParaBreak |
                             CharacterAttributeFlags.CharacterCRLF),
            BiDi = DirectionClass.ParagraphSeparator
        },
        new()
        {
            Script = (byte)ScriptID.Control,
            ItemClass = (byte)ItemClass.ControlClass,
            Flags = (ushort)CharacterAttributeFlags.CharacterFormatAnchor,
            BiDi = DirectionClass.OtherNeutral
        },
        new()
        {
            Script = (byte)ScriptID.Default,
            ItemClass = (byte)ItemClass.SimpleMarkClass,
            Flags = (ushort)CharacterAttributeFlags.CharacterComplex,
            BiDi = DirectionClass.NonSpacingMark
        },
        new()
        {
            Script = (byte)ScriptID.Latin,
            ItemClass = (byte)ItemClass.StrongClass,
            Flags = (ushort)CharacterAttributeFlags.CharacterFastText,
            BiDi = DirectionClass.OtherNeutral
        }
    ];

    private static short ClassifyScalarXplat(int scalar)
    {
        if (scalar is '\r' or '\n' or 0x2028 or 0x2029)
            return 3;
        if (scalar <= 0xFFFF)
        {
            var ch = (char)scalar;
            if (ch == ' ' || ch == '\t' || char.IsWhiteSpace(ch))
                return 2;
            if (char.IsLetter(ch))
                return 0;
            if (char.IsDigit(ch))
                return 1;
            if (char.IsControl(ch) || ch == '\uFFFF')
                return 4;
            var cat = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (cat is UnicodeCategory.NonSpacingMark
                or UnicodeCategory.SpacingCombiningMark
                or UnicodeCategory.EnclosingMark)
                return 5;
        }

        return 6;
    }
#endif

    public static short GetUnicodeClassUTF16(char codepoint)
    {
#if WPF_XPLAT
        return ClassifyScalarXplat(codepoint);
#else
        unsafe 
        {
            short **plane0 = UnicodeClassTable[0];
            Invariant.Assert((long)plane0 >= (long)UnicodeClass.Max);

            short* pcc = plane0[codepoint >> 8];
            return ((long) pcc < (long) UnicodeClass.Max ?
                (short)pcc : pcc[codepoint & 0xFF]);
        }
#endif
    }


    public static short GetUnicodeClass(int unicodeScalar)
    {
#if WPF_XPLAT
        Invariant.Assert(unicodeScalar is >= 0 and <= 0x10FFFF);
        return ClassifyScalarXplat(unicodeScalar);
#else
        unsafe
        {
            Invariant.Assert(unicodeScalar >= 0 && unicodeScalar <= 0x10FFFF);
            short **ppcc = UnicodeClassTable[((unicodeScalar >> 16) & 0xFF) % 17];

            if ((long)ppcc < (long)UnicodeClass.Max)
                return (short)ppcc;

            short *pcc = ppcc[(unicodeScalar & 0xFFFF) >> 8];

            if ((long)pcc < (long)UnicodeClass.Max)
                return (short)pcc;

            return pcc[unicodeScalar & 0xFF];
        }
#endif
    }


    public static ScriptID GetScript(int unicodeScalar)
    {
        return (ScriptID)CharAttributeOf(GetUnicodeClass(unicodeScalar)).Script;
    }


    internal static int UnicodeScalar(
        CharacterBufferRange unicodeString,
        out int sizeofChar
    )
    {
        Invariant.Assert(unicodeString.CharacterBuffer != null && unicodeString.Length > 0);

        int ch = unicodeString[0];
        sizeofChar = 1;

        if (unicodeString.Length >= 2
            && (ch & 0xFC00) == 0xD800
            && (unicodeString[1] & 0xFC00) == 0xDC00
           )
        {
            ch = (((ch & 0x03FF) << 10) | (unicodeString[1] & 0x3FF)) + 0x10000;
            sizeofChar++;
        }

        return ch;
    }


    public static bool IsCombining(int unicodeScalar)
    {
        var itemClass = CharAttributeOf(GetUnicodeClass(unicodeScalar)).ItemClass;

        return itemClass == (byte)ItemClass.SimpleMarkClass
               || itemClass == (byte)ItemClass.ComplexMarkClass
               || IsIVS(unicodeScalar);
    }

    public static bool IsJoiner(int unicodeScalar)
    {
        var itemClass = CharAttributeOf(GetUnicodeClass(unicodeScalar)).ItemClass;

        return itemClass == (byte)ItemClass.JoinerClass;
    }

    public static bool IsIVS(int unicodeScalar)
    {
        // An Ideographic Variation Sequence (IVS) is a sequence of two
        // coded characters, the first being a character with the
        // Unified_Ideograph property, the second being a variation
        // selector character in the range U+E0100 to U+E01EF.
        return unicodeScalar is >= 0xE0100 and <= 0xE01EF;
    }

    public static int AdvanceUntilUTF16(
        CharacterBuffer charBuffer,
        int offsetToFirstChar,
        int stringLength,
        ushort mask,
        out ushort charFlags
    )
    {
        var i = offsetToFirstChar;
        var limit = offsetToFirstChar + stringLength;
        charFlags = 0;

        while (i < limit)
        {
            var flags = CharAttributeOf(GetUnicodeClassUTF16(charBuffer[i])).Flags;

            if ((flags & mask) != 0)
                break;

            charFlags |= flags;
            i++;
        }

        return i - offsetToFirstChar;
    }

    public static int AdvanceWhile(
        CharacterBufferRange unicodeString,
        ItemClass itemClass
    )
    {
        var i = 0;
        var limit = unicodeString.Length;
        var sizeofChar = 0;

        while (i < limit)
        {
            var ch = UnicodeScalar(
                new CharacterBufferRange(unicodeString, i, limit - i),
                out sizeofChar
            );

            var currentClass = CharAttributeOf(GetUnicodeClass(ch)).ItemClass;
            if (currentClass != (byte)itemClass)
                break;

            i += sizeofChar;
        }

        return i;
    }

    private static unsafe short*** UnicodeClassTable => (short***)_unicodeClassTable;

    private static unsafe CharacterAttribute* CharAttributeTable => (CharacterAttribute*)_charAttributeTable;

    internal static CharacterAttribute CharAttributeOf(int charClass)
    {
#if WPF_XPLAT
        if ((uint)charClass < (uint)s_xplatAttributes.Length) return s_xplatAttributes[charClass];
        return s_xplatAttributes[6];
#else
        unsafe
        {
            Invariant.Assert(charClass >= 0 && charClass < (int) UnicodeClass.Max);
            return CharAttributeTable[charClass]; 
        }
#endif
    }

    private static readonly IntPtr _unicodeClassTable = IntPtr.Zero;
    private static readonly IntPtr _charAttributeTable = IntPtr.Zero;
#if !WPF_XPLAT
    private static readonly IntPtr _mirroredCharTable;
    private static readonly CombiningMarksClassificationData _combiningMarksClassification;
#endif
}