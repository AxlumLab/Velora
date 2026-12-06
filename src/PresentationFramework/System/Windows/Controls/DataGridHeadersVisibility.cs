// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls;

[Flags]
public enum DataGridHeadersVisibility
{
    All = Row | Column,

    Column = 0x01,

    Row = 0x02,

    None = 0x00
}