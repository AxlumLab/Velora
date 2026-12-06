// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Implements Avalon BrowserInteropHelper class, which helps
//              interop with the browser. Deprecated as XBAP is not supported.
//

namespace System.Windows.Interop;

public static class BrowserInteropHelper
{
    public static object ClientSite => null;

    public static dynamic HostScript => null;

    public static bool IsBrowserHosted => false;

    public static Uri Source => null;
}