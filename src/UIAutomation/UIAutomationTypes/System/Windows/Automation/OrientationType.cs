// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Orientation types


using System.Runtime.InteropServices;

namespace System.Windows.Automation;

[ComVisible(true)]
[Guid("5F8A77B4-E685-48c1-94D0-8BB6AFA43DF9")]
#if INTERNAL_COMPILE
internal enum OrientationType
#else
public enum OrientationType
#endif
{
    None,
    Horizontal,
    Vertical
}