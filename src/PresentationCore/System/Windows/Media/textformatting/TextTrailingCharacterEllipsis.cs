// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Implementation of text collapsing properties for whole line trailing character ellipsis
//
//  Spec:      Text Formatting API.doc
//
//

namespace System.Windows.Media.TextFormatting;

public class TextTrailingCharacterEllipsis : TextCollapsingProperties
{
    private const string StringHorizontalEllipsis = "\x2026";


    public TextTrailingCharacterEllipsis(
        double width,
        TextRunProperties textRunProperties
    )
    {
        Width = width;
        Symbol = new TextCharacters(StringHorizontalEllipsis, textRunProperties);
    }


    public sealed override double Width { get; }


    public sealed override TextRun Symbol { get; }


    public sealed override TextCollapsingStyle Style => TextCollapsingStyle.TrailingCharacter;
}