// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.InteropServices;

namespace System.Windows.Xps.Serialization.RCW
{
    [Guid("2C2C94CB-AC5F-4254-8EE9-23948309D9F0"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IXpsOMDocument : IXpsOMPart
    {
        IXpsOMDocument Clone();
        IXpsOMDocumentStructureResource GetDocumentStructureResource();
        IXpsOMDocumentSequence GetOwner();
        IXpsOMPageReferenceCollection GetPageReferences();
        IXpsOMPrintTicketResource GetPrintTicketResource();
        IXpsOMSignatureBlockResourceCollection GetSignatureBlockResources();
        void SetDocumentStructureResource([In] IXpsOMDocumentStructureResource documentStructureResource);
        void SetPrintTicketResource([In] IXpsOMPrintTicketResource printTicketResource);
    }
}
