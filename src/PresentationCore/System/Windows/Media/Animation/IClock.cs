// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//                                             

namespace System.Windows.Media.Animation;

internal interface IClock
{
    TimeSpan CurrentTime { get; }
}