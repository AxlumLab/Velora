// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Holds the information regarding the matched text from text search
//

namespace System.Windows.Controls;

internal class MatchedTextInfo
{
    static MatchedTextInfo()
    {
        NoMatch = new MatchedTextInfo(-1, null, 0, 0);
    }

    internal MatchedTextInfo(int matchedItemIndex, string matchedText, int matchedPrefixLength,
        int textExcludingPrefixLength)
    {
        MatchedItemIndex = matchedItemIndex;
        MatchedText = matchedText;
        MatchedPrefixLength = matchedPrefixLength;
        TextExcludingPrefixLength = textExcludingPrefixLength;
    }


    internal static MatchedTextInfo NoMatch { get; }

    internal string MatchedText { get; }

    internal int MatchedItemIndex { get; }

    internal int MatchedPrefixLength { get; }

    internal int TextExcludingPrefixLength { get; }
}