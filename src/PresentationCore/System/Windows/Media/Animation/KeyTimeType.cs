// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


namespace System.Windows.Media.Animation;

public enum KeyTimeType : byte
{
    Uniform = 0,

    Percent,

    TimeSpan,

    Paced
}