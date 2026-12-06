// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

// 
//
// Description: Definition of readonly character memory buffer
// 
//
//  
//
//
//

using System.Collections;
using System.Runtime.InteropServices;
using System.Text;

namespace MS.Internal;

internal abstract unsafe class CharacterBuffer : IList<char>
{
    public int IndexOf(char item)
    {
        for (var i = 0; i < Count; ++i)
            if (item == this[i])
                return i;
        return -1;
    }

    public void Insert(int index, char item)
    {
        // CharacterBuffer is read only.
        throw new NotSupportedException();
    }

    public abstract char this[int index] { get; set; }

    public void RemoveAt(int index)
    {
        // CharacterBuffer is read only.
        throw new NotSupportedException();
    }


    public void Add(char item)
    {
        // CharacterBuffer is read only.
        throw new NotSupportedException();
    }

    public void Clear()
    {
        // CharacterBuffer is read only.
        throw new NotSupportedException();
    }

    public bool Contains(char item)
    {
        return IndexOf(item) != -1;
    }

    public void CopyTo(char[] array, int arrayIndex)
    {
        for (var i = 0; i < Count; ++i) array[arrayIndex + i] = this[i];
    }

    public abstract int Count { get; }

    public bool IsReadOnly => true;

    public bool Remove(char item)
    {
        // CharacterBuffer is read only.
        throw new NotSupportedException();
    }


    IEnumerator<char> IEnumerable<char>.GetEnumerator()
    {
        for (var i = 0; i < Count; ++i)
            yield return this[i];
    }


    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable<char>)this).GetEnumerator();
    }

    public abstract char* GetCharacterPointer();

    public abstract IntPtr PinAndGetCharacterPointer(int offset, out GCHandle gcHandle);

    public abstract void UnpinCharacterPointer(GCHandle gcHandle);


    public abstract void AppendToStringBuilder(
        StringBuilder stringBuilder,
        int characterOffset,
        int length
    );
}

internal sealed unsafe class CharArrayCharacterBuffer : CharacterBuffer
{
    private readonly char[] _characterArray;


    public CharArrayCharacterBuffer(
        char[] characterArray
    )
    {
        ArgumentNullException.ThrowIfNull(characterArray);

        _characterArray = characterArray;
    }


    public override char this[int characterOffset]
    {
        get => _characterArray[characterOffset];
        set => throw new NotSupportedException();
    }


    public override int Count => _characterArray.Length;


    public override char* GetCharacterPointer()
    {
        // Even though we could allocate GCHandle for this purpose, we would need
        // to manage how to release them appropriately. It is even worse if we
        // consider performance implication of doing so. In typical UI scenario,
        // there are so many string objects running around in GC heap. Getting 
        // GCHandle for every one of them is very expensive and demote GC's ability
        // to compact its heap. 
        return null;
    }

    public override unsafe IntPtr PinAndGetCharacterPointer(int offset, out GCHandle gcHandle)
    {
        gcHandle = GCHandle.Alloc(_characterArray, GCHandleType.Pinned);
        return new IntPtr((char*)gcHandle.AddrOfPinnedObject().ToPointer() + offset);
    }

    public override void UnpinCharacterPointer(GCHandle gcHandle)
    {
        gcHandle.Free();
    }

    public override void AppendToStringBuilder(
        StringBuilder stringBuilder,
        int characterOffset,
        int characterLength
    )
    {
        Debug.Assert(characterOffset >= 0 && characterOffset < _characterArray.Length, "Invalid character index");

        if (characterLength < 0
            || characterOffset + characterLength > _characterArray.Length)
            characterLength = _characterArray.Length - characterOffset;

        stringBuilder.Append(_characterArray, characterOffset, characterLength);
    }
}

internal sealed unsafe class StringCharacterBuffer : CharacterBuffer
{
    private readonly string _string;


    public StringCharacterBuffer(
        string characterString
    )
    {
        ArgumentNullException.ThrowIfNull(characterString);

        _string = characterString;
    }


    public override char this[int characterOffset]
    {
        get => _string[characterOffset];
        set => throw new NotSupportedException();
    }


    public override int Count => _string.Length;


    public override char* GetCharacterPointer()
    {
        // Even though we could allocate GCHandle for this purpose, we would need
        // to manage how to release them appropriately. It is even worse if we
        // consider performance implication of doing so. In typical UI scenario,
        // there are so many string objects running around in GC heap. Getting 
        // GCHandle for every one of them is very expensive and demote GC's ability
        // to compact its heap. 
        return null;
    }

    public override unsafe IntPtr PinAndGetCharacterPointer(int offset, out GCHandle gcHandle)
    {
        gcHandle = GCHandle.Alloc(_string, GCHandleType.Pinned);
        return new IntPtr((char*)gcHandle.AddrOfPinnedObject().ToPointer() + offset);
    }

    public override void UnpinCharacterPointer(GCHandle gcHandle)
    {
        gcHandle.Free();
    }


    public override void AppendToStringBuilder(
        StringBuilder stringBuilder,
        int characterOffset,
        int characterLength
    )
    {
        Debug.Assert(characterOffset >= 0 && characterOffset < _string.Length, "Invalid character index");

        if (characterLength < 0
            || characterOffset + characterLength > _string.Length)
            characterLength = _string.Length - characterOffset;

        stringBuilder.Append(_string, characterOffset, characterLength);
    }
}

internal sealed unsafe class UnsafeStringCharacterBuffer : CharacterBuffer
{
    private readonly char* _unsafeString;


    public UnsafeStringCharacterBuffer(
        char* characterString,
        int length
    )
    {
        if (characterString == null) throw new ArgumentNullException(nameof(characterString));

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);

        _unsafeString = characterString;
        Count = length;
    }


    public override char this[int characterOffset]
    {
        get
        {
            ArgumentOutOfRangeException.ThrowIfNegative(characterOffset);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(characterOffset, Count);

            return _unsafeString[characterOffset];
        }
        set => throw new NotSupportedException();
    }


    public override int Count { get; }


    public override char* GetCharacterPointer()
    {
        return _unsafeString;
    }

    public override IntPtr PinAndGetCharacterPointer(int offset, out GCHandle gcHandle)
    {
        gcHandle = new GCHandle();
        return new IntPtr(_unsafeString + offset);
    }

    public override void UnpinCharacterPointer(GCHandle gcHandle)
    {
    }


    public override void AppendToStringBuilder(
        StringBuilder stringBuilder,
        int characterOffset,
        int characterLength
    )
    {
        ArgumentOutOfRangeException.ThrowIfNegative(characterOffset);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(characterOffset, Count);

        ArgumentOutOfRangeException.ThrowIfNegative(characterLength);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(characterLength, Count - characterOffset);

        stringBuilder.Append(new string(_unsafeString, characterOffset, characterLength));
    }
}