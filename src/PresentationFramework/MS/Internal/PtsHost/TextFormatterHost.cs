// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: TextFormatter host.
//


using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace MS.Internal.PtsHost;

internal sealed class TextFormatterHost : TextSource
{
    internal LineBase Context;

    internal TextFormatter TextFormatter;

    internal TextFormatterHost(TextFormatter textFormatter, TextFormattingMode textFormattingMode, double pixelsPerDip)
    {
        if (textFormatter == null)
            TextFormatter = TextFormatter.FromCurrentDispatcher(textFormattingMode);
        else
            TextFormatter = textFormatter;

        PixelsPerDip = pixelsPerDip;
    }

    public override TextRun GetTextRun(int textSourceCharacterIndex)
    {
        Debug.Assert(Context != null, "TextFormatter host is not initialized.");
        Debug.Assert(textSourceCharacterIndex >= 0, "Character index must be non-negative.");
        var run = Context.GetTextRun(textSourceCharacterIndex);
        run.Properties?.PixelsPerDip = PixelsPerDip;

        return run;
    }

    public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit)
    {
        Debug.Assert(Context != null, "TextFormatter host is not initialized.");
        Debug.Assert(textSourceCharacterIndexLimit >= 0, "Character index must be non-negative.");
        return Context.GetPrecedingText(textSourceCharacterIndexLimit);
    }

    public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(
        int textSourceCharacterIndex
    )
    {
        Debug.Assert(Context != null, "TextFormatter host is not initialized.");
        Debug.Assert(textSourceCharacterIndex >= 0, "Character index must be non-negative.");
        return Context.GetTextEffectCharacterIndexFromTextSourceCharacterIndex(textSourceCharacterIndex);
    }
}