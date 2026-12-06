// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//          Enum describing the NavigationMode - {New, Back, Forward, Refresh} where New means a new navigation,
//          Forward, Back, and Refresh mean the navigation was initiated from the GoForward, GoBack, or
//          Refresh method (or corresponding UI button).
//

namespace System.Windows.Navigation;

public enum NavigationMode : byte
{
    New,
    Back,
    Forward,
    Refresh
}