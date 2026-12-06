// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

[Flags]
public enum KeyStates : byte
{
    None = 0,

    Down = 1,

    Toggled = 2
}