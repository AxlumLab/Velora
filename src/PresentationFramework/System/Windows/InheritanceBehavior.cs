// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
*  Modes used for inheritance property lookup as well as resource lookup.
*
*
\***************************************************************************/

namespace System.Windows;

public enum InheritanceBehavior
{
    Default = 0,

    SkipToAppNow = 1,

    SkipToAppNext = 2,

    SkipToThemeNow = 3,

    SkipToThemeNext = 4,

    SkipAllNow = 5,

    SkipAllNext = 6
}