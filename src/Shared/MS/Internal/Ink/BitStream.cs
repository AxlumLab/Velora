// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.IO;

namespace MS.Internal.Ink;

internal class BitStreamReader
{
    // Privates
    // reference to the source byte buffer to read from
    private readonly byte[] _byteArray;

    // maximum length of buffer to read in bits
    private uint _bufferLengthInBits;

    // the index in the source buffer for the next byte to be read
    private int _byteArrayIndex;

    // the number of bits (partial byte) left to read in the overlapped byte field
    private int _cbitsInPartialByte;

    // since the bits from multiple inputs can be packed into a single byte
    //  (e.g. 2 bits per input fits 4 per byte), we use this field as a cache
    //  of the remaining partial bits.
    private byte _partialByte;

    internal BitStreamReader(byte[] buffer)
    {
        Debug.Assert(buffer != null);

        _byteArray = buffer;
        _bufferLengthInBits = (uint)buffer.Length * Native.BitsPerByte;
    }

    internal BitStreamReader(byte[] buffer, int startIndex)
    {
        Debug.Assert(buffer != null);

        ArgumentOutOfRangeException.ThrowIfNegative(startIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(startIndex, buffer.Length);

        _byteArray = buffer;
        _byteArrayIndex = startIndex;
        _bufferLengthInBits = (uint)(buffer.Length - startIndex) * Native.BitsPerByte;
    }

    internal BitStreamReader(byte[] buffer, uint bufferLengthInBits)
        : this(buffer)
    {
        if (bufferLengthInBits > buffer.Length * Native.BitsPerByte)
            throw new ArgumentOutOfRangeException(nameof(bufferLengthInBits), SR.InvalidBufferLength);

        _bufferLengthInBits = bufferLengthInBits;
    }

    internal bool EndOfStream => 0 == _bufferLengthInBits;

    internal int CurrentIndex =>
        //_byteArrayIndex is always advanced to the next index
        // so we always decrement before returning
        _byteArrayIndex - 1;

    internal long ReadUInt64(int countOfBits)
    {
        // we only support 1-64 bits currently, not multiple bytes, and not 0 bits
        if (countOfBits is > Native.BitsPerLong or <= 0)
            throw new ArgumentOutOfRangeException(nameof(countOfBits), countOfBits, SR.CountOfBitsOutOfRange);
        long retVal = 0;
        while (countOfBits > 0)
        {
            var countToRead = Native.BitsPerByte;
            if (countOfBits < 8) countToRead = countOfBits;
            //make room
            retVal <<= countToRead;
            var b = ReadByte(countToRead);
            retVal |= b;
            countOfBits -= countToRead;
        }

        return retVal;
    }

    internal ushort ReadUInt16(int countOfBits)
    {
        // we only support 1-16 bits currently, not multiple bytes, and not 0 bits
        if (countOfBits is > Native.BitsPerShort or <= 0)
            throw new ArgumentOutOfRangeException(nameof(countOfBits), countOfBits, SR.CountOfBitsOutOfRange);

        ushort retVal = 0;
        while (countOfBits > 0)
        {
            var countToRead = Native.BitsPerByte;
            if (countOfBits < 8) countToRead = countOfBits;
            //make room
            retVal <<= countToRead;
            var b = ReadByte(countToRead);
            retVal |= b;
            countOfBits -= countToRead;
        }

        return retVal;
    }

    internal uint ReadUInt16Reverse(int countOfBits)
    {
        // we only support 1-8 bits currently, not multiple bytes, and not 0 bits
        if (countOfBits is > Native.BitsPerShort or <= 0)
            throw new ArgumentOutOfRangeException(nameof(countOfBits), countOfBits, SR.CountOfBitsOutOfRange);

        ushort retVal = 0;
        var fullBytesRead = 0;
        while (countOfBits > 0)
        {
            var countToRead = Native.BitsPerByte;
            if (countOfBits < 8) countToRead = countOfBits;
            //make room
            var b = (ushort)ReadByte(countToRead);
            b <<= fullBytesRead * Native.BitsPerByte;
            retVal |= b;
            fullBytesRead++;
            countOfBits -= countToRead;
        }

        return retVal;
    }

    internal uint ReadUInt32(int countOfBits)
    {
        // we only support 1-8 bits currently, not multiple bytes, and not 0 bits
        if (countOfBits is > Native.BitsPerInt or <= 0)
            throw new ArgumentOutOfRangeException(nameof(countOfBits), countOfBits, SR.CountOfBitsOutOfRange);

        uint retVal = 0;
        while (countOfBits > 0)
        {
            var countToRead = Native.BitsPerByte;
            if (countOfBits < 8) countToRead = countOfBits;
            //make room
            retVal <<= countToRead;
            var b = ReadByte(countToRead);
            retVal |= b;
            countOfBits -= countToRead;
        }

        return retVal;
    }

    internal uint ReadUInt32Reverse(int countOfBits)
    {
        // we only support 1-8 bits currently, not multiple bytes, and not 0 bits
        if (countOfBits is > Native.BitsPerInt or <= 0)
            throw new ArgumentOutOfRangeException(nameof(countOfBits), countOfBits, SR.CountOfBitsOutOfRange);

        uint retVal = 0;
        var fullBytesRead = 0;
        while (countOfBits > 0)
        {
            var countToRead = Native.BitsPerByte;
            if (countOfBits < 8) countToRead = countOfBits;
            //make room
            var b = (uint)ReadByte(countToRead);
            b <<= fullBytesRead * Native.BitsPerByte;
            retVal |= b;
            fullBytesRead++;
            countOfBits -= countToRead;
        }

        return retVal;
    }

    internal bool ReadBit()
    {
        var b = ReadByte(1);
        return (b & 1) == 1;
    }

    internal byte ReadByte(int countOfBits)
    {
        // if the end of the stream has been reached, then throw an exception
        if (EndOfStream) throw new EndOfStreamException(SR.EndOfStreamReached);

        // we only support 1-8 bits currently, not multiple bytes, and not 0 bits
        if (countOfBits is > Native.BitsPerByte or <= 0)
            throw new ArgumentOutOfRangeException(nameof(countOfBits), countOfBits, SR.CountOfBitsOutOfRange);

        if (countOfBits > _bufferLengthInBits)
            throw new ArgumentOutOfRangeException(nameof(countOfBits), countOfBits,
                SR.CountOfBitsGreatThanRemainingBits);

        _bufferLengthInBits -= (uint)countOfBits;

        // initialize return byte to 0 before reading from the cache
        byte returnByte = 0;

        // if the partial bit cache contains more bits than requested, then read the
        //      cache only
        if (_cbitsInPartialByte >= countOfBits)
        {
            // retrieve the requested count of most significant bits from the cache
            //      and store them in the least significant positions in the return byte
            var rightShiftPartialByteBy = Native.BitsPerByte - countOfBits;
            returnByte = (byte)(_partialByte >> rightShiftPartialByteBy);

            // reposition any unused portion of the cache in the most significant part of the bit cache
            unchecked // disable overflow checking since we are intentionally throwing away
                //  the significant bits
            {
                _partialByte <<= countOfBits;
            }

            // update the bit count in the cache
            _cbitsInPartialByte -= countOfBits;
        }
        // otherwise, we need to retrieve more full bytes from the stream
        else
        {
            // retrieve the next full byte from the stream
            var nextByte = _byteArray[_byteArrayIndex];
            _byteArrayIndex++;

            //right shift partial byte to get it ready to or with the partial next byte
            var rightShiftPartialByteBy = Native.BitsPerByte - countOfBits;
            returnByte = (byte)(_partialByte >> rightShiftPartialByteBy);

            // now copy the remaining chunk of the newly retrieved full byte
            var rightShiftNextByteBy = Math.Abs(countOfBits - _cbitsInPartialByte - Native.BitsPerByte);
            returnByte |= (byte)(nextByte >> rightShiftNextByteBy);

            // update the partial bit cache with the remainder of the newly retrieved full byte
            unchecked // disable overflow checking since we are intentionally throwing away
                //  the significant bits
            {
                _partialByte = (byte)(nextByte << (countOfBits - _cbitsInPartialByte));
            }

            _cbitsInPartialByte = Native.BitsPerByte - (countOfBits - _cbitsInPartialByte);
        }

        return returnByte;
    }
}

internal class BitStreamWriter
{
    // the buffer that the bits are written into
    private readonly List<byte> _targetBuffer;

