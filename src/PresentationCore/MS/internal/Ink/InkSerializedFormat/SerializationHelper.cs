// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.IO;
using System.Runtime.InteropServices;

namespace MS.Internal.Ink.InkSerializedFormat;

internal static class SerializationHelper
{
    public static uint VarSize(uint Value)
    {
        if (Value < 0x80)
            return 1;
        if (Value < 0x4000)
            return 2;
        if (Value < 0x200000)
            return 3;
        if (Value < 0x10000000)
            return 4;
        return 5;
    }


    public static uint Encode(Stream strm, uint Value)
    {
        ulong ib = 0;

        for (;;)
        {
            if (Value < 128)
            {
                strm.WriteByte((byte)Value);
                return (uint)(ib + 1);
            }

            strm.WriteByte((byte)(0x0080 | (Value & 0x7f)));
            Value >>= 7;
            ib++;
        }
    }


    public static uint EncodeLarge(Stream strm, ulong ulValue)
    {
        uint ib = 0;

        for (;;)
        {
            if (ulValue < 128)
            {
                strm.WriteByte((byte)ulValue);
                return ib + 1;
            }

            strm.WriteByte((byte)(0x0080 | (ulValue & 0x7f)));
            ulValue >>= 7;
            ib++;
        }
    }


    // Use 1's complement to store signed values.  This means both 00 and 01 are
    // actually 0, but we don't need to encode all negative numbers as 64 bit values.
    public static uint SignEncode(Stream strm, int Value)
    {
        ulong ull = 0;

        // special case LONG_MIN
        if (-2147483648 == Value)
        {
            ull = 0x0000000100000001;
        }
        else
        {
            ull = (ulong)Math.Abs(Value);

            // multiply by 2
            ull <<= 1;

            // For -ve nos, add 1
            if (Value < 0)
                ull |= 1;
        }

        return EncodeLarge(strm, ull);
    }

    public static uint Decode(Stream strm, out uint dw)
    {
        var shift = 0;
        byte b = 0;
        uint cb = 0;

        dw = 0;
        do
        {
            b = (byte)strm.ReadByte();
            cb++;
            dw += (uint)((b & 0x7f) << shift);
            shift += 7;
        } while ((b & 0x80) > 0 && shift < 29);

        return cb;
    }


    public static uint DecodeLarge(Stream strm, out ulong ull)
    {
        long ull1;
        var shift = 0;
        byte b = 0, a = 0;
        uint cb = 0;

        ull = 0;
        do
        {
            b = (byte)strm.ReadByte();
            cb++;
            a = (byte)(b & 0x7f);
            ull1 = a;
            ull |= (ulong)(ull1 << shift);
            shift += 7;
        } while ((b & 0x80) > 0 && shift < 57);

        return cb;
    }


    public static uint SignDecode(Stream strm, out int i)
    {
        i = 0;

        var cb = DecodeLarge(strm, out var ull);

        if (cb > 0)
        {
            var fneg = false;

            if ((ull & 0x0001) > 0)
                fneg = true;

            ull >>= 1;

            var l = (long)ull;

            i = (int)(fneg ? -l : l);
        }

        return cb;
    }

    public static VarEnum ConvertToVarEnum(Type type, bool throwOnError)
    {
        if (typeof(char) == type) return VarEnum.VT_I1;

        if (typeof(char[]) == type) return VarEnum.VT_ARRAY | VarEnum.VT_I1;

        if (typeof(byte) == type) return VarEnum.VT_UI1;

        if (typeof(byte[]) == type) return VarEnum.VT_ARRAY | VarEnum.VT_UI1;

        if (typeof(short) == type) return VarEnum.VT_I2;

        if (typeof(short[]) == type) return VarEnum.VT_ARRAY | VarEnum.VT_I2;

        if (typeof(ushort) == type) return VarEnum.VT_UI2;

        if (typeof(ushort[]) == type) return VarEnum.VT_ARRAY | VarEnum.VT_UI2;

        if (typeof(int) == type) return VarEnum.VT_I4;

        if (typeof(int[]) == type) return VarEnum.VT_ARRAY | VarEnum.VT_I4;

        if (typeof(uint) == type) return VarEnum.VT_UI4;

        if (typeof(uint[]) == type) return VarEnum.VT_ARRAY | VarEnum.VT_UI4;

        if (typeof(long) == type) return VarEnum.VT_I8;

        if (typeof(long[]) == type) return VarEnum.VT_ARRAY | VarEnum.VT_I8;

        if (typeof(ulong) == type) return VarEnum.VT_UI8;

        if (typeof(ulong[]) == type) return VarEnum.VT_ARRAY | VarEnum.VT_UI8;

        if (typeof(float) == type) return VarEnum.VT_R4;

        if (typeof(float[]) == type) return VarEnum.VT_ARRAY | VarEnum.VT_R4;

        if (typeof(double) == type) return VarEnum.VT_R8;

        if (typeof(double[]) == type) return VarEnum.VT_ARRAY | VarEnum.VT_R8;

        if (typeof(DateTime) == type) return VarEnum.VT_DATE;

        if (typeof(DateTime[]) == type) return VarEnum.VT_ARRAY | VarEnum.VT_DATE;

        if (typeof(bool) == type) return VarEnum.VT_BOOL;

        if (typeof(bool[]) == type) return VarEnum.VT_ARRAY | VarEnum.VT_BOOL;

        if (typeof(string) == type) return VarEnum.VT_BSTR;

        if (typeof(decimal) == type) return VarEnum.VT_DECIMAL;

        if (typeof(decimal[]) == type) return VarEnum.VT_ARRAY | VarEnum.VT_DECIMAL;

        if (throwOnError) throw new ArgumentException(SR.InvalidDataTypeForExtendedProperty);

        return VarEnum.VT_UNKNOWN;
    }
}