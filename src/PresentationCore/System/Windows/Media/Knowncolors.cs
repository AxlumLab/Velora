// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if PBTCOMPILER
namespace MS.Internal.Markup
#else
using MS.Internal;
using System.Globalization;

namespace System.Windows.Media;
#endif

internal enum KnownColor : uint
{
    // We've reserved the value "1" as unknown.  If for some odd reason "1" is added to the
    // list, redefined UnknownColor

    AliceBlue = 0xFFF0F8FF,
    AntiqueWhite = 0xFFFAEBD7,
    Aqua = 0xFF00FFFF,
    Aquamarine = 0xFF7FFFD4,
    Azure = 0xFFF0FFFF,
    Beige = 0xFFF5F5DC,
    Bisque = 0xFFFFE4C4,
    Black = 0xFF000000,
    BlanchedAlmond = 0xFFFFEBCD,
    Blue = 0xFF0000FF,
    BlueViolet = 0xFF8A2BE2,
    Brown = 0xFFA52A2A,
    BurlyWood = 0xFFDEB887,
    CadetBlue = 0xFF5F9EA0,
    Chartreuse = 0xFF7FFF00,
    Chocolate = 0xFFD2691E,
    Coral = 0xFFFF7F50,
    CornflowerBlue = 0xFF6495ED,
    Cornsilk = 0xFFFFF8DC,
    Crimson = 0xFFDC143C,
    Cyan = 0xFF00FFFF,
    DarkBlue = 0xFF00008B,
    DarkCyan = 0xFF008B8B,
    DarkGoldenrod = 0xFFB8860B,
    DarkGray = 0xFFA9A9A9,
    DarkGreen = 0xFF006400,
    DarkKhaki = 0xFFBDB76B,
    DarkMagenta = 0xFF8B008B,
    DarkOliveGreen = 0xFF556B2F,
    DarkOrange = 0xFFFF8C00,
    DarkOrchid = 0xFF9932CC,
    DarkRed = 0xFF8B0000,
    DarkSalmon = 0xFFE9967A,
    DarkSeaGreen = 0xFF8FBC8F,
    DarkSlateBlue = 0xFF483D8B,
    DarkSlateGray = 0xFF2F4F4F,
    DarkTurquoise = 0xFF00CED1,
    DarkViolet = 0xFF9400D3,
    DeepPink = 0xFFFF1493,
    DeepSkyBlue = 0xFF00BFFF,
    DimGray = 0xFF696969,
    DodgerBlue = 0xFF1E90FF,
    Firebrick = 0xFFB22222,
    FloralWhite = 0xFFFFFAF0,
    ForestGreen = 0xFF228B22,
    Fuchsia = 0xFFFF00FF,
    Gainsboro = 0xFFDCDCDC,
    GhostWhite = 0xFFF8F8FF,
    Gold = 0xFFFFD700,
    Goldenrod = 0xFFDAA520,
    Gray = 0xFF808080,
    Green = 0xFF008000,
    GreenYellow = 0xFFADFF2F,
    Honeydew = 0xFFF0FFF0,
    HotPink = 0xFFFF69B4,
    IndianRed = 0xFFCD5C5C,
    Indigo = 0xFF4B0082,
    Ivory = 0xFFFFFFF0,
    Khaki = 0xFFF0E68C,
    Lavender = 0xFFE6E6FA,
    LavenderBlush = 0xFFFFF0F5,
    LawnGreen = 0xFF7CFC00,
    LemonChiffon = 0xFFFFFACD,
    LightBlue = 0xFFADD8E6,
    LightCoral = 0xFFF08080,
    LightCyan = 0xFFE0FFFF,
    LightGoldenrodYellow = 0xFFFAFAD2,
    LightGreen = 0xFF90EE90,
    LightGray = 0xFFD3D3D3,
    LightPink = 0xFFFFB6C1,
    LightSalmon = 0xFFFFA07A,
    LightSeaGreen = 0xFF20B2AA,
    LightSkyBlue = 0xFF87CEFA,
    LightSlateGray = 0xFF778899,
    LightSteelBlue = 0xFFB0C4DE,
    LightYellow = 0xFFFFFFE0,
    Lime = 0xFF00FF00,
    LimeGreen = 0xFF32CD32,
    Linen = 0xFFFAF0E6,
    Magenta = 0xFFFF00FF,
    Maroon = 0xFF800000,
    MediumAquamarine = 0xFF66CDAA,
    MediumBlue = 0xFF0000CD,
    MediumOrchid = 0xFFBA55D3,
    MediumPurple = 0xFF9370DB,
    MediumSeaGreen = 0xFF3CB371,
    MediumSlateBlue = 0xFF7B68EE,
    MediumSpringGreen = 0xFF00FA9A,
    MediumTurquoise = 0xFF48D1CC,
    MediumVioletRed = 0xFFC71585,
    MidnightBlue = 0xFF191970,
    MintCream = 0xFFF5FFFA,
    MistyRose = 0xFFFFE4E1,
    Moccasin = 0xFFFFE4B5,
    NavajoWhite = 0xFFFFDEAD,
    Navy = 0xFF000080,
    OldLace = 0xFFFDF5E6,
    Olive = 0xFF808000,
    OliveDrab = 0xFF6B8E23,
    Orange = 0xFFFFA500,
    OrangeRed = 0xFFFF4500,
    Orchid = 0xFFDA70D6,
    PaleGoldenrod = 0xFFEEE8AA,
    PaleGreen = 0xFF98FB98,
    PaleTurquoise = 0xFFAFEEEE,
    PaleVioletRed = 0xFFDB7093,
    PapayaWhip = 0xFFFFEFD5,
    PeachPuff = 0xFFFFDAB9,
    Peru = 0xFFCD853F,
    Pink = 0xFFFFC0CB,
    Plum = 0xFFDDA0DD,
    PowderBlue = 0xFFB0E0E6,
    Purple = 0xFF800080,
    Red = 0xFFFF0000,
    RosyBrown = 0xFFBC8F8F,
    RoyalBlue = 0xFF4169E1,
    SaddleBrown = 0xFF8B4513,
    Salmon = 0xFFFA8072,
    SandyBrown = 0xFFF4A460,
    SeaGreen = 0xFF2E8B57,
    SeaShell = 0xFFFFF5EE,
    Sienna = 0xFFA0522D,
    Silver = 0xFFC0C0C0,
    SkyBlue = 0xFF87CEEB,
    SlateBlue = 0xFF6A5ACD,
    SlateGray = 0xFF708090,
    Snow = 0xFFFFFAFA,
    SpringGreen = 0xFF00FF7F,
    SteelBlue = 0xFF4682B4,
    Tan = 0xFFD2B48C,
    Teal = 0xFF008080,
    Thistle = 0xFFD8BFD8,
    Tomato = 0xFFFF6347,
    Transparent = 0x00FFFFFF,
    Turquoise = 0xFF40E0D0,
    Violet = 0xFFEE82EE,
    Wheat = 0xFFF5DEB3,
    White = 0xFFFFFFFF,
    WhiteSmoke = 0xFFF5F5F5,
    Yellow = 0xFFFFFF00,
    YellowGreen = 0xFF9ACD32,
    UnknownColor = 0x00000001
}

