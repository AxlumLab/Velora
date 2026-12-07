// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

namespace System.Windows.Xps.Serialization.RCW
{
    [Guid("67BD7D69-1EEF-4BB1-B5E7-6F4F87BE8ABE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IXpsOMColorProfileResource : IXpsOMResource
    {
        [return: MarshalAs(UnmanagedType.Interface)]
        new IOpcPartUri GetPartName();
        new void SetPartName([MarshalAs(UnmanagedType.Interface)][In] IOpcPartUri partUri);
        [return: MarshalAs(UnmanagedType.Interface)]
        IStream GetStream();
        void SetContent([MarshalAs(UnmanagedType.Interface)][In] IStream sourceStream, [MarshalAs(UnmanagedType.Interface)][In] IOpcPartUri partName);
    }
}
