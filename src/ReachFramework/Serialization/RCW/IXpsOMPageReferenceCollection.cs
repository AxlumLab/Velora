// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.InteropServices;

namespace System.Windows.Xps.Serialization.RCW
{
    [Guid("CA16BA4D-E7B9-45C5-958B-F98022473745"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IXpsOMPageReferenceCollection
    {
        void Append([In] IXpsOMPageReference pageReference);
        IXpsOMPageReference GetAt([In] uint index);
        uint GetCount();
        void InsertAt([In] uint index, [In] IXpsOMPageReference pageReference);
        void RemoveAt([In] uint index);
        void SetAt([In] uint index, [In] IXpsOMPageReference pageReference);
    }
}
