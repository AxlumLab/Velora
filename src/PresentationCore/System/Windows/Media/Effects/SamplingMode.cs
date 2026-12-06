// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//  Microsoft Windows Presentation Foundation
//

namespace System.Windows.Media.Effects;

public enum SamplingMode
{
    // These values need to match how they're interpeted on the native
    // side.

    NearestNeighbor = 0x0,

    Bilinear = 0x1,

    Auto = 0x2
}