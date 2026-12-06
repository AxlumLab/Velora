// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.ComponentModel;

[Flags]
public enum PropertyFilterOptions
{
    None = 0x00,

    Invalid = 0x01,

    SetValues = 0x02,

    UnsetValues = 0x04,

    Valid = 0x08,

    All = 0x0F
}