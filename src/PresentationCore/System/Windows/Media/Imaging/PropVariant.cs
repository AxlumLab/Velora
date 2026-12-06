// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using MS.Internal;
using MS.Win32.PresentationCore;

//
// This class wraps a PROPVARIANT type for interop with the unmanaged metadata APIs.  Only
// the capabilities used by this API are supported (so for example, there is no SAFEARRAY, IDispatch,
// general VT_UNKNOWN support, etc.)
//
// The types are mapped to C# types as follows:
//
// byte <=> VT_UI1
// sbyte <=> VT_I1
// char <=> VT_LPSTR (size 1)
// ushort <=> VT_UI2
// short <=> VT_I2
// String <=> VT_LPWSTR
// uint <=> VT_UI4
// int <=> VT_I4
// UInt64 <=> VT_UI8
// Int64 <=> VT_I8
// float <=> VT_R4
// double <=> VT_R8
// Guid <=> VT_CLSID
// bool <=> VT_BOOL
// BitmapMetadata <=> VT_UNKNOWN (IWICMetadataQueryReader)
// BitmapMetadataBlob <=> VT_BLOB
//
// For array types:
//
// byte[] <=> VT_UI1|VT_VECTOR
// sbyte[] <=> VT_I1|VT_VECTOR
// char[] <=> VT_LPSTR (size is length of array - treated as ASCII string) - read back is String, use ToCharArray().
// char[][] <=> VT_LPSTR|VT_VECTOR (array of ASCII strings)
// ushort[] <=> VT_UI2|VT_VECTOR
// short[] <=> VT_I2|VT_VECTOR
// String[] <=> VT_LPWSTR|VT_VECTOR
// uint[] <=> VT_UI4|VT_VECTOR
// int[] <=> VT_I4|VT_VECTOR
// UInt64[] <=> VT_UI8|VT_VECTOR
// Int64[] <=> VT_I8|VT_VECTOR
// float[] <=> VT_R4|VT_VECTOR
// double[] <=> VT_R8|VT_VECTOR
// Guid[] <=> VT_CLSID|VT_VECTOR
// bool[] <=> VT_BOOL|VT_VECTOR
//

namespace System.Windows.Media.Imaging;

[StructLayout(LayoutKind.Sequential, Pack = 0)]
internal struct PROPARRAY
{
    internal UInt32 cElems;
    internal IntPtr pElems;
}

[StructLayout(LayoutKind.Explicit, Pack = 1)]
internal unsafe struct PROPVARIANT
{
    [FieldOffset(0)] internal ushort varType;
    [FieldOffset(2)] internal ushort wReserved1;
    [FieldOffset(4)] internal ushort wReserved2;
    [FieldOffset(6)] internal ushort wReserved3;

    [FieldOffset(8)] internal byte bVal;
    [FieldOffset(8)] internal sbyte cVal;
    [FieldOffset(8)] internal ushort uiVal;
    [FieldOffset(8)] internal short iVal;
    [FieldOffset(8)] internal UInt32 uintVal;
    [FieldOffset(8)] internal Int32 intVal;
    [FieldOffset(8)] internal UInt64 ulVal;
    [FieldOffset(8)] internal Int64 lVal;
    [FieldOffset(8)] internal float fltVal;
    [FieldOffset(8)] internal double dblVal;
    [FieldOffset(8)] internal short boolVal;
    [FieldOffset(8)] internal IntPtr pclsidVal; //this is for GUID ID pointer
    [FieldOffset(8)] internal IntPtr pszVal; //this is for ansi string pointer
    [FieldOffset(8)] internal IntPtr pwszVal; //this is for Unicode string pointer
    [FieldOffset(8)] internal IntPtr punkVal; //this is for punkVal (interface pointer)
    [FieldOffset(8)] internal PROPARRAY ca;
    [FieldOffset(8)] internal FILETIME filetime;


    private static unsafe void CopyBytes(
        byte* pbTo,
        int cbTo,
        byte* pbFrom,
        int cbFrom
    )
    {
        if (cbFrom > cbTo) throw new InvalidOperationException(SR.Image_InsufficientBufferSize);

        var pCurFrom = pbFrom;
        var pCurTo = pbTo;

        for (var i = 0; i < cbFrom; i++) pCurTo[i] = pCurFrom[i];
    }

    internal void InitVector(Array array, Type type, VarEnum varEnum)
    {
        Init(array, type, varEnum | VarEnum.VT_VECTOR);
    }

