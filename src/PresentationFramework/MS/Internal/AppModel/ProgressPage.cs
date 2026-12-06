// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//  Description:
//      Deployment progress page. This is primarily a proxy to the native progress page, which supersedes
//      the managed one from up to v3.5. See Host\DLL\ProgressPage.hxx for details.
//

using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Threading;
// Disambiguate MS.Internal.HRESULT...
using HR = MS.Internal.Interop.HRESULT;

namespace MS.Internal.AppModel;

[ComImport]
[Guid("1f681651-1024-4798-af36-119bbe5e5665")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface INativeProgressPage
{
    [PreserveSig]
    HR Show();

    [PreserveSig]
    HR Hide();

    [PreserveSig]
    HR ShowProgressMessage(string message);

    [PreserveSig]
    HR SetApplicationName(string appName);

    [PreserveSig]
    HR SetPublisherName(string publisherName);

    [PreserveSig]
    HR OnDownloadProgress(ulong bytesDownloaded, ulong bytesTotal);
}

internal interface IProgressPage2 : IProgressPage
{
    void ShowProgressMessage(string message);
}

internal class NativeProgressPageProxy : IProgressPage2
{
    private readonly INativeProgressPage _npp;

    internal NativeProgressPageProxy(INativeProgressPage npp)
    {
        _npp = npp;
    }

    public void ShowProgressMessage(string message)
    {
        // Ignore the error code.  This page is transient and it's not the end of the world if this doesn't show up.
        var hr = _npp.ShowProgressMessage(message);
    }

    public Uri DeploymentPath
    {
        get => throw new NotImplementedException();
        set { }
    }

    public DispatcherOperationCallback StopCallback
    {
        get => throw new NotImplementedException();
        set { }
    }

    public DispatcherOperationCallback RefreshCallback
    {
        get => null;
        set { }
    }

    public string ApplicationName
    {
        get => throw new NotImplementedException();

        set
        {
            // Ignore the error code.  This page is transient and it's not the end of the world if this doesn't show up.
            var hr = _npp.SetApplicationName(value);
        }
    }

    public string PublisherName
    {
        get => throw new NotImplementedException();

        set
        {
            // Ignore the error code.  This page is transient and it's not the end of the world if this doesn't show up.
            var hr = _npp.SetPublisherName(value);
        }
    }

    public void UpdateProgress(long bytesDownloaded, long bytesTotal)
    {
        // Ignore the error code.  This page is transient and it's not the end of the world if this doesn't show up.
        var hr = _npp.OnDownloadProgress((ulong)bytesDownloaded, (ulong)bytesTotal);
    }
}