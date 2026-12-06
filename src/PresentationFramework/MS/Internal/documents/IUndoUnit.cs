// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: 
//
//              See spec at Undo spec.htm 
//

namespace MS.Internal.Documents;

internal interface IUndoUnit
{
    void Do();

    bool Merge(IUndoUnit unit);
}