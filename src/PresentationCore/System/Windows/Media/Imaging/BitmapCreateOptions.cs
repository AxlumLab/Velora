// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

namespace System.Windows.Media.Imaging;

[Flags]
public enum BitmapCreateOptions
{
    None = 0,

    PreservePixelFormat = 1,

    DelayCreation = 2,

    IgnoreColorProfile = 4,

    IgnoreImageCache = 8
}