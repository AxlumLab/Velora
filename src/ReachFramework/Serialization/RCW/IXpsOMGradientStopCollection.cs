// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.InteropServices;

namespace System.Windows.Xps.Serialization.RCW
{
    [Guid("C9174C3A-3CD3-4319-BDA4-11A39392CEEF"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IXpsOMGradientStopCollection
    {
        void Append([In] IXpsOMGradientStop stop);
        IXpsOMGradientStop GetAt([In] uint index);
        uint GetCount();
        void InsertAt([In] uint index, [In] IXpsOMGradientStop stop);
        void RemoveAt([In] uint index);
        void SetAt([In] uint index, [In] IXpsOMGradientStop stop);
    }
}