    // number of free bits remaining in the last byte added to the target buffer
    private int _remaining;

    internal BitStreamWriter(List<byte> bufferToWriteTo)
    {
        ArgumentNullException.ThrowIfNull(bufferToWriteTo);
        _targetBuffer = bufferToWriteTo;
    }

    internal void Write(uint bits, int countOfBits)
    {
        // validate that a subset of the bits in a single byte are being written
        if (countOfBits is <= 0 or > Native.BitsPerInt)
            throw new ArgumentOutOfRangeException(nameof(countOfBits), countOfBits, SR.CountOfBitsOutOfRange);


        // calculate the number of full bytes
        //   Example: 10 bits would require 1 full byte
        var fullBytes = countOfBits / Native.BitsPerByte;

        // calculate the number of bits that spill beyond the full byte boundary
        //   Example: 10 buttons would require 2 extra bits (8 fit in a full byte)
        var bitsToWrite = countOfBits % Native.BitsPerByte;

        for (; fullBytes >= 0; fullBytes--)
        {
            var byteOfData = (byte)(bits >> (fullBytes * Native.BitsPerByte));
            //
            // write 8 or less bytes to the bitwriter
            // checking for 0 handles the case where we're writing 8, 16 or 24 bytes
            // and bitsToWrite is initialize to zero
            //
            if (bitsToWrite > 0) Write(byteOfData, bitsToWrite);
            if (fullBytes > 0) bitsToWrite = Native.BitsPerByte;
        }
    }

