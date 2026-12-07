// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace System.Windows.Xps.Serialization.RCW
{
    [Guid("12759630-5FBA-4283-8F7D-CCA849809EDB"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IXpsOMColorProfileResourceCollection
    {
        uint GetCount();
        [return: MarshalAs(UnmanagedType.Interface)]
        IXpsOMColorProfileResource GetAt([In] uint index);
        void InsertAt([In] uint index, [MarshalAs(UnmanagedType.Interface)][In] IXpsOMColorProfileResource @object);
        void RemoveAt([In] uint index);
        void SetAt([In] uint index, [MarshalAs(UnmanagedType.Interface)][In] IXpsOMColorProfileResource @object);
        void Append([MarshalAs(UnmanagedType.Interface)][In] IXpsOMColorProfileResource @object);
        [return: MarshalAs(UnmanagedType.Interface)]
        IXpsOMColorProfileResource GetByPartName([MarshalAs(UnmanagedType.Interface)][In] IOpcPartUri partName);
    }
}