internal static class KnownColors
{
    internal static KnownColor ColorStringToKnownColor(string colorString)
    {
        if (!string.IsNullOrEmpty(colorString))
        {
            // In case we're dealing with a lowercase character, we uppercase it
            var firstChar = colorString[0];
            if (firstChar is >= 'a' and <= 'z')
                firstChar ^= (char)0x20;

            switch (colorString.Length)
            {
                case 3:
                    if (colorString.Equals("Red", StringComparison.OrdinalIgnoreCase))
                        return KnownColor.Red;
                    if (colorString.Equals("Tan", StringComparison.OrdinalIgnoreCase))
                        return KnownColor.Tan;
                    break;
                case 4:
                    switch (firstChar)
                    {
                        case 'A':
                            if (colorString.Equals("Aqua", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Aqua;
                            break;
                        case 'B':
                            if (colorString.Equals("Blue", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Blue;
                            break;
                        case 'C':
                            if (colorString.Equals("Cyan", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Cyan;
                            break;
                        case 'G':
                            if (colorString.Equals("Gold", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Gold;
                            if (colorString.Equals("Gray", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Gray;
                            break;
                        case 'L':
                            if (colorString.Equals("Lime", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Lime;
                            break;
                        case 'N':
                            if (colorString.Equals("Navy", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Navy;
                            break;
                        case 'P':
                            if (colorString.Equals("Peru", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Peru;
                            if (colorString.Equals("Pink", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Pink;
                            if (colorString.Equals("Plum", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Plum;
                            break;
                        case 'S':
                            if (colorString.Equals("Snow", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Snow;
                            break;
                        case 'T':
                            if (colorString.Equals("Teal", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Teal;
                            break;
                    }

                    break;
                case 5:
                    switch (firstChar)
                    {
                        case 'A':
                            if (colorString.Equals("Azure", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Azure;
                            break;
                        case 'B':
                            if (colorString.Equals("Beige", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Beige;
                            if (colorString.Equals("Black", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Black;
                            if (colorString.Equals("Brown", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Brown;
                            break;
                        case 'C':
                            if (colorString.Equals("Coral", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Coral;
                            break;
                        case 'G':
                            if (colorString.Equals("Green", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Green;
                            break;
                        case 'I':
                            if (colorString.Equals("Ivory", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Ivory;
                            break;
                        case 'K':
                            if (colorString.Equals("Khaki", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Khaki;
                            break;
                        case 'L':
                            if (colorString.Equals("Linen", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Linen;
                            break;
                        case 'O':
                            if (colorString.Equals("Olive", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Olive;
                            break;
                        case 'W':
                            if (colorString.Equals("Wheat", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Wheat;
                            if (colorString.Equals("White", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.White;
                            break;
                    }

                    break;
                case 6:
                    switch (firstChar)
                    {
                        case 'B':
                            if (colorString.Equals("Bisque", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Bisque;
                            break;
                        case 'I':
                            if (colorString.Equals("Indigo", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Indigo;
                            break;
                        case 'M':
                            if (colorString.Equals("Maroon", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Maroon;
                            break;
                        case 'O':
                            if (colorString.Equals("Orange", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Orange;
                            if (colorString.Equals("Orchid", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Orchid;
                            break;
                        case 'P':
                            if (colorString.Equals("Purple", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Purple;
                            break;
                        case 'S':
                            if (colorString.Equals("Salmon", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Salmon;
                            if (colorString.Equals("Sienna", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Sienna;
                            if (colorString.Equals("Silver", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Silver;
                            break;
                        case 'T':
                            if (colorString.Equals("Tomato", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Tomato;
                            break;
                        case 'V':
                            if (colorString.Equals("Violet", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Violet;
                            break;
                        case 'Y':
                            if (colorString.Equals("Yellow", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Yellow;
                            break;
                    }

                    break;
                case 7:
                    switch (firstChar)
                    {
                        case 'C':
                            if (colorString.Equals("Crimson", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Crimson;
                            break;
                        case 'D':
                            if (colorString.Equals("DarkRed", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.DarkRed;
                            if (colorString.Equals("DimGray", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.DimGray;
                            break;
                        case 'F':
                            if (colorString.Equals("Fuchsia", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Fuchsia;
                            break;
                        case 'H':
                            if (colorString.Equals("HotPink", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.HotPink;
                            break;
                        case 'M':
                            if (colorString.Equals("Magenta", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Magenta;
                            break;
                        case 'O':
                            if (colorString.Equals("OldLace", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.OldLace;
                            break;
                        case 'S':
                            if (colorString.Equals("SkyBlue", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.SkyBlue;
                            break;
                        case 'T':
                            if (colorString.Equals("Thistle", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Thistle;
                            break;
                    }

                    break;
                case 8:
                    switch (firstChar)
                    {
                        case 'C':
                            if (colorString.Equals("Cornsilk", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Cornsilk;
                            break;
                        case 'D':
                            if (colorString.Equals("DarkBlue", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.DarkBlue;
                            if (colorString.Equals("DarkCyan", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.DarkCyan;
                            if (colorString.Equals("DarkGray", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.DarkGray;
                            if (colorString.Equals("DeepPink", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.DeepPink;
                            break;
                        case 'H':
                            if (colorString.Equals("Honeydew", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Honeydew;
                            break;
                        case 'L':
                            if (colorString.Equals("Lavender", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Lavender;
                            break;
                        case 'M':
                            if (colorString.Equals("Moccasin", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Moccasin;
                            break;
                        case 'S':
                            if (colorString.Equals("SeaGreen", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.SeaGreen;
                            if (colorString.Equals("SeaShell", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.SeaShell;
                            break;
                    }

                    break;
                case 9:
                    switch (firstChar)
                    {
                        case 'A':
                            if (colorString.Equals("AliceBlue", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.AliceBlue;
                            break;
                        case 'B':
                            if (colorString.Equals("BurlyWood", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.BurlyWood;
                            break;
                        case 'C':
                            if (colorString.Equals("CadetBlue", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.CadetBlue;
                            if (colorString.Equals("Chocolate", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Chocolate;
                            break;
                        case 'D':
                            if (colorString.Equals("DarkGreen", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.DarkGreen;
                            if (colorString.Equals("DarkKhaki", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.DarkKhaki;
                            break;
                        case 'F':
                            if (colorString.Equals("Firebrick", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Firebrick;
                            break;
                        case 'G':
                            if (colorString.Equals("Gainsboro", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Gainsboro;
                            if (colorString.Equals("Goldenrod", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Goldenrod;
                            break;
                        case 'I':
                            if (colorString.Equals("IndianRed", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.IndianRed;
                            break;
                        case 'L':
                            if (colorString.Equals("LawnGreen", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.LawnGreen;
                            if (colorString.Equals("LightBlue", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.LightBlue;
                            if (colorString.Equals("LightCyan", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.LightCyan;
                            if (colorString.Equals("LightGray", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.LightGray;
                            if (colorString.Equals("LightPink", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.LightPink;
                            if (colorString.Equals("LimeGreen", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.LimeGreen;
                            break;
                        case 'M':
                            if (colorString.Equals("MintCream", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.MintCream;
                            if (colorString.Equals("MistyRose", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.MistyRose;
                            break;
                        case 'O':
                            if (colorString.Equals("OliveDrab", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.OliveDrab;
                            if (colorString.Equals("OrangeRed", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.OrangeRed;
                            break;
                        case 'P':
                            if (colorString.Equals("PaleGreen", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.PaleGreen;
                            if (colorString.Equals("PeachPuff", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.PeachPuff;
                            break;
                        case 'R':
                            if (colorString.Equals("RosyBrown", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.RosyBrown;
                            if (colorString.Equals("RoyalBlue", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.RoyalBlue;
                            break;
                        case 'S':
                            if (colorString.Equals("SlateBlue", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.SlateBlue;
                            if (colorString.Equals("SlateGray", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.SlateGray;
                            if (colorString.Equals("SteelBlue", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.SteelBlue;
                            break;
                        case 'T':
                            if (colorString.Equals("Turquoise", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Turquoise;
                            break;
                    }

                    break;
                case 10:
                    switch (firstChar)
                    {
                        case 'A':
                            if (colorString.Equals("Aquamarine", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Aquamarine;
                            break;
                        case 'B':
                            if (colorString.Equals("BlueViolet", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.BlueViolet;
                            break;
                        case 'C':
                            if (colorString.Equals("Chartreuse", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Chartreuse;
                            break;
                        case 'D':
                            if (colorString.Equals("DarkOrange", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.DarkOrange;
                            if (colorString.Equals("DarkOrchid", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.DarkOrchid;
                            if (colorString.Equals("DarkSalmon", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.DarkSalmon;
                            if (colorString.Equals("DarkViolet", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.DarkViolet;
                            if (colorString.Equals("DodgerBlue", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.DodgerBlue;
                            break;
                        case 'G':
                            if (colorString.Equals("GhostWhite", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.GhostWhite;
                            break;
                        case 'L':
                            if (colorString.Equals("LightCoral", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.LightCoral;
                            if (colorString.Equals("LightGreen", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.LightGreen;
                            break;
                        case 'M':
                            if (colorString.Equals("MediumBlue", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.MediumBlue;
                            break;
                        case 'P':
                            if (colorString.Equals("PapayaWhip", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.PapayaWhip;
                            if (colorString.Equals("PowderBlue", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.PowderBlue;
                            break;
                        case 'S':
                            if (colorString.Equals("SandyBrown", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.SandyBrown;
                            break;
                        case 'W':
                            if (colorString.Equals("WhiteSmoke", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.WhiteSmoke;
                            break;
                    }

                    break;
                case 11:
                    switch (firstChar)
                    {
                        case 'D':
                            if (colorString.Equals("DarkMagenta", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.DarkMagenta;
                            if (colorString.Equals("DeepSkyBlue", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.DeepSkyBlue;
                            break;
                        case 'F':
                            if (colorString.Equals("FloralWhite", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.FloralWhite;
                            if (colorString.Equals("ForestGreen", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.ForestGreen;
                            break;
                        case 'G':
                            if (colorString.Equals("GreenYellow", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.GreenYellow;
                            break;
                        case 'L':
                            if (colorString.Equals("LightSalmon", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.LightSalmon;
                            if (colorString.Equals("LightYellow", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.LightYellow;
                            break;
                        case 'N':
                            if (colorString.Equals("NavajoWhite", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.NavajoWhite;
                            break;
                        case 'S':
                            if (colorString.Equals("SaddleBrown", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.SaddleBrown;
                            if (colorString.Equals("SpringGreen", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.SpringGreen;
                            break;
                        case 'T':
                            if (colorString.Equals("Transparent", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.Transparent;
                            break;
                        case 'Y':
                            if (colorString.Equals("YellowGreen", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.YellowGreen;
                            break;
                    }

                    break;
                case 12:
                    switch (firstChar)
                    {
                        case 'A':
                            if (colorString.Equals("AntiqueWhite", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.AntiqueWhite;
                            break;
                        case 'D':
                            if (colorString.Equals("DarkSeaGreen", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.DarkSeaGreen;
                            break;
                        case 'L':
                            if (colorString.Equals("LightSkyBlue", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.LightSkyBlue;
                            if (colorString.Equals("LemonChiffon", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.LemonChiffon;
                            break;
                        case 'M':
                            if (colorString.Equals("MediumOrchid", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.MediumOrchid;
                            if (colorString.Equals("MediumPurple", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.MediumPurple;
                            if (colorString.Equals("MidnightBlue", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.MidnightBlue;
                            break;
                    }

                    break;
                case 13:
                    switch (firstChar)
                    {
                        case 'D':
                            if (colorString.Equals("DarkSlateBlue", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.DarkSlateBlue;
                            if (colorString.Equals("DarkSlateGray", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.DarkSlateGray;
                            if (colorString.Equals("DarkGoldenrod", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.DarkGoldenrod;
                            if (colorString.Equals("DarkTurquoise", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.DarkTurquoise;
                            break;
                        case 'L':
                            if (colorString.Equals("LightSeaGreen", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.LightSeaGreen;
                            if (colorString.Equals("LavenderBlush", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.LavenderBlush;
                            break;
                        case 'P':
                            if (colorString.Equals("PaleGoldenrod", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.PaleGoldenrod;
                            if (colorString.Equals("PaleTurquoise", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.PaleTurquoise;
                            if (colorString.Equals("PaleVioletRed", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.PaleVioletRed;
                            break;
                    }

                    break;
                case 14:
                    switch (firstChar)
                    {
                        case 'B':
                            if (colorString.Equals("BlanchedAlmond", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.BlanchedAlmond;
                            break;
                        case 'C':
                            if (colorString.Equals("CornflowerBlue", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.CornflowerBlue;
                            break;
                        case 'D':
                            if (colorString.Equals("DarkOliveGreen", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.DarkOliveGreen;
                            break;
                        case 'L':
                            if (colorString.Equals("LightSlateGray", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.LightSlateGray;
                            if (colorString.Equals("LightSteelBlue", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.LightSteelBlue;
                            break;
                        case 'M':
                            if (colorString.Equals("MediumSeaGreen", StringComparison.OrdinalIgnoreCase))
                                return KnownColor.MediumSeaGreen;
                            break;
                    }

                    break;
                case 15:
                    if (colorString.Equals("MediumSlateBlue", StringComparison.OrdinalIgnoreCase))
                        return KnownColor.MediumSlateBlue;
                    if (colorString.Equals("MediumTurquoise", StringComparison.OrdinalIgnoreCase))
                        return KnownColor.MediumTurquoise;
                    if (colorString.Equals("MediumVioletRed", StringComparison.OrdinalIgnoreCase))
                        return KnownColor.MediumVioletRed;
                    break;
                case 16:
                    if (colorString.Equals("MediumAquamarine", StringComparison.OrdinalIgnoreCase))
                        return KnownColor.MediumAquamarine;
                    break;
                case 17:
                    if (colorString.Equals("MediumSpringGreen", StringComparison.OrdinalIgnoreCase))
                        return KnownColor.MediumSpringGreen;
                    break;
                case 20:
                    if (colorString.Equals("LightGoldenrodYellow", StringComparison.OrdinalIgnoreCase))
                        return KnownColor.LightGoldenrodYellow;
                    break;
            }
        }

        // colorString was null or not found
        return KnownColor.UnknownColor;
    }
#if !PBTCOMPILER

    public static SolidColorBrush ColorStringToKnownBrush(string s)
    {
        if (null != s)
        {
            var result = ColorStringToKnownColor(s);

            // If the result is UnknownColor, that means this string wasn't found
            if (result != KnownColor.UnknownColor)
                // Otherwise, return the appropriate SolidColorBrush
                return SolidColorBrushFromUint((uint)result);
        }

        return null;
    }

    public static bool IsKnownSolidColorBrush(SolidColorBrush scp)
    {
        lock (s_solidColorBrushCache)
        {
            return s_solidColorBrushCache.ContainsValue(scp);
        }
    }

    public static SolidColorBrush SolidColorBrushFromUint(uint argb)
    {
        SolidColorBrush scp = null;

        lock (s_solidColorBrushCache)
        {
            // Attempt to retrieve the color.  If it fails create it.
            if (!s_solidColorBrushCache.TryGetValue(argb, out scp))
            {
                scp = new SolidColorBrush(Color.FromUInt32(argb));
                scp.Freeze();
                s_solidColorBrushCache[argb] = scp;
            }
#if DEBUG
            else
            {
                s_count++;
            }
#endif
        }

        return scp;
    }

    internal static string MatchColor(string colorString, out bool isKnownColor, out bool isNumericColor,
        out bool isContextColor, out bool isScRgbColor)
    {
        var trimmedString = colorString.Trim();

        if ((trimmedString.Length == 4 ||
             trimmedString.Length == 5 ||
             trimmedString.Length == 7 ||
             trimmedString.Length == 9) &&
            trimmedString[0] == '#')
        {
            isNumericColor = true;
            isScRgbColor = false;
            isKnownColor = false;
            isContextColor = false;
            return trimmedString;
        }

        isNumericColor = false;

        if (trimmedString.StartsWith("sc#", StringComparison.Ordinal))
        {
            isNumericColor = false;
            isScRgbColor = true;
            isKnownColor = false;
            isContextColor = false;
        }
        else
        {
            isScRgbColor = false;
        }

        if (trimmedString.StartsWith(Parsers.s_ContextColor, StringComparison.OrdinalIgnoreCase))
        {
            isContextColor = true;
            isScRgbColor = false;
            isKnownColor = false;
            return trimmedString;
        }

        isContextColor = false;
        isKnownColor = true;

        return trimmedString;
    }
#endif

#if !PBTCOMPILER
    internal static KnownColor ArgbStringToKnownColor(string argbString)
    {
        ArgumentNullException.ThrowIfNull(argbString);

        var argbSpan = argbString.AsSpan().Trim();

        // Use NumberStyles.AllowHexSpecifier instead of NumberStyles.HexNumber because NumberStyles.HexNumber
        // trims the whitespaces when we already trim it in the code above and we don't consider values
        // with whitespaces between the "#" and the hex value to be valid values.
        if (argbSpan.StartsWith('#') && uint.TryParse(argbSpan[1..], NumberStyles.AllowHexSpecifier,
                CultureInfo.InvariantCulture, out var uintValue))
        {
            var color = (KnownColor)uintValue;

            if (Enum.IsDefined(color))
                return color;
        }

        return KnownColor.UnknownColor;
    }
#if DEBUG
    private static int s_count;
#endif

    private static readonly Dictionary<uint, SolidColorBrush> s_solidColorBrushCache = new();
#endif
}

#if !PBTCOMPILER
public sealed class Colors
{
    // Colors only has static members, so it shouldn't be constructable.
    private Colors()
    {
    }


    public static Color AliceBlue => Color.FromUInt32((uint)KnownColor.AliceBlue);

    public static Color AntiqueWhite => Color.FromUInt32((uint)KnownColor.AntiqueWhite);

    public static Color Aqua => Color.FromUInt32((uint)KnownColor.Aqua);

    public static Color Aquamarine => Color.FromUInt32((uint)KnownColor.Aquamarine);

    public static Color Azure => Color.FromUInt32((uint)KnownColor.Azure);

    public static Color Beige => Color.FromUInt32((uint)KnownColor.Beige);

    public static Color Bisque => Color.FromUInt32((uint)KnownColor.Bisque);

    public static Color Black => Color.FromUInt32((uint)KnownColor.Black);

    public static Color BlanchedAlmond => Color.FromUInt32((uint)KnownColor.BlanchedAlmond);

    public static Color Blue => Color.FromUInt32((uint)KnownColor.Blue);

    public static Color BlueViolet => Color.FromUInt32((uint)KnownColor.BlueViolet);

    public static Color Brown => Color.FromUInt32((uint)KnownColor.Brown);

    public static Color BurlyWood => Color.FromUInt32((uint)KnownColor.BurlyWood);

    public static Color CadetBlue => Color.FromUInt32((uint)KnownColor.CadetBlue);

    public static Color Chartreuse => Color.FromUInt32((uint)KnownColor.Chartreuse);

    public static Color Chocolate => Color.FromUInt32((uint)KnownColor.Chocolate);

    public static Color Coral => Color.FromUInt32((uint)KnownColor.Coral);

    public static Color CornflowerBlue => Color.FromUInt32((uint)KnownColor.CornflowerBlue);

    public static Color Cornsilk => Color.FromUInt32((uint)KnownColor.Cornsilk);

    public static Color Crimson => Color.FromUInt32((uint)KnownColor.Crimson);

    public static Color Cyan => Color.FromUInt32((uint)KnownColor.Cyan);

    public static Color DarkBlue => Color.FromUInt32((uint)KnownColor.DarkBlue);

    public static Color DarkCyan => Color.FromUInt32((uint)KnownColor.DarkCyan);

    public static Color DarkGoldenrod => Color.FromUInt32((uint)KnownColor.DarkGoldenrod);

    public static Color DarkGray => Color.FromUInt32((uint)KnownColor.DarkGray);

    public static Color DarkGreen => Color.FromUInt32((uint)KnownColor.DarkGreen);

    public static Color DarkKhaki => Color.FromUInt32((uint)KnownColor.DarkKhaki);

    public static Color DarkMagenta => Color.FromUInt32((uint)KnownColor.DarkMagenta);

    public static Color DarkOliveGreen => Color.FromUInt32((uint)KnownColor.DarkOliveGreen);

    public static Color DarkOrange => Color.FromUInt32((uint)KnownColor.DarkOrange);

    public static Color DarkOrchid => Color.FromUInt32((uint)KnownColor.DarkOrchid);

    public static Color DarkRed => Color.FromUInt32((uint)KnownColor.DarkRed);

    public static Color DarkSalmon => Color.FromUInt32((uint)KnownColor.DarkSalmon);

    public static Color DarkSeaGreen => Color.FromUInt32((uint)KnownColor.DarkSeaGreen);

    public static Color DarkSlateBlue => Color.FromUInt32((uint)KnownColor.DarkSlateBlue);

    public static Color DarkSlateGray => Color.FromUInt32((uint)KnownColor.DarkSlateGray);

    public static Color DarkTurquoise => Color.FromUInt32((uint)KnownColor.DarkTurquoise);

    public static Color DarkViolet => Color.FromUInt32((uint)KnownColor.DarkViolet);

    public static Color DeepPink => Color.FromUInt32((uint)KnownColor.DeepPink);

    public static Color DeepSkyBlue => Color.FromUInt32((uint)KnownColor.DeepSkyBlue);

    public static Color DimGray => Color.FromUInt32((uint)KnownColor.DimGray);

    public static Color DodgerBlue => Color.FromUInt32((uint)KnownColor.DodgerBlue);

    public static Color Firebrick => Color.FromUInt32((uint)KnownColor.Firebrick);

    public static Color FloralWhite => Color.FromUInt32((uint)KnownColor.FloralWhite);

    public static Color ForestGreen => Color.FromUInt32((uint)KnownColor.ForestGreen);

    public static Color Fuchsia => Color.FromUInt32((uint)KnownColor.Fuchsia);

    public static Color Gainsboro => Color.FromUInt32((uint)KnownColor.Gainsboro);

    public static Color GhostWhite => Color.FromUInt32((uint)KnownColor.GhostWhite);

    public static Color Gold => Color.FromUInt32((uint)KnownColor.Gold);

    public static Color Goldenrod => Color.FromUInt32((uint)KnownColor.Goldenrod);

    public static Color Gray => Color.FromUInt32((uint)KnownColor.Gray);

    public static Color Green => Color.FromUInt32((uint)KnownColor.Green);

    public static Color GreenYellow => Color.FromUInt32((uint)KnownColor.GreenYellow);

    public static Color Honeydew => Color.FromUInt32((uint)KnownColor.Honeydew);

    public static Color HotPink => Color.FromUInt32((uint)KnownColor.HotPink);

    public static Color IndianRed => Color.FromUInt32((uint)KnownColor.IndianRed);

    public static Color Indigo => Color.FromUInt32((uint)KnownColor.Indigo);

    public static Color Ivory => Color.FromUInt32((uint)KnownColor.Ivory);

    public static Color Khaki => Color.FromUInt32((uint)KnownColor.Khaki);

    public static Color Lavender => Color.FromUInt32((uint)KnownColor.Lavender);

    public static Color LavenderBlush => Color.FromUInt32((uint)KnownColor.LavenderBlush);

    public static Color LawnGreen => Color.FromUInt32((uint)KnownColor.LawnGreen);

    public static Color LemonChiffon => Color.FromUInt32((uint)KnownColor.LemonChiffon);

    public static Color LightBlue => Color.FromUInt32((uint)KnownColor.LightBlue);

    public static Color LightCoral => Color.FromUInt32((uint)KnownColor.LightCoral);

    public static Color LightCyan => Color.FromUInt32((uint)KnownColor.LightCyan);

    public static Color LightGoldenrodYellow => Color.FromUInt32((uint)KnownColor.LightGoldenrodYellow);

    public static Color LightGray => Color.FromUInt32((uint)KnownColor.LightGray);

    public static Color LightGreen => Color.FromUInt32((uint)KnownColor.LightGreen);

    public static Color LightPink => Color.FromUInt32((uint)KnownColor.LightPink);

    public static Color LightSalmon => Color.FromUInt32((uint)KnownColor.LightSalmon);

    public static Color LightSeaGreen => Color.FromUInt32((uint)KnownColor.LightSeaGreen);

    public static Color LightSkyBlue => Color.FromUInt32((uint)KnownColor.LightSkyBlue);

    public static Color LightSlateGray => Color.FromUInt32((uint)KnownColor.LightSlateGray);

    public static Color LightSteelBlue => Color.FromUInt32((uint)KnownColor.LightSteelBlue);

    public static Color LightYellow => Color.FromUInt32((uint)KnownColor.LightYellow);

    public static Color Lime => Color.FromUInt32((uint)KnownColor.Lime);

    public static Color LimeGreen => Color.FromUInt32((uint)KnownColor.LimeGreen);

    public static Color Linen => Color.FromUInt32((uint)KnownColor.Linen);

    public static Color Magenta => Color.FromUInt32((uint)KnownColor.Magenta);

    public static Color Maroon => Color.FromUInt32((uint)KnownColor.Maroon);

    public static Color MediumAquamarine => Color.FromUInt32((uint)KnownColor.MediumAquamarine);

    public static Color MediumBlue => Color.FromUInt32((uint)KnownColor.MediumBlue);

    public static Color MediumOrchid => Color.FromUInt32((uint)KnownColor.MediumOrchid);

    public static Color MediumPurple => Color.FromUInt32((uint)KnownColor.MediumPurple);

    public static Color MediumSeaGreen => Color.FromUInt32((uint)KnownColor.MediumSeaGreen);

    public static Color MediumSlateBlue => Color.FromUInt32((uint)KnownColor.MediumSlateBlue);

    public static Color MediumSpringGreen => Color.FromUInt32((uint)KnownColor.MediumSpringGreen);

    public static Color MediumTurquoise => Color.FromUInt32((uint)KnownColor.MediumTurquoise);

    public static Color MediumVioletRed => Color.FromUInt32((uint)KnownColor.MediumVioletRed);

    public static Color MidnightBlue => Color.FromUInt32((uint)KnownColor.MidnightBlue);

    public static Color MintCream => Color.FromUInt32((uint)KnownColor.MintCream);

    public static Color MistyRose => Color.FromUInt32((uint)KnownColor.MistyRose);

    public static Color Moccasin => Color.FromUInt32((uint)KnownColor.Moccasin);

    public static Color NavajoWhite => Color.FromUInt32((uint)KnownColor.NavajoWhite);

    public static Color Navy => Color.FromUInt32((uint)KnownColor.Navy);

    public static Color OldLace => Color.FromUInt32((uint)KnownColor.OldLace);

    public static Color Olive => Color.FromUInt32((uint)KnownColor.Olive);

    public static Color OliveDrab => Color.FromUInt32((uint)KnownColor.OliveDrab);

    public static Color Orange => Color.FromUInt32((uint)KnownColor.Orange);

    public static Color OrangeRed => Color.FromUInt32((uint)KnownColor.OrangeRed);

    public static Color Orchid => Color.FromUInt32((uint)KnownColor.Orchid);

    public static Color PaleGoldenrod => Color.FromUInt32((uint)KnownColor.PaleGoldenrod);

    public static Color PaleGreen => Color.FromUInt32((uint)KnownColor.PaleGreen);

    public static Color PaleTurquoise => Color.FromUInt32((uint)KnownColor.PaleTurquoise);

    public static Color PaleVioletRed => Color.FromUInt32((uint)KnownColor.PaleVioletRed);

    public static Color PapayaWhip => Color.FromUInt32((uint)KnownColor.PapayaWhip);

    public static Color PeachPuff => Color.FromUInt32((uint)KnownColor.PeachPuff);

    public static Color Peru => Color.FromUInt32((uint)KnownColor.Peru);

    public static Color Pink => Color.FromUInt32((uint)KnownColor.Pink);

    public static Color Plum => Color.FromUInt32((uint)KnownColor.Plum);

    public static Color PowderBlue => Color.FromUInt32((uint)KnownColor.PowderBlue);

    public static Color Purple => Color.FromUInt32((uint)KnownColor.Purple);

    public static Color Red => Color.FromUInt32((uint)KnownColor.Red);

    public static Color RosyBrown => Color.FromUInt32((uint)KnownColor.RosyBrown);

    public static Color RoyalBlue => Color.FromUInt32((uint)KnownColor.RoyalBlue);

    public static Color SaddleBrown => Color.FromUInt32((uint)KnownColor.SaddleBrown);

    public static Color Salmon => Color.FromUInt32((uint)KnownColor.Salmon);

    public static Color SandyBrown => Color.FromUInt32((uint)KnownColor.SandyBrown);

    public static Color SeaGreen => Color.FromUInt32((uint)KnownColor.SeaGreen);

    public static Color SeaShell => Color.FromUInt32((uint)KnownColor.SeaShell);

    public static Color Sienna => Color.FromUInt32((uint)KnownColor.Sienna);

    public static Color Silver => Color.FromUInt32((uint)KnownColor.Silver);

    public static Color SkyBlue => Color.FromUInt32((uint)KnownColor.SkyBlue);

    public static Color SlateBlue => Color.FromUInt32((uint)KnownColor.SlateBlue);

    public static Color SlateGray => Color.FromUInt32((uint)KnownColor.SlateGray);

    public static Color Snow => Color.FromUInt32((uint)KnownColor.Snow);

    public static Color SpringGreen => Color.FromUInt32((uint)KnownColor.SpringGreen);

    public static Color SteelBlue => Color.FromUInt32((uint)KnownColor.SteelBlue);

    public static Color Tan => Color.FromUInt32((uint)KnownColor.Tan);

    public static Color Teal => Color.FromUInt32((uint)KnownColor.Teal);

    public static Color Thistle => Color.FromUInt32((uint)KnownColor.Thistle);

    public static Color Tomato => Color.FromUInt32((uint)KnownColor.Tomato);

    public static Color Transparent => Color.FromUInt32((uint)KnownColor.Transparent);

    public static Color Turquoise => Color.FromUInt32((uint)KnownColor.Turquoise);

    public static Color Violet => Color.FromUInt32((uint)KnownColor.Violet);

    public static Color Wheat => Color.FromUInt32((uint)KnownColor.Wheat);

    public static Color White => Color.FromUInt32((uint)KnownColor.White);

    public static Color WhiteSmoke => Color.FromUInt32((uint)KnownColor.WhiteSmoke);

    public static Color Yellow => Color.FromUInt32((uint)KnownColor.Yellow);

    public static Color YellowGreen => Color.FromUInt32((uint)KnownColor.YellowGreen);
}
#endif