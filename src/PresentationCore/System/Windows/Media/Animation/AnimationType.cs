// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Media.Animation;

internal enum AnimationType : byte
{
    Automatic = 0,

    From,

    To,

    By,

    FromTo,

    FromBy
}