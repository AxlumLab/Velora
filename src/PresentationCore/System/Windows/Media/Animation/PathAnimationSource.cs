// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


namespace System.Windows.Media.Animation;

// IMPORTANT: If you change public Enums, TimeEnumHelper.cs must be updated
//  to reflect the maximum enumerated values for the public enums.

public enum PathAnimationSource : byte
{
    X = 0,

    Y = 1,

    Angle = 2
}