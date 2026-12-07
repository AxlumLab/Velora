// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace System.Windows.Xps.Serialization.RCW
{
    [Guid("F4CF7729-4864-4275-99B3-A8717163ECAF"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IXpsOMPartResources
    {
        [return: MarshalAs(UnmanagedType.Interface)]
        IXpsOMFontResourceCollection GetFontResources();
        [return: MarshalAs(UnmanagedType.Interface)]
        IXpsOMImageResourceCollection GetImageResources();
        [return: MarshalAs(UnmanagedType.Interface)]
        IXpsOMColorProfileResourceCollection GetColorProfileResources();
        [return: MarshalAs(UnmanagedType.Interface)]
        IXpsOMRemoteDictionaryResourceCollection GetRemoteDictionaryResources();
    }
}
