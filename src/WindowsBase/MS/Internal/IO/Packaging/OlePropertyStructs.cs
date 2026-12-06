// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

namespace MS.Internal.IO.Packaging;

[StructLayout(LayoutKind.Sequential, Pack = 0)]
internal struct STATPROPSTG
{
    [MarshalAs(UnmanagedType.LPWStr)] private string lpwstrName;
    private UInt32 propid;
    private VARTYPE vt;
}

[StructLayout(LayoutKind.Sequential, Pack = 0)]
internal struct STATPROPSETSTG
{
    private Guid fmtid;
    private Guid clsid;
    private UInt32 grfFlags;
    private FILETIME mtime;
    private FILETIME ctime;
    private FILETIME atime;
    private UInt32 dwOSVersion;
}

[StructLayout(LayoutKind.Sequential, Pack = 0)]
internal struct PROPVARIANT
{
    internal VARTYPE vt;

    internal ushort wReserved1;

    internal ushort wReserved2;

    internal ushort wReserved3;

    internal PropVariantUnion union;
}

internal enum VARTYPE : short
{
    VT_BSTR = 8, // BSTR allocated using SysAllocString

    VT_LPSTR = 30,

    VT_FILETIME = 64
}

[StructLayout(LayoutKind.Explicit)]
internal struct PropVariantUnion
{
    [FieldOffset(0)] internal sbyte cVal;

    [FieldOffset(0)] internal byte bVal;

    [FieldOffset(0)] internal short iVal;

    [FieldOffset(0)] internal ushort uiVal;

    [FieldOffset(0)] internal int lVal;

    [FieldOffset(0)] internal uint ulVal;

    [FieldOffset(0)] internal int intVal;

    [FieldOffset(0)] internal uint uintVal;

    [FieldOffset(0)] internal Int64 hVal;

    [FieldOffset(0)] internal UInt64 uhVal;

    [FieldOffset(0)] internal float fltVal;

    [FieldOffset(0)] internal double dblVal;

    [FieldOffset(0)] internal short boolVal;

    [FieldOffset(0)] internal int scode;

    [FieldOffset(0)] internal CY cyVal;

    [FieldOffset(0)] internal double date;

    [FieldOffset(0)] internal FILETIME filetime;


    [FieldOffset(0)] internal IntPtr puuid;

    [FieldOffset(0)] internal IntPtr pclipdata;

    [FieldOffset(0)] internal IntPtr bstrVal;

    [FieldOffset(0)] internal BSTRBLOB bstrblobVal;

    [FieldOffset(0)] internal BLOB blob;

    [FieldOffset(0)] internal IntPtr pszVal;

    [FieldOffset(0)] internal IntPtr pwszVal;

    [FieldOffset(0)] internal IntPtr punkVal;

    [FieldOffset(0)] internal IntPtr pdispVal;

    [FieldOffset(0)] internal IntPtr pStream;

    [FieldOffset(0)] internal IntPtr pStorage;

    [FieldOffset(0)] internal IntPtr pVersionedStream;

    [FieldOffset(0)] internal IntPtr parray;

    [FieldOffset(0)] internal CArray cArray;

    [FieldOffset(0)] internal IntPtr pcVal;

    [FieldOffset(0)] internal IntPtr pbVal;

    [FieldOffset(0)] internal IntPtr piVal;

    [FieldOffset(0)] internal IntPtr puiVal;

    [FieldOffset(0)] internal IntPtr plVal;

    [FieldOffset(0)] internal IntPtr pulVal;

    [FieldOffset(0)] internal IntPtr pintVal;

    [FieldOffset(0)] internal IntPtr puintVal;

    [FieldOffset(0)] internal IntPtr pfltVal;

    [FieldOffset(0)] internal IntPtr pdblVal;

    [FieldOffset(0)] internal IntPtr pboolVal;

    [FieldOffset(0)] internal IntPtr pdecVal;

    [FieldOffset(0)] internal IntPtr pscode;

    [FieldOffset(0)] internal IntPtr pcyVal;

    [FieldOffset(0)] internal IntPtr pdate;

    [FieldOffset(0)] internal IntPtr pbstrVal;

    [FieldOffset(0)] internal IntPtr ppunkVal;

    [FieldOffset(0)] internal IntPtr ppdispVal;

    [FieldOffset(0)] internal IntPtr pparray;

    [FieldOffset(0)] internal IntPtr pvarVal;
}

// 
// NOTE: Verifiability requires that the 
// fields of these value-types need to be public
// since PropVariantUnion has explicit layout,
// and has these value-types as its fields in a way that 
// overlaps with other PropVariantUnion fields
// (same FieldOffset for multiple fields).
//

[StructLayout(LayoutKind.Sequential, Pack = 0)]
internal struct CY
{
    public uint Lo;
    public int Hi;
}

[StructLayout(LayoutKind.Sequential, Pack = 0)]
internal struct BSTRBLOB
{
    public uint cbSize;
    public IntPtr pData;
}

[StructLayout(LayoutKind.Sequential, Pack = 0)]
internal struct BLOB
{
    public uint cbSize;
    public IntPtr pBlobData;
}

[StructLayout(LayoutKind.Sequential, Pack = 0)]
internal struct CArray
{
    public uint cElems;
    public IntPtr pElems;
}

internal enum PropSpecType
{
    Name = 0,
    Id = 1
}

[StructLayout(LayoutKind.Explicit)]
internal struct PROPSPECunion
{
    [FieldOffset(0)] internal IntPtr name; // kind=0

    [FieldOffset(0)] internal uint propId; // kind=1   
}

[StructLayout(LayoutKind.Sequential, Pack = 0)]
internal struct PROPSPEC
{
    internal uint propType; // ULONG in COM is UInt32 in .NET

    internal PROPSPECunion union;
}

internal static class FormatId
{
    internal static Guid SummaryInformation =
        new("{F29F85E0-4FF9-1068-AB91-08002B27B3D9}");

    internal static Guid DocumentSummaryInformation =
        new("{D5CDD502-2E9C-101B-9397-08002B2CF9AE}");
}

internal static class PropertyId
{
    internal const uint Title = 0x00000002;
    internal const uint Subject = 0x00000003;
    internal const uint Creator = 0x00000004;
    internal const uint Keywords = 0x00000005;
    internal const uint Description = 0x00000006;
    internal const uint LastModifiedBy = 0x00000008;
    internal const uint Revision = 0x00000009;
    internal const uint LastPrinted = 0x0000000B;
    internal const uint DateCreated = 0x0000000C;
    internal const uint DateModified = 0x0000000D;

    internal const uint Category = 0x00000002;
    internal const uint Identifier = 0x00000012;
    internal const uint ContentType = 0x0000001A;
    internal const uint Language = 0x0000001B;
    internal const uint Version = 0x0000001C;
    internal const uint ContentStatus = 0x0000001D;
}