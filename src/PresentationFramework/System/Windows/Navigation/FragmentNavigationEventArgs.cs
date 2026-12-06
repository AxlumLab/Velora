// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Navigation;

public class FragmentNavigationEventArgs : EventArgs
{
    internal FragmentNavigationEventArgs(string fragment, object Navigator)
    {
        Fragment = fragment;
        this.Navigator = Navigator;
    }


    public string Fragment { get; }

    public bool Handled { get; set; }

    public object Navigator { get; }
}