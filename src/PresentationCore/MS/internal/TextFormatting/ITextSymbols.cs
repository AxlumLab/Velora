// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Definition of text symbols
//
//  Spec:      Text Formatting API.doc
//
//


using System.Globalization;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using MS.Internal.Shaping;

namespace MS.Internal.TextFormatting;

internal interface ITextSymbols
{
    IList<TextShapeableSymbols> GetTextShapeableSymbols(
        GlyphingCache glyphingCache,
        CharacterBufferReference characterBufferReference,
        int characterLength,
        bool rightToLeft,
        bool isRightToLeftParagraph,
        CultureInfo digitCulture,
        TextModifierScope textModifierScope,
        TextFormattingMode textFormattingMode,
        bool isSideways
    );
}