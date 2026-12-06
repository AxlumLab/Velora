// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: IndexedGlyphRun class
//
//

namespace System.Windows.Media.TextFormatting;

public sealed class IndexedGlyphRun
{
    internal IndexedGlyphRun(
        int textSourceCharacterIndex,
        int textSourceCharacterLength,
        GlyphRun glyphRun
    )
    {
        TextSourceCharacterIndex = textSourceCharacterIndex;
        TextSourceLength = textSourceCharacterLength;
        GlyphRun = glyphRun;
    }


    public int TextSourceCharacterIndex { get; }

    public int TextSourceLength { get; }

    public GlyphRun GlyphRun { get; }
}