    internal void WriteReverse(uint bits, int countOfBits)
    {
        // validate that a subset of the bits in a single byte are being written
        if (countOfBits is <= 0 or > Native.BitsPerInt)
            throw new ArgumentOutOfRangeException(nameof(countOfBits), countOfBits, SR.CountOfBitsOutOfRange);

        // calculate the number of full bytes
        //   Example: 10 bits would require 1 full byte
        var fullBytes = countOfBits / Native.BitsPerByte;

        // calculate the number of bits that spill beyond the full byte boundary
        //   Example: 10 buttons would require 2 extra bits (8 fit in a full byte)
        var bitsToWrite = countOfBits % Native.BitsPerByte;
        if (bitsToWrite > 0) fullBytes++;
        for (var x = 0; x < fullBytes; x++)
        {
            var byteOfData = (byte)(bits >> (x * Native.BitsPerByte));
            Write(byteOfData, Native.BitsPerByte);
        }
    }

    internal void Write(byte bits, int countOfBits)
    {
        // validate that a subset of the bits in a single byte are being written
        if (countOfBits is <= 0 or > Native.BitsPerByte)
            throw new ArgumentOutOfRangeException(nameof(countOfBits), countOfBits, SR.CountOfBitsOutOfRange);

        byte buffer;
        // if there is remaining bits in the last byte in the stream
        //      then use those first
        if (_remaining > 0)
        {
            // retrieve the last byte from the stream, update it, and then replace it
            buffer = _targetBuffer[^1];
            // if the remaining bits aren't enough then just copy the significant bits
            //      of the input into the remainder
            if (countOfBits > _remaining)
                buffer |= (byte)((bits & (0xFF >> (Native.BitsPerByte - countOfBits))) >> (countOfBits - _remaining));
            // otherwise, copy the entire set of input bits into the remainder
            else
                buffer |= (byte)((bits & (0xFF >> (Native.BitsPerByte - countOfBits))) << (_remaining - countOfBits));
            _targetBuffer[^1] = buffer;
        }

        // if the remainder wasn't large enough to hold the entire input set
        if (countOfBits > _remaining)
        {
            // then copy the uncontained portion of the input set into a temporary byte
            _remaining = Native.BitsPerByte - (countOfBits - _remaining);
            unchecked // disable overflow checking since we are intentionally throwing away
                //  the significant bits
            {
                buffer = (byte)(bits << _remaining);
            }

            // and add it to the target buffer
            _targetBuffer.Add(buffer);
        }
        else
        {
            // otherwise, simply update the amount of remaining bits we have to spare
            _remaining -= countOfBits;
        }
    }
}