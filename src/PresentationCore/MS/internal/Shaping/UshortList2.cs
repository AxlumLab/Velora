// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Internal growable list with sublisting

namespace MS.Internal.Shaping;

internal class UshortList
{
    private readonly UshortBuffer _storage;

    internal UshortList(int capacity, int leap)
    {
        Invariant.Assert(capacity >= 0 && leap >= 0, "Invalid parameter");
        _storage = new UshortArray(capacity, leap);
    }

    internal UshortList(ushort[] array)
    {
        Invariant.Assert(array != null, "Invalid parameter");
        _storage = new UshortArray(array);
    }

    internal UshortList(CheckedUShortPointer unsafeArray, int arrayLength)
    {
        _storage = new UnsafeUshortArray(unsafeArray, arrayLength);
        Length = arrayLength;
    }

    public ushort this[int index]
    {
        get
        {
            Invariant.Assert(index >= 0 && index < Length, "Index out of range");
            return _storage[Offset + index];
        }
        set
        {
            Invariant.Assert(index >= 0 && index < Length, "Index out of range");
            _storage[Offset + index] = value;
        }
    }

    public int Length { get; set; }

    public int Offset { get; private set; }

    public void SetRange(int index, int length)
    {
        Invariant.Assert(length >= 0 && index + length <= _storage.Length, "List out of storage");
        Offset = index;
        Length = length;
    }

    public void Insert(int index, int count)
    {
        Invariant.Assert(index <= Length && index >= 0, "Index out of range");
        Invariant.Assert(count > 0, "Invalid argument");

        _storage.Insert(Offset + index, count, Offset + Length);
        Length += count;
    }


    public void Remove(int index, int count)
    {
        Invariant.Assert(index < Length && index >= 0, "Index out of range");
        Invariant.Assert(count > 0 && index + count <= Length, "Invalid argument");

        _storage.Remove(Offset + index, count, Offset + Length);
        Length -= count;
    }

    public ushort[] ToArray()
    {
        return _storage.ToArray();
    }

    public ushort[] GetCopy()
    {
        return _storage.GetSubsetCopy(Offset, Length);
    }
}

internal abstract class UshortBuffer
{
    protected int _leap;

    public abstract ushort this[int index] { get; set; }
    public abstract int Length { get; }

    public virtual ushort[] ToArray()
    {
        Debug.Fail("Not supported");
        return null;
    }

    public virtual ushort[] GetSubsetCopy(int index, int count)
    {
        Debug.Fail("Not supported");
        return null;
    }

    public virtual void Insert(int index, int count, int length)
    {
        Debug.Fail("Not supported");
    }

    public virtual void Remove(int index, int count, int length)
    {
        Debug.Fail("Not supported");
    }
}

internal class UshortArray : UshortBuffer
{
    private ushort[] _array;

    internal UshortArray(ushort[] array)
    {
        _array = array;
    }

    internal UshortArray(int capacity, int leap)
    {
        _array = new ushort[capacity];
        _leap = leap;
    }

    public override ushort this[int index]
    {
        get => _array[index];
        set => _array[index] = value;
    }

    public override int Length => _array.Length;

    public override ushort[] ToArray()
    {
        return _array;
    }

    public override ushort[] GetSubsetCopy(int index, int count)
    {
        var subsetArray = new ushort[count];

        //Move elements
        Buffer.BlockCopy(
            _array,
            index * sizeof(ushort),
            subsetArray,
            0,
            (index + count <= _array.Length ? count : _array.Length) * sizeof(ushort)
        );

        return subsetArray;
    }

    public override void Insert(int index, int count, int length)
    {
        var newLength = length + count;

        if (newLength > _array.Length)
        {
            Invariant.Assert(_leap > 0, "Growing an ungrowable list!");

            //increase storage by integral number of _leaps.
            var extra = newLength - _array.Length;
            var newArraySize = _array.Length + ((extra - 1) / _leap + 1) * _leap;

            // get a new buffer
            var newArray = new ushort[newArraySize];

            //Move elements
            Buffer.BlockCopy(_array, 0, newArray, 0, index * sizeof(ushort));

            if (index < length)
                Buffer.BlockCopy(
                    _array,
                    index * sizeof(ushort),
                    newArray,
                    (index + count) * sizeof(ushort),
                    (length - index) * sizeof(ushort)
                );

            _array = newArray;
        }
        else
        {
            if (index < length)
                Buffer.BlockCopy(
                    _array,
                    index * sizeof(ushort),
                    _array,
                    (index + count) * sizeof(ushort),
                    (length - index) * sizeof(ushort)
                );
        }
    }

    public override void Remove(int index, int count, int length)
    {
        Buffer.BlockCopy(
            _array,
            (index + count) * sizeof(ushort),
            _array,
            index * sizeof(ushort),
            (length - index - count) * sizeof(ushort)
        );
    }
}

internal unsafe class UnsafeUshortArray : UshortBuffer
{
    private readonly ushort* _array;

    private readonly int _arrayLength;


    internal UnsafeUshortArray(CheckedUShortPointer array, int arrayLength)
    {
        _array = array.Probe(0, arrayLength);
        _arrayLength = arrayLength;
    }


    public override ushort this[int index]
    {
        get
        {
            Invariant.Assert(index >= 0 && index < _arrayLength);
            return _array[index];
        }
        set
        {
            Invariant.Assert(index >= 0 && index < _arrayLength);
            _array[index] = value;
        }
    }

    public override int Length => _arrayLength;
}