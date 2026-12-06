// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Text source callback methods
//
//  Spec:      Text Formatting API.doc
//
//

using MS.Internal.FontCache;

namespace System.Windows.Media.TextFormatting;

public abstract class TextSource
{
    public double PixelsPerDip { get; set; } = Util.PixelsPerDip;

    public abstract TextRun GetTextRun(
        int textSourceCharacterIndex
    );


    public abstract TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(
        int textSourceCharacterIndexLimit
    );


    public abstract int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(
        int textSourceCharacterIndex
    );
}