// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Text Character buffer reference
//
//  Spec:      Text Formatting API.doc
//
//


using MS.Internal;

namespace System.Windows.Media.TextFormatting;

public unsafe struct CharacterBufferReference : IEquatable<CharacterBufferReference>
{
    public CharacterBufferReference(
        char[] characterArray,
        int offsetToFirstChar
    )
        : this(
            new CharArrayCharacterBuffer(characterArray),
            offsetToFirstChar
        )
    {
    }


    public CharacterBufferReference(
        string characterString,
        int offsetToFirstChar
    )
        : this(
            new StringCharacterBuffer(characterString),
            offsetToFirstChar
        )
    {
    }


    [CLSCompliant(false)]
    public CharacterBufferReference(
        char* unsafeCharacterString,
        int characterLength
    )
        : this(new UnsafeStringCharacterBuffer(unsafeCharacterString, characterLength), 0)
    {
    }


    internal CharacterBufferReference(
        CharacterBuffer charBuffer,
        int offsetToFirstChar
    )
    {
        ArgumentOutOfRangeException.ThrowIfNegative(offsetToFirstChar);

        // maximum offset is one less than CharacterBuffer.Count, except that zero is always a valid offset
        // even in the case of an empty or null character buffer
        var maxOffset = charBuffer == null ? 0 : Math.Max(0, charBuffer.Count - 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(offsetToFirstChar, maxOffset);

        CharacterBuffer = charBuffer;
        OffsetToFirstChar = offsetToFirstChar;
    }


    public override int GetHashCode()
    {
        return CharacterBuffer != null ? CharacterBuffer.GetHashCode() ^ OffsetToFirstChar : 0;
    }


    public override bool Equals(object obj)
    {
        if (obj is CharacterBufferReference) return Equals((CharacterBufferReference)obj);
        return false;
    }


    public bool Equals(CharacterBufferReference value)
    {
        return CharacterBuffer == value.CharacterBuffer
               && OffsetToFirstChar == value.OffsetToFirstChar;
    }

    public static bool operator ==(
        CharacterBufferReference left,
        CharacterBufferReference right
    )
    {
        return left.Equals(right);
    }


    public static bool operator !=(
        CharacterBufferReference left,
        CharacterBufferReference right
    )
    {
        return !(left == right);
    }


    internal CharacterBuffer CharacterBuffer { get; }

    internal int OffsetToFirstChar { get; }
}