    internal void Init(Array array, Type type, VarEnum vt)
    {
        varType = (ushort)vt;
        ca.cElems = 0;
        ca.pElems = IntPtr.Zero;

        var length = array.Length;

        if (length > 0)
        {
            long size = Marshal.SizeOf(type) * length;
            var destPtr = IntPtr.Zero;

            try
            {
                destPtr = Marshal.AllocCoTaskMem((int)size);

                unsafe
                {
                    fixed (byte* sourcePtr = &MemoryMarshal.GetArrayDataReference(array))
                    {
                        CopyBytes((byte*)destPtr, (int)size, sourcePtr, (int)size);
                    }
                }

                ca.cElems = (uint)length;
                ca.pElems = destPtr;

                destPtr = IntPtr.Zero;
            }
            finally
            {
                if (destPtr != IntPtr.Zero) Marshal.FreeCoTaskMem(destPtr);
            }
        }
    }

    internal void Init(string[] value, bool fAscii)
    {
        varType = (ushort)(fAscii ? VarEnum.VT_LPSTR : VarEnum.VT_LPWSTR);
        varType |= (ushort)VarEnum.VT_VECTOR;
        ca.cElems = 0;
        ca.pElems = IntPtr.Zero;

        var length = value.Length;

        if (length > 0)
        {
            var destPtr = IntPtr.Zero;
            var sizeIntPtr = 0;
            sizeIntPtr = sizeof(IntPtr);
            long size = sizeIntPtr * length;
            var index = 0;

            try
            {
                var pString = IntPtr.Zero;

                destPtr = Marshal.AllocCoTaskMem((int)size);

                for (index = 0; index < length; index++)
                {
                    if (fAscii)
                        pString = Marshal.StringToCoTaskMemAnsi(value[index]);
                    else
                        pString = Marshal.StringToCoTaskMemUni(value[index]);
                    Marshal.WriteIntPtr(destPtr, index * sizeIntPtr, pString);
                }

                ca.cElems = (uint)length;
                ca.pElems = destPtr;
                destPtr = IntPtr.Zero;
            }
            finally
            {
                if (destPtr != IntPtr.Zero)
                {
                    for (var i = 0; i < index; i++)
                    {
                        var pString = Marshal.ReadIntPtr(destPtr, i * sizeIntPtr);
                        Marshal.FreeCoTaskMem(pString);
                    }

                    Marshal.FreeCoTaskMem(destPtr);
                }
            }
        }
    }

