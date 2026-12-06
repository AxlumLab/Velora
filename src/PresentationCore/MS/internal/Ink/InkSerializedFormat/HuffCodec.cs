// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace MS.Internal.Ink.InkSerializedFormat;

internal class HuffCodec
{
    private const byte MaxBAASize = 10;
    private readonly uint[] _mins = new uint[MaxBAASize];

    private HuffBits _huffBits;

    internal HuffCodec(uint defaultIndex)
    {
        HuffBits bits = new();
        bits.InitBits(defaultIndex);
        InitHuffTable(bits);
    }

    private void InitHuffTable(HuffBits huffBits)
    {
        _huffBits = huffBits;
        var bitSize = _huffBits.GetSize();
        var lowerBound = 1;
        _mins[0] = 0;
        for (uint n = 1; n < bitSize; n++)
        {
            _mins[n] = (uint)lowerBound;
            lowerBound += 1 << (_huffBits.GetBitsAtIndex(n) - 1);
        }
    }

    internal void Compress(DataXform dataXf, int[] input, List<byte> compressedData)
    {
        //
        // use the writer to write to the list<byte>
        //
        BitStreamWriter writer = new(compressedData);
        if (null != dataXf)
        {
            dataXf.ResetState();
            var xfData = 0;
            var xfExtra = 0;
            for (uint i = 0; i < input.Length; i++)
            {
                dataXf.Transform(input[i], ref xfData, ref xfExtra);
                Encode(xfData, xfExtra, writer);
            }
        }
        else
        {
            for (uint i = 0; i < input.Length; i++) Encode(input[i], 0, writer);
        }
    }

    internal uint Uncompress(DataXform dtxf, byte[] input, int startIndex, int[] outputBuffer)
    {
        Debug.Assert(input != null);
        Debug.Assert(input.Length >= 2);
        Debug.Assert(startIndex == 1);
        Debug.Assert(outputBuffer != null);
        Debug.Assert(outputBuffer.Length != 0);

        BitStreamReader reader = new(input, startIndex);
        int xfExtra = 0, xfData = 0;
        var outputBufferIndex = 0;
        if (null != dtxf)
        {
            dtxf.ResetState();
            while (!reader.EndOfStream)
            {
                Decode(ref xfData, ref xfExtra, reader);
                var uncompressed = dtxf.InverseTransform(xfData, xfExtra);
                Debug.Assert(outputBufferIndex < outputBuffer.Length);
                outputBuffer[outputBufferIndex++] = uncompressed;
                if (outputBufferIndex == outputBuffer.Length)
                    //only write as much as the outputbuffer can hold
                    //this is assumed by calling code
                    break;
            }
        }
        else
        {
            while (!reader.EndOfStream)
            {
                Decode(ref xfData, ref xfExtra, reader);
                Debug.Assert(outputBufferIndex < outputBuffer.Length);
                outputBuffer[outputBufferIndex++] = xfData;
                if (outputBufferIndex == outputBuffer.Length)
                    //only write as much as the outputbuffer can hold
                    //this is assumed by calling code
                    break;
            }
        }

        return (uint)(reader.CurrentIndex + 1 - startIndex); //we include startIndex in the read count
    }

    internal byte Encode(int data, int extra, BitStreamWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        if (data == 0)
        {
            writer.Write(0, 1); //more efficent
            return 1;
        }

        // First, encode extra if non-ZERO
        var bitSize = _huffBits.GetSize();
        if (0 != extra)
        {
            // Prefix lenght is 1 more than table size
            var extraPrefixLength = (byte)(bitSize + 1);
            var extraPrefix = (1 << extraPrefixLength) - 2;

            writer.Write((uint)extraPrefix, extraPrefixLength);

            // Encode the extra data first
            var extraCodeLength = Encode(extra, 0, writer);
            // Encode the actual data next
            var dataCodeLength = Encode(data, 0, writer);
            // Return the total code lenght
            return (byte)(extraPrefixLength + extraCodeLength + dataCodeLength);
        }

        // Find the absolute value of the data
        // IMPORTANT : It is extremely important that nData is uint, and NOT int
        // If it is int, the LONG_MIN will be encoded erroneaouly
        var nData = (uint)MathHelper.AbsNoThrow(data);
        // Find the prefix lenght
        byte nPrefLen = 1;
        for (; nPrefLen < bitSize && nData >= _mins[nPrefLen]; ++nPrefLen) ;
        // Get the data length
        uint nDataLen = _huffBits.GetBitsAtIndex((uint)nPrefLen - 1);

        // Find the prefix
        var nPrefix = (1 << nPrefLen) - 2;
        // Append the prefix to the bit stream
        writer.Write((uint)nPrefix, nPrefLen);
        // Find the data offset by lower bound
        // and append sign bit at LSB
        Debug.Assert(nDataLen > 0 && nDataLen - 1 <= int.MaxValue);
        var dataLenMinusOne = (int)(nDataLen - 1); //can't left shift by a uint, we need to thunk to an int
        nData = (((nData - _mins[nPrefLen - 1]) & (uint)((1 << dataLenMinusOne) - 1)) << 1) | (uint)(data < 0 ? 1 : 0);
        // Append data into the bit streamdataLenMinusOne
        Debug.Assert(nDataLen <= int.MaxValue);
        writer.Write(nData, (int)nDataLen);

        return (byte)(nPrefLen + nDataLen);
    }

