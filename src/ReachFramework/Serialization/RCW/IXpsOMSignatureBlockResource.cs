// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

namespace System.Windows.Xps.Serialization.RCW
{
    [Guid("4776AD35-2E04-4357-8743-EBF6C171A905"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IXpsOMSignatureBlockResource : IXpsOMResource
    {
        [return: MarshalAs(UnmanagedType.Interface)]
        new IOpcPartUri GetPartName();
        new void SetPartName([MarshalAs(UnmanagedType.Interface)][In] IOpcPartUri partUri);
        [return: MarshalAs(UnmanagedType.Interface)]
        IXpsOMDocument GetOwner();
        [return: MarshalAs(UnmanagedType.Interface)]
        IStream GetStream();
        void SetContent([MarshalAs(UnmanagedType.Interface)][In] IStream sourceStream, [MarshalAs(UnmanagedType.Interface)][In] IOpcPartUri partName);
    }
}
