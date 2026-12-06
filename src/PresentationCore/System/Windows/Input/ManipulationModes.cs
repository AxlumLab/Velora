// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

namespace System.Windows.Input;

[Flags]
public enum ManipulationModes
{
    None = 0x0000,

    TranslateX = 0x0001,

    TranslateY = 0x0002,

    Translate = TranslateX | TranslateY,

    Rotate = 0x0004,

    Scale = 0x0008,

    All = Translate | Rotate | Scale
}