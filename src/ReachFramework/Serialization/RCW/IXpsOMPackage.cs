// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.InteropServices;

namespace System.Windows.Xps.Serialization.RCW
{
    [Guid("18C3DF65-81E1-4674-91DC-FC452F5A416F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IXpsOMPackage
    {
        IXpsOMCoreProperties GetCoreProperties();
        IOpcPartUri GetDiscardControlPartName();
        IXpsOMDocumentSequence GetDocumentSequence();
        IXpsOMImageResource GetThumbnailResource();
        void SetCoreProperties([In] IXpsOMCoreProperties coreProperties);
        void SetDiscardControlPartName([In] IOpcPartUri discardControlPartUri);
        void SetDocumentSequence([In] IXpsOMDocumentSequence documentSequence);
        void SetThumbnailResource([In] IXpsOMImageResource imageResource);
        void WriteToFile([In] string fileName, [In] ref _SECURITY_ATTRIBUTES securityAttributes, [In] uint flagsAndAttributes, [In] int optimizeMarkupSize);
        void WriteToStream([In] ISequentialStream stream, [In] int optimizeMarkupSize);
    }
}
