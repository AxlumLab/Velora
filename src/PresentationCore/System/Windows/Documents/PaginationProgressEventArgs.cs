// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: PaginationProgress event.
//
//

namespace System.Windows.Documents;

public delegate void PaginationProgressEventHandler(object sender, PaginationProgressEventArgs e);

public class PaginationProgressEventArgs : EventArgs
{
    public PaginationProgressEventArgs(int start, int count)
    {
        Start = start;
        Count = count;
    }

    public int Start { get; }

    public int Count { get; }
}