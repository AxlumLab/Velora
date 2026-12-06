// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Enum for UndoManager.Close method.
//

namespace MS.Internal.Documents;

internal enum UndoCloseAction
{
    Commit,

    Rollback,

    Discard
}