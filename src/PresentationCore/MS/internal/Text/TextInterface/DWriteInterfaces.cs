// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;

namespace MS.Internal.Text.TextInterface;

[ComImport]
[Guid("cca920e4-52f0-492b-bfa8-29c72ee0a468")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal unsafe interface IDWriteFontCollectionLoaderMirror
{
    [PreserveSig]
    int CreateEnumeratorFromKey(
        /*[In, MarshalAs(UnmanagedType.Interface)]*/ IntPtr factory,
        [In] void* collectionKey,
        [In] [MarshalAs(UnmanagedType.U4)] uint collectionKeySize,
        /*[Out, MarshalAs(UnmanagedType.Interface)]*/ IntPtr* fontFileEnumerator
    );
}