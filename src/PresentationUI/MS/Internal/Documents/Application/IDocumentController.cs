// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Defines the interface for participating in the document lifecycle.

namespace MS.Internal.Documents.Application
{
    internal interface IDocumentController : IChainOfResponsibiltyNode<Document>
{
    bool EnableEdit(Document document);

    bool Open(Document document);

    bool Rebind(Document document);

    bool SaveAsPreperation(Document document);

    bool SaveCommit(Document document);

    bool SavePreperation(Document document);
}
}