    internal void Decode(ref int data, ref int extra, BitStreamReader reader)
    {
        // Find the prefix length
        byte prefIndex = 0;
        while (reader.ReadBit()) prefIndex++;
        // First indicate there is no extra data
        extra = 0;

        // More efficient for 0
        if (0 == prefIndex)
        {
            data = 0;
            return;
        }

        if (prefIndex < _huffBits.GetSize())
        {
            // Find the data lenght
            uint nDataLen = _huffBits.GetBitsAtIndex(prefIndex);
            // Extract the offset data by lower dound with sign bit at LSB
            var nData = reader.ReadUInt64((byte)nDataLen);
            // Find the sign bit
            var bNeg = (nData & 0x01) != 0;
            // Construct the data
            nData = (nData >> 1) + _mins[prefIndex];
            // Adjust the sign bit
            data = bNeg ? -(int)nData : (int)nData;
            // return the bit count read from stream
            return;
        }

        if (prefIndex == _huffBits.GetSize())
        {
            // This is the special prefix for extra data.
            // Decode the prefix first
            var extra2 = 0;
            var extra2Ignored = 0;
            Decode(ref extra2, ref extra2Ignored, reader);
            extra = extra2;

            // Following is the actual data
            var data2 = 0;
            Decode(ref data2, ref extra2Ignored, reader);
            data = data2;
            return;
        }

        throw new ArgumentException(StrokeCollectionSerializer.ISFDebugMessage("invalid huffman encoded data"));
    }

    private class HuffBits
    {
        //private bool _findMatch;

        private const byte MaxBAASize = 10;
        private const byte DefaultBAACount = 8;

        private static readonly byte[][] DefaultBAAData =
        [
            [0, 1, 2, 4, 6, 8, 12, 16, 24, 32],
            [0, 1, 1, 2, 4, 8, 12, 16, 24, 32],
            [0, 1, 1, 1, 2, 4, 8, 14, 22, 32],
            [0, 2, 2, 3, 5, 8, 12, 16, 24, 32],
            [0, 3, 4, 5, 8, 12, 16, 24, 32, 0],
            [0, 4, 6, 8, 12, 16, 24, 32, 0, 0],
            [0, 6, 8, 12, 16, 24, 32, 0, 0, 0],
            [0, 7, 8, 12, 16, 24, 32, 0, 0, 0]
        ];

        private static readonly byte[] DefaultBAASize = [10, 10, 10, 10, 9, 8, 7, 7];

        private byte[] _bits = new byte[MaxBAASize];
        private uint _matchIndex;
        private uint _prefixCount;
        private uint _size;

        internal HuffBits()
        {
            _size = 2;
            _bits[0] = 0;
            _bits[1] = 32;
            _matchIndex = 0;
            _prefixCount = 1;
            //_findMatch = true;
        }

        internal bool InitBits(uint defaultIndex)
        {
            if (defaultIndex < DefaultBAACount && DefaultBAASize[defaultIndex] <= MaxBAASize)
            {
                _size = DefaultBAASize[defaultIndex];
                _matchIndex = defaultIndex;
                _prefixCount = _size;
                //_findMatch = true;
                _bits = DefaultBAAData[defaultIndex];
                return true;
            }

            return false;
        }

        internal uint GetSize()
        {
            return _size;
        }

        internal byte GetBitsAtIndex(uint index)
        {
            return _bits[(int)index];
        }
    }
}