// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using MS.Internal.TextFormatting;

namespace System.Windows.Media.TextFormatting;

public class TextSimpleMarkerProperties : TextMarkerProperties
{
    public TextSimpleMarkerProperties(
        TextMarkerStyle style,
        double offset,
        int autoNumberingIndex,
        TextParagraphProperties textParagraphProperties
    )
    {
        ArgumentNullException.ThrowIfNull(textParagraphProperties);

        Offset = offset;

        if (style != TextMarkerStyle.None)
        {
            if (TextMarkerSource.IsKnownSymbolMarkerStyle(style))
            {
                // autoNumberingIndex is ignored
            }
            else if (TextMarkerSource.IsKnownIndexMarkerStyle(style))
            {
                // validate autoNumberingIndex
                ArgumentOutOfRangeException.ThrowIfNegativeOrZero(autoNumberingIndex);
            }
            else
            {
                // invalid style
                throw new ArgumentException(SR.Format(SR.Enum_Invalid, typeof(TextMarkerStyle)), nameof(style));
            }

            TextSource = new TextMarkerSource(
                textParagraphProperties,
                style,
                autoNumberingIndex
            );
        }
    }


    public sealed override double Offset { get; }


    public sealed override TextSource TextSource { get; }
}