// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows;

public delegate void AutoResizedEventHandler(object sender, AutoResizedEventArgs e);

public class AutoResizedEventArgs : EventArgs
{
    public AutoResizedEventArgs(Size size)
    {
        Size = size;
    }

    public Size Size { get; }
}