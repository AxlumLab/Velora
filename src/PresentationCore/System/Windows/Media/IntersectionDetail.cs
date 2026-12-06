// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: This file contains the intersection details for hit testing.
//
//

namespace System.Windows.Media;

public enum IntersectionDetail
{
    NotCalculated = 0,

    Empty = 1,

    FullyInside = 2,

    FullyContains = 3,

    Intersects = 4
}