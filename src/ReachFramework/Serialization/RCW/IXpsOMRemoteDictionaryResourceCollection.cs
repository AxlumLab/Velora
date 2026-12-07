// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.InteropServices;

namespace System.Windows.Xps.Serialization.RCW
{
    [Guid("5C38DB61-7FEC-464A-87BD-41E3BEF018BE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IXpsOMRemoteDictionaryResourceCollection
    {
        void Append([In] IXpsOMRemoteDictionaryResource @object);
        IXpsOMRemoteDictionaryResource GetAt([In] uint index);
        IXpsOMRemoteDictionaryResource GetByPartName([In] IOpcPartUri partName);
        uint GetCount();
        void InsertAt([In] uint index, [In] IXpsOMRemoteDictionaryResource @object);
        void RemoveAt([In] uint index);
        void SetAt([In] uint index, [In] IXpsOMRemoteDictionaryResource @object);
    }
}
