// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Public enumeration of text and font properties. 
//


namespace System.Windows;

public enum BaselineAlignment
{
    Top,

    Center,

    Bottom,

    Baseline,

    TextTop,

    TextBottom,

    Subscript,

    Superscript
}

[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public enum TextAlignment
{
    Left,

    Right,

    Center,

    Justify
}

[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public enum FlowDirection
{
    LeftToRight,

    RightToLeft
}

public enum LineBreakCondition
{
    BreakDesired,

    BreakPossible,

    BreakRestrained,

    BreakAlways
}

public enum TextMarkerStyle
{
    None,

    Disc,

    Circle,

    Square,

    Box,

    LowerRoman,

    UpperRoman,

    LowerLatin,

    UpperLatin,

    Decimal
}

[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public enum TextWrapping
{
    WrapWithOverflow,

    NoWrap,

    Wrap
}

[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public enum TextTrimming
{
    None,

    CharacterEllipsis,

    WordEllipsis
}

public enum FontVariants
{
    Normal,
    Superscript,
    Subscript,
    Ordinal,
    Inferior,
    Ruby
}

public enum FontCapitals
{
    Normal,
    AllSmallCaps,
    SmallCaps,
    AllPetiteCaps,
    PetiteCaps,
    Unicase,
    Titling
}

public enum FontFraction
{
    Normal,
    Slashed,
    Stacked
}

public enum FontNumeralStyle
{
    Normal,
    Lining,
    OldStyle
}

public enum FontNumeralAlignment
{
    Normal,
    Proportional,
    Tabular
}

public enum FontEastAsianWidths
{
    Normal,
    Proportional,
    Full,
    Half,
    Third,
    Quarter
}

public enum FontEastAsianLanguage
{
    Normal,
    Jis78,
    Jis83,
    Jis90,
    Jis04,
    HojoKanji,
    NlcKanji,
    Simplified,
    Traditional,
    TraditionalNames
}