    internal void Init(object value)
    {
        if (value == null)
        {
            varType = (ushort)VarEnum.VT_EMPTY;
        }
        else if (value is Array)
        {
            var type = value.GetType();

            if (type == typeof(sbyte[]))
            {
                InitVector(value as Array, typeof(sbyte), VarEnum.VT_I1);
            }
            else if (type == typeof(byte[]))
            {
                InitVector(value as Array, typeof(byte), VarEnum.VT_UI1);
            }
            else if (value is char[])
            {
                varType = (ushort)VarEnum.VT_LPSTR;
                pszVal = Marshal.StringToCoTaskMemAnsi(new string(value as char[]));
            }
            else if (value is char[][])
            {
                var charArray = value as char[][];

                var strArray = new string[charArray.GetLength(0)];

                for (var i = 0; i < charArray.Length; i++) strArray[i] = new string(charArray[i]);

                Init(strArray, true);
            }
            else if (type == typeof(short[]))
            {
                InitVector(value as Array, typeof(short), VarEnum.VT_I2);
            }
            else if (type == typeof(ushort[]))
            {
                InitVector(value as Array, typeof(ushort), VarEnum.VT_UI2);
            }
            else if (type == typeof(int[]))
            {
                InitVector(value as Array, typeof(int), VarEnum.VT_I4);
            }
            else if (type == typeof(uint[]))
            {
                InitVector(value as Array, typeof(uint), VarEnum.VT_UI4);
            }
            else if (type == typeof(long[]))
            {
                InitVector(value as Array, typeof(long), VarEnum.VT_I8);
            }
            else if (type == typeof(ulong[]))
            {
                InitVector(value as Array, typeof(ulong), VarEnum.VT_UI8);
            }
            else if (value is float[])
            {
                InitVector(value as Array, typeof(float), VarEnum.VT_R4);
            }
            else if (value is double[])
            {
                InitVector(value as Array, typeof(double), VarEnum.VT_R8);
            }
            else if (value is Guid[])
            {
                InitVector(value as Array, typeof(Guid), VarEnum.VT_CLSID);
            }
            else if (value is string[])
            {
                Init(value as string[], false);
            }
            else if (value is bool[])
            {
                var boolArray = value as bool[];
                var array = new short[boolArray.Length];

                for (var i = 0; i < boolArray.Length; i++) array[i] = (short)(boolArray[i] ? -1 : 0);

                InitVector(array, typeof(short), VarEnum.VT_BOOL);
            }
            else
            {
                throw new InvalidOperationException(SR.Image_PropertyNotSupported);
            }
        }
        else
        {
            var type = value.GetType();

            if (value is string)
            {
                varType = (ushort)VarEnum.VT_LPWSTR;
                pwszVal = Marshal.StringToCoTaskMemUni(value as string);
            }
            else if (type == typeof(sbyte))
            {
                varType = (ushort)VarEnum.VT_I1;
                cVal = (sbyte)value;
            }
            else if (type == typeof(byte))
            {
                varType = (ushort)VarEnum.VT_UI1;
                bVal = (byte)value;
            }
            else if (type == typeof(FILETIME))
            {
                varType = (ushort)VarEnum.VT_FILETIME;
                filetime = (FILETIME)value;
            }
            else if (value is char)
            {
                varType = (ushort)VarEnum.VT_LPSTR;
                pszVal = Marshal.StringToCoTaskMemAnsi(new string(stackalloc char[] { (char)value }));
            }
            else if (type == typeof(short))
            {
                varType = (ushort)VarEnum.VT_I2;
                iVal = (short)value;
            }
            else if (type == typeof(ushort))
            {
                varType = (ushort)VarEnum.VT_UI2;
                uiVal = (ushort)value;
            }
            else if (type == typeof(int))
            {
                varType = (ushort)VarEnum.VT_I4;
                intVal = (int)value;
            }
            else if (type == typeof(uint))
            {
                varType = (ushort)VarEnum.VT_UI4;
                uintVal = (uint)value;
            }
            else if (type == typeof(long))
            {
                varType = (ushort)VarEnum.VT_I8;
                lVal = (long)value;
            }
            else if (type == typeof(ulong))
            {
                varType = (ushort)VarEnum.VT_UI8;
                ulVal = (ulong)value;
            }
            else if (value is float)
            {
                varType = (ushort)VarEnum.VT_R4;
                fltVal = (float)value;
            }
            else if (value is double)
            {
                varType = (ushort)VarEnum.VT_R8;
                dblVal = (double)value;
            }
            else if (value is Guid)
            {
                var guid = ((Guid)value).ToByteArray();
                varType = (ushort)VarEnum.VT_CLSID;
                pclsidVal = Marshal.AllocCoTaskMem(guid.Length);
                Marshal.Copy(guid, 0, pclsidVal, guid.Length);
            }
            else if (value is bool)
            {
                varType = (ushort)VarEnum.VT_BOOL;
                boolVal = (short)((bool)value ? -1 : 0);
            }
            else if (value is BitmapMetadataBlob)
            {
                Init((value as BitmapMetadataBlob).InternalGetBlobValue(), typeof(byte), VarEnum.VT_BLOB);
            }
            else if (value is BitmapMetadata)
            {
                var punkTemp = IntPtr.Zero;
                var metadata = value as BitmapMetadata;

                var metadataHandle = metadata.InternalMetadataHandle;

                if (metadataHandle == null || metadataHandle.IsInvalid) throw new NotImplementedException();

                var wicMetadataQueryReader = MILGuidData.IID_IWICMetadataQueryReader;
                HRESULT.Check(UnsafeNativeMethods.MILUnknown.QueryInterface(
                    metadataHandle,
                    ref wicMetadataQueryReader,
                    out punkTemp));

                varType = (ushort)VarEnum.VT_UNKNOWN;
                punkVal = punkTemp;
            }
            else
            {
                throw new InvalidOperationException(SR.Image_PropertyNotSupported);
            }
        }
    }

