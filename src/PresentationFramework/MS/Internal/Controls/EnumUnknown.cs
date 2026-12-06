// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Helper object implementing IEnumUnknown for enumerating controls            
//
//              Source copied from AxContainer.cs
//

using System.Runtime.InteropServices;
using MS.Win32;

namespace MS.Internal.Controls;

internal unsafe class EnumUnknown : UnsafeNativeMethods.IEnumUnknown
{
    private readonly object[] arr;
    private readonly int size;
    private int loc;

    internal EnumUnknown(object[] arr)
    {
        this.arr = arr;
        loc = 0;
        size = arr == null ? 0 : arr.Length;
    }

    private EnumUnknown(object[] arr, int loc)
        : this(arr)
    {
        this.loc = loc;
    }

    int UnsafeNativeMethods.IEnumUnknown.Next(int celt, IntPtr rgelt, IntPtr pceltFetched)
    {
        if (pceltFetched != IntPtr.Zero)
            Marshal.WriteInt32(pceltFetched, 0, 0);

        if (celt < 0) return NativeMethods.E_INVALIDARG;

        var fetched = 0;
        if (loc >= size)
            fetched = 0;
        else
            for (; loc < size && fetched < celt; ++loc)
                if (arr[loc] != null)
                {
#if WPF_XPLAT
                    Marshal.WriteIntPtr(rgelt, IntPtr.Zero);
#else
                    Marshal.WriteIntPtr(rgelt, Marshal.GetIUnknownForObject(this.arr[this.loc]));
#endif
                    rgelt = (IntPtr)(rgelt + (long)sizeof(IntPtr));
                    ++fetched;
                }

        if (pceltFetched != IntPtr.Zero)
            Marshal.WriteInt32(pceltFetched, 0, fetched);

        if (fetched != celt) return NativeMethods.S_FALSE;
        return NativeMethods.S_OK;
    }

    int UnsafeNativeMethods.IEnumUnknown.Skip(int celt)
    {
        loc += celt;
        if (loc >= size) return NativeMethods.S_FALSE;
        return NativeMethods.S_OK;
    }

    void UnsafeNativeMethods.IEnumUnknown.Reset()
    {
        loc = 0;
    }

    void UnsafeNativeMethods.IEnumUnknown.Clone(out UnsafeNativeMethods.IEnumUnknown ppenum)
    {
        ppenum = new EnumUnknown(arr, loc);
    }
}