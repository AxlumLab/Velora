// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Documents;

namespace MS.Internal.Documents;

internal interface IIndexedChild<TParent>
    where TParent : TextElement
{
    int Index { get; set; }

    void OnEnterParentTree();
    void OnExitParentTree();

    void OnAfterExitParentTree(TParent parent);
}