// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace ABI.System;

internal struct Boolean
{
    private byte value;

    public static bool CreateMarshaler(bool value)
    {
        return value;
    }

    public static Boolean GetAbi(bool value)
    {
        return new Boolean { value = (byte)(value ? 1 : 0) };
    }

    public static bool FromAbi(Boolean abi)
    {
        return abi.value != 0;
    }

    public static unsafe void CopyAbi(bool value, IntPtr dest)
    {
        *(byte*)dest.ToPointer() = GetAbi(value).value;
    }

    public static Boolean FromManaged(bool value)
    {
        return GetAbi(value);
    }

    public static unsafe void CopyManaged(bool arg, IntPtr dest)
    {
        *(byte*)dest.ToPointer() = FromManaged(arg).value;
    }

    public static void DisposeMarshaler(bool m)
    {
    }

    public static void DisposeAbi(byte abi)
    {
    }
}

internal struct Char
{
    private ushort value;

    public static char CreateMarshaler(char value)
    {
        return value;
    }

    public static Char GetAbi(char value)
    {
        return new Char { value = value };
    }

    public static char FromAbi(Char abi)
    {
        return (char)abi.value;
    }

    public static unsafe void CopyAbi(char value, IntPtr dest)
    {
        *(ushort*)dest.ToPointer() = GetAbi(value).value;
    }

    public static Char FromManaged(char value)
    {
        return GetAbi(value);
    }

    public static unsafe void CopyManaged(char arg, IntPtr dest)
    {
        *(ushort*)dest.ToPointer() = FromManaged(arg).value;
    }

    public static void DisposeMarshaler(char m)
    {
    }

    public static void DisposeAbi(Char abi)
    {
    }
}