    internal void Clear()
    {
        var vt = (VarEnum)varType;

        if ((vt & VarEnum.VT_VECTOR) != 0 || vt == VarEnum.VT_BLOB)
        {
            if (ca.pElems != IntPtr.Zero)
            {
                vt &= ~VarEnum.VT_VECTOR;

                if (vt == VarEnum.VT_UNKNOWN)
                {
                    var punkPtr = ca.pElems;
                    var sizeIntPtr = 0;
                    sizeIntPtr = sizeof(IntPtr);

                    for (uint i = 0; i < ca.cElems; i++)
                        // Return value ignored on purpose.
                        UnsafeNativeMethods.MILUnknown.Release(Marshal.ReadIntPtr(punkPtr, (int)(i * sizeIntPtr)));
                }
                else if (vt is VarEnum.VT_LPWSTR or VarEnum.VT_LPSTR)
                {
                    var strPtr = ca.pElems;
                    var sizeIntPtr = 0;
                    sizeIntPtr = sizeof(IntPtr);

                    for (uint i = 0; i < ca.cElems; i++)
                        Marshal.FreeCoTaskMem(Marshal.ReadIntPtr(strPtr, (int)(i * sizeIntPtr)));
                }

                Marshal.FreeCoTaskMem(ca.pElems);
            }
        }
        else if (vt is VarEnum.VT_LPWSTR or
                 VarEnum.VT_LPSTR or
                 VarEnum.VT_CLSID)
        {
            Marshal.FreeCoTaskMem(pwszVal);
        }
        else if (vt == VarEnum.VT_UNKNOWN)
        {
            // Return value ignored on purpose.
            UnsafeNativeMethods.MILUnknown.Release(punkVal);
        }

        vt = VarEnum.VT_EMPTY;
    }

    internal object ToObject(object syncObject)
    {
        var vt = (VarEnum)varType;

