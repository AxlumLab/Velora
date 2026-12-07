// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace System.Windows.Xps.Serialization.RCW
{
    [Guid("94D8ABDE-AB91-46A8-82B7-F5B05EF01A96"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IXpsOMVisualCollection
    {
        uint GetCount();
        [return: MarshalAs(UnmanagedType.Interface)]
        IXpsOMVisual GetAt([In] uint index);
        void InsertAt([In] uint index, [MarshalAs(UnmanagedType.Interface)][In] IXpsOMVisual @object);
        void RemoveAt([In] uint index);
        void SetAt([In] uint index, [MarshalAs(UnmanagedType.Interface)][In] IXpsOMVisual @object);
        void Append([MarshalAs(UnmanagedType.Interface)][In] IXpsOMVisual @object);
    }
}
