// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: TreeScope flags for listening to events

namespace System.Windows.Automation;

[Flags]
#if INTERNAL_COMPILE
internal enum TreeScope
#else
public enum TreeScope
#endif
{
    Element = 0x1,
    Children = 0x2,
    Descendants = 0x4,
    Parent = 0x8,
    Ancestors = 0x10,
    Subtree = Element | Children | Descendants
}