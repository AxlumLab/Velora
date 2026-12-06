// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Async content loaded state flags

using System.Runtime.InteropServices;

namespace System.Windows.Automation;

[ComVisible(true)]
[Guid("d8e55844-7043-4edc-979d-593cc6b4775e")]
#if INTERNAL_COMPILE
internal enum AsyncContentLoadedState
#else
public enum AsyncContentLoadedState
#endif
{
    Beginning,
    Progress,
    Completed
}