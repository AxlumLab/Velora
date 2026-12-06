// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Threading;

namespace System.Windows.Interop;

public interface IProgressPage
{
    Uri DeploymentPath { get; set; }

    DispatcherOperationCallback StopCallback { get; set; }

    DispatcherOperationCallback RefreshCallback { get; set; }


    string ApplicationName { get; set; }

    string PublisherName { get; set; }

    void UpdateProgress(long bytesDownloaded, long bytesTotal);
}