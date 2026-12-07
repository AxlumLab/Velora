// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace MS.Win32.Compile;

//
// Keep unsafe native methods used by Compiler related classes.
// It can be shared by PresentationBuildTasks and PresentationFramework
//
internal static class UnsafeNativeMethods
{
#if WPF_XPLAT
#if !PBTCOMPILER
    public static int SHGetFolderPath(IntPtr hwndOwner, int nFolder, IntPtr hToken, int dwFlags, StringBuilder lpszPath)
    {
        VeloraWin32Trace.LogUnimplemented("SHGetFolderPath");
        return 0;
    }
#endif

    internal static int FindMimeFromData(
        IBindCtx pBC,
        string wszUrl,
        IntPtr Buffer,
        int cbSize,
        string wzMimeProposed,
        int dwMimeFlags,
        out string wzMimeOut,
        int dwReserved)
    {
        VeloraWin32Trace.LogUnimplemented("FindMimeFromData");
        wzMimeOut = null;
        return 0;
    }
#else
#if !PBTCOMPILER
    [DllImport(ExternDll.Shfolder, CharSet = CharSet.Auto, BestFitMapping = false)]
    public static extern int SHGetFolderPath(IntPtr hwndOwner, int nFolder, IntPtr hToken, int dwFlags, StringBuilder lpszPath);
#endif

    [DllImport("urlmon.dll", CharSet = CharSet.Unicode)]
    internal static extern int FindMimeFromData(
                    IBindCtx pBC,                   // bind context - can be NULL
                    string wszUrl,                  // url - can be null
                    IntPtr Buffer,                  // buffer with data to sniff -
                                                    // can be null (pwzUrl must be valid)
                    int cbSize,                     // size of buffer
                    string wzMimeProposed,          // proposed mime if - can be null
                    int dwMimeFlags,                // will be determined
                    out string wzMimeOut,           // the suggested mime
                    int dwReserved);
#endif
}