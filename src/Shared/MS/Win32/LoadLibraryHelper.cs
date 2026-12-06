// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Runtime.InteropServices;

// Description: Helper class for calling LoadLibrary using SEARCH_SYSTEM32 when possible

namespace MS.Win32;

internal static class LoadLibraryHelper
{
    private static bool IsKnowledgeBase2533623OrGreater()
    {
        const string AddDllDirectoryName = nameof(AddDllDirectoryName);

        var isKnowledgeBase2533623OrGreater = false;

        // We don't throw if one of these Win32 calls fail - we play it safe 
        // and return false
        var hModule = IntPtr.Zero;
        if (UnsafeNativeMethods.GetModuleHandleEx(
                UnsafeNativeMethods.GetModuleHandleFlags.None,
                ExternDll.Kernel32,
                out hModule) &&
            hModule != IntPtr.Zero)
            try
            {
                isKnowledgeBase2533623OrGreater =
                    UnsafeNativeMethods.GetProcAddressNoThrow(new HandleRef(null, hModule), AddDllDirectoryName) !=
                    IntPtr.Zero;
            }
            finally
            {
                UnsafeNativeMethods.FreeLibrary(hModule);
            }

        return isKnowledgeBase2533623OrGreater;
    }

    internal static IntPtr SecureLoadLibraryEx(string lpFileName, IntPtr hFile,
        UnsafeNativeMethods.LoadLibraryFlags dwFlags)
    {
        if (!IsKnowledgeBase2533623OrGreater())
            // Edit out the unsupported flags
            if ((dwFlags &
                 UnsafeNativeMethods.LoadLibraryFlags.LOAD_LIBRARY_SEARCH_APPLICATION_DIR &
                 UnsafeNativeMethods.LoadLibraryFlags.LOAD_LIBRARY_SEARCH_DEFAULT_DIRS &
                 UnsafeNativeMethods.LoadLibraryFlags.LOAD_LIBRARY_SEARCH_DLL_LOAD_DIR &
                 UnsafeNativeMethods.LoadLibraryFlags.LOAD_LIBRARY_SEARCH_SYSTEM32 &
                 UnsafeNativeMethods.LoadLibraryFlags.LOAD_LIBRARY_SEARCH_USER_DIRS) !=
                UnsafeNativeMethods.LoadLibraryFlags.None)
                dwFlags &= ~(
                    UnsafeNativeMethods.LoadLibraryFlags.LOAD_LIBRARY_SEARCH_APPLICATION_DIR |
                    UnsafeNativeMethods.LoadLibraryFlags.LOAD_LIBRARY_SEARCH_DEFAULT_DIRS |
                    UnsafeNativeMethods.LoadLibraryFlags.LOAD_LIBRARY_SEARCH_DLL_LOAD_DIR |
                    UnsafeNativeMethods.LoadLibraryFlags.LOAD_LIBRARY_SEARCH_SYSTEM32 |
                    UnsafeNativeMethods.LoadLibraryFlags.LOAD_LIBRARY_SEARCH_USER_DIRS);

#pragma warning disable CS0618 // Type or member is obsolete
        return UnsafeNativeMethods.LoadLibraryEx(lpFileName, hFile, dwFlags);
#pragma warning restore CS0618 // Type or member is obsolete
    }
}