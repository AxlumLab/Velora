// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.InteropServices;

namespace System.Windows.Xps.Serialization.RCW
{
    [Guid("AB8F5D8E-351B-4D33-AAED-FA56F0022931"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IXpsOMSignatureBlockResourceCollection
    {
        void Append([In] IXpsOMSignatureBlockResource signatureBlockResource);
        IXpsOMSignatureBlockResource GetAt([In] uint index);
        IXpsOMSignatureBlockResource GetByPartName([In] IOpcPartUri partName);
        uint GetCount();
        void InsertAt([In] uint index, [In] IXpsOMSignatureBlockResource signatureBlockResource);
        void RemoveAt([In] uint index);
        void SetAt([In] uint index, [In] IXpsOMSignatureBlockResource signatureBlockResource);
    }
}
