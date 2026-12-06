// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: This file contains the implementation of BitmapEffectState.
//              This is the base class for holding the bitmap effect state.
//
//

namespace System.Windows.Media.Effects;

internal class BitmapEffectState
{
    public BitmapEffect BitmapEffect { get; set; }

    public BitmapEffectInput BitmapEffectInput { get; set; }
}