// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Content formatter associated with FlowDocument.
//

using System.Windows.Documents;

// ITextPointer

namespace MS.Internal.Documents;

internal interface IFlowDocumentFormatter
{
    bool IsLayoutDataValid { get; }
    void OnContentInvalidated(bool affectsLayout);

    void OnContentInvalidated(bool affectsLayout, ITextPointer start, ITextPointer end);

    void Suspend();
}