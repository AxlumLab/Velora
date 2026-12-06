// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//              Abstract classes FixedPageInfo and GlyphRunInfo for retrieving
//              glyph run information from a fixed-format page.
//

using System.Windows;

namespace MS.Internal;

internal abstract class FixedPageInfo
{
    internal abstract int GlyphRunCount { get; }
    internal abstract GlyphRunInfo GlyphRunAtPosition(int position);
}

internal abstract class GlyphRunInfo
{
    internal abstract Point StartPosition { get; }

    internal abstract Point EndPosition { get; }


    internal abstract double WidthEmFontSize { get; }

    internal abstract double HeightEmFontSize { get; }

    internal abstract bool GlyphsHaveSidewaysOrientation { get; }

    internal abstract int BidiLevel { get; }

    internal abstract uint LanguageID { get; }

    internal abstract string UnicodeString { get; }
}