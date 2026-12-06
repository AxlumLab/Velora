// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: PagesChanged event.
//
//

namespace System.Windows.Documents;

public delegate void PagesChangedEventHandler(object sender, PagesChangedEventArgs e);

public class PagesChangedEventArgs : EventArgs
{
    public PagesChangedEventArgs(int start, int count)
    {
        Start = start;
        Count = count;
    }

    public int Start { get; }

    public int Count { get; }
}