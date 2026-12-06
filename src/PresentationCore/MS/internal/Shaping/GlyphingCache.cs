// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: High level glyphing cache
//
//

using System.Globalization;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using MS.Internal.Text.TextInterface;
using MS.Internal.TextFormatting;

namespace MS.Internal.Shaping;

internal class GlyphingCache
{
    private readonly SizeLimitedCache<Typeface, TypefaceMap> _sizeLimitedCache;

    internal GlyphingCache(int capacity)
    {
        _sizeLimitedCache = new SizeLimitedCache<Typeface, TypefaceMap>(capacity);
    }

    internal void GetShapeableText(
        Typeface typeface,
        CharacterBufferReference characterBufferReference,
        int stringLength,
        TextRunProperties textRunProperties,
        CultureInfo digitCulture,
        bool isRightToLeftParagraph,
        IList<TextShapeableSymbols> shapeableList,
        IShapeableTextCollector collector,
        TextFormattingMode textFormattingMode
    )
    {
        if (!typeface.Symbol)
        {
            Lookup(typeface).GetShapeableText(
                characterBufferReference,
                stringLength,
                textRunProperties,
                digitCulture,
                isRightToLeftParagraph,
                shapeableList,
                collector,
                textFormattingMode
            );
        }
        else
        {
            // It's a non-Unicode ("symbol") font, where code points have non-standard meanings. We
            // therefore want to bypass the usual itemization and font linking. Instead, just map
            // everything to the default script and first GlyphTypeface.

            ShapeTypeface shapeTypeface = new(
                typeface.TryGetGlyphTypeface(),
                null // device font
            );

            collector.Add(
                shapeableList,
                new CharacterBufferRange(characterBufferReference, stringLength),
                textRunProperties,
                new ItemProps(),
                shapeTypeface,
                1.0, // scale in Em
                false, // null shape
                textFormattingMode
            );
        }
    }

    private TypefaceMap Lookup(Typeface key)
    {
        var typefaceMap = _sizeLimitedCache.Get(key);
        if (typefaceMap == null)
        {
            typefaceMap = new TypefaceMap(
                key.FontFamily,
                key.FallbackFontFamily,
                key.CanonicalStyle,
                key.CanonicalWeight,
                key.CanonicalStretch,
                key.NullFont
            );

            _sizeLimitedCache.Add(
                key,
                typefaceMap,
                false // is not permanent in the cache.
            );
        }

        return typefaceMap;
    }
}