// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Cache of text and text properties of run
//
//  Spec:      Text Formatting API.doc
//
//


using MS.Internal.TextFormatting;

namespace System.Windows.Media.TextFormatting;

public sealed class TextRunCache
{
    public void Change(
        int textSourceCharacterIndex,
        int addition,
        int removal
    )
    {
        Imp?.Change(
            textSourceCharacterIndex,
            addition,
            removal
        );
    }


    public void Invalidate()
    {
        if (Imp != null) Imp = null;
    }


#if OPTIMALBREAK_API
    public IList<TextSpan<TextRun>> GetTextRunSpans()
#else
    internal IList<TextSpan<TextRun>> GetTextRunSpans()
#endif
    {
        if (Imp != null) return Imp.GetTextRunSpans();

        // otherwise, return an empty collection
        return Array.Empty<TextSpan<TextRun>>();
    }


    internal TextRunCacheImp Imp { get; set; }
}