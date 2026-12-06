// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Identifies the edge of an object where a TextPointer is located
//

namespace System.Windows.Documents;

[Flags]
internal enum ElementEdge : byte
{
    BeforeStart = 1,
    AfterStart = 2,
    BeforeEnd = 4,
    AfterEnd = 8
}