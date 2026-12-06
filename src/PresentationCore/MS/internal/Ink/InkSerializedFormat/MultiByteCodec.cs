// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace MS.Internal.Ink.InkSerializedFormat;

internal class MultiByteCodec
{
    internal void Encode(uint data, List<byte> output)
    {
        ArgumentNullException.ThrowIfNull(output);
        while (data > 0x7f)
        {
            var byteToAdd = (byte)(0x80 | ((byte)data & 0x7f));
            output.Add(byteToAdd);
            data >>= 7;
        }

        var finalByteToAdd = (byte)(data & 0x7f);
        output.Add(finalByteToAdd);
    }

    internal void SignEncode(int data, List<byte> output)
    {
        uint xfData = 0;
        if (data < 0)
            xfData = (uint)((-data << 1) | 0x01);
        else
            xfData = (uint)data << 1;
        Encode(xfData, output);
    }

    internal uint Decode(byte[] input, int inputIndex, ref uint data)
    {
        Debug.Assert(input != null);
        Debug.Assert(inputIndex < input.Length);

        // We care about first 5 bytes
        var cb = input.Length - inputIndex > 5 ? 5 : (uint)(input.Length - inputIndex);
        uint index = 0;
        data = 0;
        while (index < cb && input[index] > 0x7f)
        {
            var leftShift = (int)(index * 7);
            data |= (uint)((input[index] & 0x7f) << leftShift);
            ++index;
        }

        if (index < cb)
        {
            var leftShift = (int)(index * 7);
            data |= (uint)((input[index] & 0x7f) << leftShift);
        }
        else
        {
            throw new ArgumentException(
                StrokeCollectionSerializer.ISFDebugMessage("invalid input in MultiByteCodec.Decode"));
        }

        return index + 1;
    }


    internal uint SignDecode(byte[] input, int inputIndex, ref int data)
    {
        Debug.Assert(input != null); //already validated at the AlgoModule level
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(inputIndex, input.Length);
        uint xfData = 0;
        var cb = Decode(input, inputIndex, ref xfData);
        data = 0 != (0x01 & xfData) ? -(int)(xfData >> 1) : (int)(xfData >> 1);
        return cb;
    }
}