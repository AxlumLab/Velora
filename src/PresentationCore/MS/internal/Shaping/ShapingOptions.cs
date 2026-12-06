// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: ShapingOptions enum
//
//

namespace MS.Internal.Shaping;

[Flags]
internal enum ShapingOptions
{
    None = 0,

    DisplayControlCode = 0x00000001,

    InhibitLigature = 0x00000002
}