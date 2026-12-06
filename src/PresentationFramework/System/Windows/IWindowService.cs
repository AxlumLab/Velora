// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Defines the basic window interface for desktop and browser cases
//
//

namespace System.Windows;

internal interface IWindowService
{
    string Title { get; set; }

    double Height { get; set; }

    double Width { get; set; }

    bool UserResized { get; }
}