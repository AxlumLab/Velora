// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace MS.Internal.Ink.InkSerializedFormat;

internal static class MathHelper
{
    internal static int AbsNoThrow(int data)
    {
        // This behavior is desired for ISF decoder. Please refer to the below macro in old native code (codec.h).
        //  template{typename DataType}
        //  inline DataType Abs(DataType data) { return (data < 0) ? -data : data; };
        return data < 0 ? -data : data;
    }

    internal static long AbsNoThrow(long data)
    {
        // This behavior is desired for ISF decoder. Please refer to the below macro in old native code (codec.h).
        //  template{typename DataType}
        //  inline DataType Abs(DataType data) { return (data < 0) ? -data : data; };
        return data < 0 ? -data : data;
    }
}

internal abstract class DataXform
{
    internal abstract void Transform(int data, ref int xfData, ref int extra);
    internal abstract void ResetState();
    internal abstract int InverseTransform(int xfData, int extra);
}

internal class DeltaDelta : DataXform
{
    private long _d_i_1;
    private long _d_i_2;

    internal override void Transform(int data, ref int xfData, ref int extra)
    {
        // Find out the delta delta of the number
        // Its absolute value could potentially be more than LONG_MAX
        var llxfData = data + _d_i_2 - (_d_i_1 << 1);
        // Save the state info for next number
        _d_i_2 = _d_i_1;
        _d_i_1 = data;
        // Most of the cases, the delta delta will be less than LONG_MAX
        if (int.MaxValue >= MathHelper.AbsNoThrow(llxfData))
        {
            // In those cases, we set 0 to nExtra and 
            // assign the delta delta to xfData
            extra = 0;
            xfData = (int)llxfData;
        }
        else
        {
            var absLxfData = MathHelper.AbsNoThrow(llxfData);
            // Additional bits in most significant 32 bits
            extra = (int)(absLxfData >> (sizeof(int) << 3));
            // Left sift one bit and append sign bit the the LSB
            extra = (extra << 1) | (llxfData < 0 ? 1 : 0);
            // Save least significant 32 bits in xfData
            xfData = (int)unchecked((uint)~0 & absLxfData);
        }
    }

    internal override void ResetState()
    {
        _d_i_1 = 0;
        _d_i_2 = 0;
    }

    internal override int InverseTransform(int xfData, int extra)
    {
        long llxfData;
        // Find out whether the original delta delta exceeded the limit
        if (0 != extra)
        {
            // Yes, we had |delta delta| more than LONG_MAX
            // Find out the original delta delta was negative
            var negative = (extra & 0x01) != 0;
            // Construct the |DelDel| from xfData and nExtra
            llxfData = (((long)extra >> 1) << (sizeof(int) << 3)) | (unchecked((uint)~0) & xfData);
            // Do the sign adjustment
            llxfData = negative ? -llxfData : llxfData;
        }
        else
        {
            llxfData = xfData;
        }

        // Reconstruct the number from delta delta
        var orgData = llxfData - _d_i_2 + (_d_i_1 << 1);
        _d_i_2 = _d_i_1;
        _d_i_1 = orgData;
        // Typecast to LONG and return it
        return (int)orgData;
    }
}