// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Implementation of text symbol for characters
//
//  Spec:      Text Formatting API.doc
//
//


using System.Globalization;
using MS.Internal.Shaping;
using MS.Internal.Text.TextInterface;
using MS.Internal.TextFormatting;

namespace System.Windows.Media.TextFormatting;

public unsafe class TextCharacters : TextRun, ITextSymbols, IShapeableTextCollector
{
    private CharacterBufferReference _characterBufferReference;


    public TextCharacters(
        char[] characterArray,
        int offsetToFirstChar,
        int length,
        TextRunProperties textRunProperties
    ) :
        this(
            new CharacterBufferReference(characterArray, offsetToFirstChar),
            length,
            textRunProperties
        )
    {
    }


    public TextCharacters(
        string characterString,
        TextRunProperties textRunProperties
    ) :
        this(
            characterString,
            0, // offserToFirstChar
            characterString == null ? 0 : characterString.Length,
            textRunProperties
        )
    {
    }


    public TextCharacters(
        string characterString,
        int offsetToFirstChar,
        int length,
        TextRunProperties textRunProperties
    ) :
        this(
            new CharacterBufferReference(characterString, offsetToFirstChar),
            length,
            textRunProperties
        )
    {
    }


    [CLSCompliant(false)]
    public TextCharacters(
        char* unsafeCharacterString,
        int length,
        TextRunProperties textRunProperties
    ) :
        this(
            new CharacterBufferReference(unsafeCharacterString, length),
            length,
            textRunProperties
        )
    {
    }


    private TextCharacters(
        CharacterBufferReference characterBufferReference,
        int length,
        TextRunProperties textRunProperties
    )
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);
        ArgumentNullException.ThrowIfNull(textRunProperties);

        if (textRunProperties.Typeface == null) throw new ArgumentNullException("textRunProperties.Typeface");

        if (textRunProperties.CultureInfo == null) throw new ArgumentNullException("textRunProperties.CultureInfo");

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(textRunProperties.FontRenderingEmSize);

        _characterBufferReference = characterBufferReference;
        Length = length;
        Properties = textRunProperties;
    }


    public sealed override CharacterBufferReference CharacterBufferReference => _characterBufferReference;


    public sealed override int Length { get; }


    public sealed override TextRunProperties Properties { get; }


    void IShapeableTextCollector.Add(
        IList<TextShapeableSymbols> shapeables,
        CharacterBufferRange characterBufferRange,
        TextRunProperties textRunProperties,
        ItemProps textItem,
        ShapeTypeface shapeTypeface,
        double emScale,
        bool nullShape,
        TextFormattingMode textFormattingMode
    )
    {
        Debug.Assert(shapeables != null);

        shapeables.Add(
            new TextShapeableCharacters(
                characterBufferRange,
                textRunProperties,
                textRunProperties.FontRenderingEmSize * emScale,
                textItem,
                shapeTypeface,
                nullShape,
                textFormattingMode,
                false
            )
        );
    }


    IList<TextShapeableSymbols> ITextSymbols.GetTextShapeableSymbols(
        GlyphingCache glyphingCache,
        CharacterBufferReference characterBufferReference,
        int length,
        bool rightToLeft,
        bool isRightToLeftParagraph,
        CultureInfo digitCulture,
        TextModifierScope textModifierScope,
        TextFormattingMode textFormattingMode,
        bool isSideways
    )
    {
        if (characterBufferReference.CharacterBuffer == null)
            throw new ArgumentNullException("characterBufferReference.CharacterBuffer");

        var offsetToFirstChar =
            characterBufferReference.OffsetToFirstChar - _characterBufferReference.OffsetToFirstChar;

        Debug.Assert(characterBufferReference.CharacterBuffer == _characterBufferReference.CharacterBuffer);
        Debug.Assert(offsetToFirstChar >= 0 && offsetToFirstChar < Length);

        if (length < 0
            || offsetToFirstChar + length > Length)
            length = Length - offsetToFirstChar;

        // Get the actual text run properties in effect, after invoking any
        // text modifiers that may be in scope.
        var textRunProperties = Properties;
        if (textModifierScope != null) textRunProperties = textModifierScope.ModifyProperties(textRunProperties);

        if (!rightToLeft)
            // Fast loop early out for run with all non-complex characters
            // which can be optimized by not going thru shaping engine.
            if (textRunProperties.Typeface.CheckFastPathNominalGlyphs(
                    new CharacterBufferRange(characterBufferReference, length),
                    textRunProperties.FontRenderingEmSize,
                    (float)textRunProperties.PixelsPerDip,
                    1.0,
                    double.MaxValue, // widthMax
                    true, // keepAWord
                    digitCulture != null,
                    CultureMapper.GetSpecificCulture(textRunProperties.CultureInfo),
                    textFormattingMode,
                    isSideways,
                    false, //breakOnTabs
                    out var nominalLength
                ) && length == nominalLength)
                return new TextShapeableCharacters[]
                {
                    new(
                        new CharacterBufferRange(characterBufferReference, nominalLength),
                        textRunProperties,
                        textRunProperties.FontRenderingEmSize,
                        new ItemProps(),
                        null, // shapeTypeface (no shaping required)
                        false, // nullShape,
                        textFormattingMode,
                        isSideways
                    )
                };

        IList<TextShapeableSymbols> shapeables = new List<TextShapeableSymbols>(2);

        glyphingCache.GetShapeableText(
            textRunProperties.Typeface,
            characterBufferReference,
            length,
            textRunProperties,
            digitCulture,
            isRightToLeftParagraph,
            shapeables,
            this,
            textFormattingMode
        );

        return shapeables;
    }
}