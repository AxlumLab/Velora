// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Delegate used to synchronize access to multi-threaded collections.
//
// See spec at Cross-thread Collections.docx
//

using System.Collections;

namespace System.Windows.Data;

public delegate void CollectionSynchronizationCallback(
    IEnumerable collection,
    object context,
    Action accessMethod,
    bool writeAccess
);