// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace System.Windows.Xps.Serialization.RCW
{
    [Guid("3B0B6D38-53AD-41DA-B212-D37637A6714E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IXpsDocumentPackageTarget
    {
        [return: MarshalAs(UnmanagedType.Interface)]
        IXpsOMPackageWriter GetXpsOMPackageWriter([MarshalAs(UnmanagedType.Interface)][In] IOpcPartUri documentSequencePartName, [MarshalAs(UnmanagedType.Interface)][In] IOpcPartUri discardControlPartName);
        [return: MarshalAs(UnmanagedType.Interface)]
        IXpsOMObjectFactory GetXpsOMFactory();
        [return: ComAliasName("System.Windows.Xps.Serialization.RCW.XPS_DOCUMENT_TYPE")]
        XPS_DOCUMENT_TYPE GetXpsType();
    }
}
