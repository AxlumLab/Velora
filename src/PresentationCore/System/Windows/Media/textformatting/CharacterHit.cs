// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: The CharacterHit structure represents information about a character hit
// within a glyph run - the index of the first character that got hit and the information
// about leading or trailing edge.
//
//              See spec at "Glyph Run hit testing and caret placement API.htm#CharacterHit.doc"
// 
//
//


namespace System.Windows.Media.TextFormatting;

public struct CharacterHit : IEquatable<CharacterHit>
{
    public CharacterHit(int firstCharacterIndex, int trailingLength)
    {
        FirstCharacterIndex = firstCharacterIndex;
        TrailingLength = trailingLength;
    }

    public int FirstCharacterIndex { get; }

    public int TrailingLength { get; }

    public static bool operator ==(CharacterHit left, CharacterHit right)
    {
        return left.FirstCharacterIndex == right.FirstCharacterIndex &&
               left.TrailingLength == right.TrailingLength;
    }

    public static bool operator !=(CharacterHit left, CharacterHit right)
    {
        return !(left == right);
    }

    public bool Equals(CharacterHit obj)
    {
        return this == obj;
    }

    public override bool Equals(object obj)
    {
        if (obj is not CharacterHit)
            return false;
        return this == (CharacterHit)obj;
    }

    public override int GetHashCode()
    {
        return FirstCharacterIndex.GetHashCode() ^ TrailingLength.GetHashCode();
    }
}