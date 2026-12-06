// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

namespace System.Windows.Media.Imaging;

public class DownloadProgressEventArgs : EventArgs
{
    // Internal constructor
    internal DownloadProgressEventArgs(int percentComplete)
    {
        Progress = percentComplete;
    }

    public int Progress { get; }
}