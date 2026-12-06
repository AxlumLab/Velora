// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  A range of character buffer
//
//  Spec:      Text Formatting API.doc
//
//


using MS.Internal;

namespace System.Windows.Media.TextFormatting;

public unsafe struct CharacterBufferRange : IEquatable<CharacterBufferRange>
{
    private CharacterBufferReference _charBufferRef;


    public CharacterBufferRange(
        char[] characterArray,
        int offsetToFirstChar,
        int characterLength
    )
        : this(
            new CharacterBufferReference(characterArray, offsetToFirstChar),
            characterLength
        )
    {
    }


    public CharacterBufferRange(
        string characterString,
        int offsetToFirstChar,
        int characterLength
    )
        : this(
            new CharacterBufferReference(characterString, offsetToFirstChar),
            characterLength
        )
    {
    }


    [CLSCompliant(false)]
    public CharacterBufferRange(
        char* unsafeCharacterString,
        int characterLength
    )
        : this(
            new CharacterBufferReference(unsafeCharacterString, characterLength),
            characterLength
        )
    {
    }


    internal CharacterBufferRange(
        CharacterBufferReference characterBufferReference,
        int characterLength
    )
    {
        ArgumentOutOfRangeException.ThrowIfNegative(characterLength);

        var maxLength = characterBufferReference.CharacterBuffer != null
            ? characterBufferReference.CharacterBuffer.Count - characterBufferReference.OffsetToFirstChar
            : 0;

        ArgumentOutOfRangeException.ThrowIfGreaterThan(characterLength, maxLength);

        _charBufferRef = characterBufferReference;
        Length = characterLength;
    }


    internal CharacterBufferRange(
        CharacterBufferRange characterBufferRange,
        int offsetToFirstChar,
        int characterLength
    ) :
        this(
            characterBufferRange.CharacterBuffer,
            characterBufferRange.OffsetToFirstChar + offsetToFirstChar,
            characterLength
        )
    {
    }


    internal CharacterBufferRange(
        string charString
    ) :
        this(
            new StringCharacterBuffer(charString),
            0,
            charString.Length
        )
    {
    }


    internal CharacterBufferRange(
        CharacterBuffer charBuffer,
        int offsetToFirstChar,
        int characterLength
    ) :
        this(
            new CharacterBufferReference(charBuffer, offsetToFirstChar),
            characterLength
        )
    {
    }


    internal CharacterBufferRange(TextRun textRun)
    {
        _charBufferRef = textRun.CharacterBufferReference;
        Length = textRun.Length;
    }


    public override int GetHashCode()
    {
        return _charBufferRef.GetHashCode() ^ Length;
    }


    public override bool Equals(object obj)
    {
        if (obj is CharacterBufferRange) return Equals((CharacterBufferRange)obj);
        return false;
    }


    public bool Equals(CharacterBufferRange value)
    {
        return _charBufferRef.Equals(value._charBufferRef)
               && Length == value.Length;
    }


    public static bool operator ==(
        CharacterBufferRange left,
        CharacterBufferRange right
    )
    {
        return left.Equals(right);
    }

    public static bool operator !=(
        CharacterBufferRange left,
        CharacterBufferRange right
    )
    {
        return !(left == right);
    }

    public CharacterBufferReference CharacterBufferReference => _charBufferRef;


    public int Length { get; }


    public static CharacterBufferRange Empty => new();


    internal bool IsEmpty => _charBufferRef.CharacterBuffer == null || Length <= 0;


    internal CharacterBuffer CharacterBuffer => _charBufferRef.CharacterBuffer;


    internal int OffsetToFirstChar => _charBufferRef.OffsetToFirstChar;


    internal char this[int index]
    {
        get
        {
            Invariant.Assert(index >= 0 && index < Length);
            return _charBufferRef.CharacterBuffer[_charBufferRef.OffsetToFirstChar + index];
        }
    }
}