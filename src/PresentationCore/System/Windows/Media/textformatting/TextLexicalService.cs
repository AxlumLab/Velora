// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Class abstraction for lexical analysis services such as word-breaking
//             or hyphenation.
//
//

using System.Globalization;

namespace System.Windows.Media.TextFormatting;

#if HYPHENATION_API
public abstract class TextLexicalService
#else
internal abstract class TextLexicalService
#endif
{
    public abstract bool IsCultureSupported(CultureInfo culture);


    public abstract TextLexicalBreaks AnalyzeText(
        char[] characterSource,
        int length,
        CultureInfo textCulture
    );
}