// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;
using MS.Win32;
using WinRT.Interop;

namespace WinRT;

internal static class Context
{
#if WPF_XPLAT
    private static int CoGetObjectContext(ref Guid riid, out IntPtr ppv)
    {
        VeloraWin32Trace.LogUnimplemented("api-ms-win-core-com-l1-1-0!CoGetObjectContext");
        ppv = default;
        return default;
    }
#else
    [DllImport("api-ms-win-core-com-l1-1-0.dll")]
    private static extern int CoGetObjectContext(ref Guid riid, out IntPtr ppv);
#endif

    public static IntPtr GetContextCallback()
    {
        var riid = typeof(IContextCallback).GUID;
        Marshal.ThrowExceptionForHR(CoGetObjectContext(ref riid, out var contextCallbackPtr));
        return contextCallbackPtr;
    }
}