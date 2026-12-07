// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.InteropServices;

namespace System.Windows.Xps.Serialization.RCW
{
    [Guid("D1C87F0D-E947-4754-8A25-971478F7E83E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IXpsOMDocumentCollection
    {
        void Append([In] IXpsOMDocument document);
        IXpsOMDocument GetAt([In] uint index);
        uint GetCount();
        void InsertAt([In] uint index, [In] IXpsOMDocument document);
        void RemoveAt([In] uint index);
        void SetAt([In] uint index, [In] IXpsOMDocument document);
    }
}