        if ((vt & VarEnum.VT_VECTOR) != 0)
            switch (vt & ~VarEnum.VT_VECTOR)
            {
                case VarEnum.VT_EMPTY:
                    return null;

                case VarEnum.VT_I1:
                {
                    var array = new sbyte[ca.cElems];
                    for (var i = 0; i < ca.cElems; i++)
                        array[i] = (sbyte)Marshal.ReadByte(ca.pElems, i);
                    return array;
                }

                case VarEnum.VT_UI1:
                {
                    var array = new byte[ca.cElems];
                    Marshal.Copy(ca.pElems, array, 0, (int)ca.cElems);
                    return array;
                }

                case VarEnum.VT_I2:
                {
                    var array = new short[ca.cElems];
                    Marshal.Copy(ca.pElems, array, 0, (int)ca.cElems);
                    return array;
                }

                case VarEnum.VT_UI2:
                {
                    var array = new ushort[ca.cElems];
                    for (var i = 0; i < ca.cElems; i++)
                        array[i] = (ushort)Marshal.ReadInt16(ca.pElems, i * sizeof(ushort));
                    return array;
                }

                case VarEnum.VT_I4:
                {
                    var array = new int[ca.cElems];
                    Marshal.Copy(ca.pElems, array, 0, (int)ca.cElems);
                    return array;
                }

                case VarEnum.VT_UI4:
                {
                    var array = new uint[ca.cElems];
                    for (var i = 0; i < ca.cElems; i++)
                        array[i] = (uint)Marshal.ReadInt32(ca.pElems, i * sizeof(uint));
                    return array;
                }

                case VarEnum.VT_I8:
                {
                    var array = new long[ca.cElems];
                    Marshal.Copy(ca.pElems, array, 0, (int)ca.cElems);
                    return array;
                }

                case VarEnum.VT_UI8:
                {
                    var array = new ulong[ca.cElems];
                    for (var i = 0; i < ca.cElems; i++)
                        array[i] = (ulong)Marshal.ReadInt64(ca.pElems, i * sizeof(ulong));
                    return array;
                }

                case VarEnum.VT_R4:
                {
                    var array = new float[ca.cElems];
                    Marshal.Copy(ca.pElems, array, 0, (int)ca.cElems);
                    return array;
                }

                case VarEnum.VT_R8:
                {
                    var array = new double[ca.cElems];
                    Marshal.Copy(ca.pElems, array, 0, (int)ca.cElems);
                    return array;
                }

                case VarEnum.VT_BOOL:
                {
                    var array = new bool[ca.cElems];
                    for (var i = 0; i < ca.cElems; i++)
                        array[i] = Marshal.ReadInt16(ca.pElems, i * sizeof(ushort)) != 0;
                    return array;
                }

                case VarEnum.VT_CLSID:
                {
                    var array = new Guid[ca.cElems];
                    for (var i = 0; i < ca.cElems; i++)
                    {
                        var guid = new byte[16];
                        Marshal.Copy(ca.pElems, guid, i * 16, 16);
                        array[i] = new Guid(guid);
                    }

                    return array;
                }

                case VarEnum.VT_LPSTR:
                {
                    var array = new string[ca.cElems];
                    var sizeIntPtr = 0;
                    sizeIntPtr = sizeof(IntPtr);

                    for (var i = 0; i < ca.cElems; i++)
                    {
                        var ptr = Marshal.ReadIntPtr(ca.pElems, i * sizeIntPtr);
                        array[i] = Marshal.PtrToStringAnsi(ptr);
                    }

                    return array;
                }

                case VarEnum.VT_LPWSTR:
                {
                    var array = new string[ca.cElems];
                    var sizeIntPtr = 0;
                    sizeIntPtr = sizeof(IntPtr);

                    for (var i = 0; i < ca.cElems; i++)
                    {
                        var ptr = Marshal.ReadIntPtr(ca.pElems, i * sizeIntPtr);
                        array[i] = Marshal.PtrToStringUni(ptr);
                    }

                    return array;
                }

                case VarEnum.VT_UNKNOWN:
                default:
                    break;
            }
        else
            switch (vt)
            {
                case VarEnum.VT_EMPTY:
                    return null;

                case VarEnum.VT_I1:
                    return cVal;

                case VarEnum.VT_UI1:
                    return bVal;

                case VarEnum.VT_I2:
                    return iVal;

                case VarEnum.VT_UI2:
                    return uiVal;

                case VarEnum.VT_I4:
                    return intVal;

                case VarEnum.VT_UI4:
                    return uintVal;

                case VarEnum.VT_I8:
                    return lVal;

                case VarEnum.VT_UI8:
                    return ulVal;

                case VarEnum.VT_R4:
                    return fltVal;

                case VarEnum.VT_R8:
                    return dblVal;

                case VarEnum.VT_FILETIME:
                    return filetime;

                case VarEnum.VT_BOOL:
                    return boolVal != 0;

                case VarEnum.VT_CLSID:
                    var guid = new byte[16];
                    Marshal.Copy(pclsidVal, guid, 0, 16);
                    return new Guid(guid);

                case VarEnum.VT_LPSTR:
                    return Marshal.PtrToStringAnsi(pszVal);

                case VarEnum.VT_LPWSTR:
                    return Marshal.PtrToStringUni(pwszVal);

                case VarEnum.VT_BLOB:
                {
                    var blob = new byte[ca.cElems];
                    Marshal.Copy(ca.pElems, blob, 0, (int)ca.cElems);
                    return new BitmapMetadataBlob(blob);
                }

                case VarEnum.VT_UNKNOWN:
                {
                    var queryHandle = IntPtr.Zero;
                    var guidIWICQueryWriter = MILGuidData.IID_IWICMetadataQueryWriter;
                    var guidIWICQueryReader = MILGuidData.IID_IWICMetadataQueryReader;

                    try
                    {
                        var hr = UnsafeNativeMethods.MILUnknown.QueryInterface(punkVal, ref guidIWICQueryWriter,
                            out queryHandle);

                        if (hr == HRESULT.S_OK)
                        {
                            // It's a IWICMetadataQueryWriter interface - read and write
                            SafeMILHandle metadataHandle = new(queryHandle);

                            // To avoid releasing the queryHandle in finally.
                            queryHandle = IntPtr.Zero;

                            return new BitmapMetadata(metadataHandle, false, false, syncObject);
                        }
                        else
                        {
                            hr = UnsafeNativeMethods.MILUnknown.QueryInterface(punkVal, ref guidIWICQueryReader,
                                out queryHandle);

                            if (hr == HRESULT.S_OK)
                            {
                                // It's a IWICMetadataQueryReader interface - read only
                                SafeMILHandle metadataHandle = new(queryHandle);

                                // To avoid releasing the queryHandle in finally.
                                queryHandle = IntPtr.Zero;

                                return new BitmapMetadata(metadataHandle, true, false, syncObject);
                            }

                            HRESULT.Check(hr);
                        }
                    }
                    finally
                    {
                        if (queryHandle != IntPtr.Zero)
                            UnsafeNativeMethods.MILUnknown.ReleaseInterface(ref queryHandle);
                    }

                    break;
                }
            }

        throw new NotSupportedException(SR.Image_PropertyNotSupported);
    }

    internal bool RequiresSyncObject => varType == (ushort)VarEnum.VT_UNKNOWN;
}