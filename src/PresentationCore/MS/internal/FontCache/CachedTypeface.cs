// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: CachedTypeface
//
//

using System.Windows;
using MS.Internal.FontFace;

namespace MS.Internal.FontCache;

internal class CachedTypeface
{
    internal CachedTypeface(
        FontStyle canonicalStyle,
        FontWeight canonicalWeight,
        FontStretch canonicalStretch,
        IFontFamily firstFontFamily,
        ITypefaceMetrics typefaceMetrics,
        bool nullFont
    )
    {
        CanonicalStyle = canonicalStyle;
        CanonicalWeight = canonicalWeight;
        CanonicalStretch = canonicalStretch;

        Invariant.Assert(firstFontFamily != null && typefaceMetrics != null);

        FirstFontFamily = firstFontFamily;
        TypefaceMetrics = typefaceMetrics;
        NullFont = nullFont;
    }

    internal FontStyle CanonicalStyle { get; }

    internal FontWeight CanonicalWeight { get; }

    internal FontStretch CanonicalStretch { get; }

    internal IFontFamily FirstFontFamily { get; }

    internal ITypefaceMetrics TypefaceMetrics { get; }

    internal bool NullFont { get; }
}