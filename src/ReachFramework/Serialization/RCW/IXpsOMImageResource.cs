// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

namespace System.Windows.Xps.Serialization.RCW
{
    [Guid("3DB8417D-AE50-485E-9A44-D7758F78A23F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IXpsOMImageResource : IXpsOMResource
    {
        [return: MarshalAs(UnmanagedType.Interface)]
        IStream GetStream();
        void SetContent([MarshalAs(UnmanagedType.Interface)][In] IStream sourceStream, [ComAliasName("System.Windows.Xps.Serialization.RCW.XPS_IMAGE_TYPE")][In] XPS_IMAGE_TYPE imageType, [MarshalAs(UnmanagedType.Interface)][In] IOpcPartUri partName);
        [return: ComAliasName("System.Windows.Xps.Serialization.RCW.XPS_IMAGE_TYPE")]
        XPS_IMAGE_TYPE GetImageType();
    }
}
