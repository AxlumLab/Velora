// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.InteropServices;

namespace System.Windows.Xps.Serialization.RCW
{
    [Guid("57C650D4-067C-4893-8C33-F62A0633730F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IXpsOMPartUriCollection
    {
        uint GetCount();
        IOpcPartUri GetAt([In] uint index);
        void InsertAt([In] uint index, [In] IOpcPartUri partUri);
        void RemoveAt([In] uint index);
        void SetAt([In] uint index, [In] IOpcPartUri partUri);
        void Append([In] IOpcPartUri partUri);
    }
}
