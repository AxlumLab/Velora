// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows.Input;

[TypeConverter(typeof(ModifierKeysConverter))]
[ValueSerializer(typeof(ModifierKeysValueSerializer))]
[Flags]
public enum ModifierKeys
{
    None = 0,

    Alt = 1,

    Control = 2,

    Shift = 4,

    Windows = 8
}