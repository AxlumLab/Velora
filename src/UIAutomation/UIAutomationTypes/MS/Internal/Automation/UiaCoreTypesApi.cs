// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Imports from unmanaged UiaCore DLL


using System;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Threading;

namespace MS.Internal.Automation;

internal static class UiaCoreTypesApi
{
    internal enum AutomationIdType
    {
        Property,
        Pattern,
        Event,
        ControlType,
        TextAttribute
    }

    internal const int UIA_E_ELEMENTNOTENABLED = unchecked((int)0x80040200);
    internal const int UIA_E_ELEMENTNOTAVAILABLE = unchecked((int)0x80040201);
    internal const int UIA_E_NOCLICKABLEPOINT = unchecked((int)0x80040202);
    internal const int UIA_E_PROXYASSEMBLYNOTLOADED = unchecked((int)0x80040203);


    //
    // Support methods...
    //

#if WPF_XPLAT
    private static readonly object s_notSupportedValue = new();
    private static readonly object s_mixedAttributeValue = new();
    private static readonly ConcurrentDictionary<Guid, int> s_xplatIds = new();
    private static int s_nextVeloraId = 100000;
#endif

    internal static int UiaLookupId(AutomationIdType type, ref Guid guid)
    {
#if WPF_XPLAT
        return s_xplatIds.GetOrAdd(guid, _ => Interlocked.Increment(ref s_nextVeloraId));
#else
        return RawUiaLookupId( type, ref guid );
#endif
    }

    internal static object UiaGetReservedNotSupportedValue()
    {
#if WPF_XPLAT
        return s_notSupportedValue;
#else
        object notSupportedValue;
        CheckError(RawUiaGetReservedNotSupportedValue(out notSupportedValue));
        return notSupportedValue;
#endif
    }

    internal static object UiaGetReservedMixedAttributeValue()
    {
#if WPF_XPLAT
        return s_mixedAttributeValue;
#else
        object mixedAttributeValue;
        CheckError(RawUiaGetReservedMixedAttributeValue(out mixedAttributeValue));
        return mixedAttributeValue;
#endif
    }

    internal static bool SupportsWin7Identifiers()
    {
#if WPF_XPLAT
        return true;
#else
        IntPtr automationCoreHandle =
 LoadLibraryHelper.SecureLoadLibraryEx(DllImport.UIAutomationCore, IntPtr.Zero, UnsafeNativeMethods.LoadLibraryFlags.LOAD_LIBRARY_SEARCH_SYSTEM32);
        if (automationCoreHandle != IntPtr.Zero)
        {
            IntPtr entryPoint =
 UnsafeNativeMethods.GetProcAddressNoThrow(new HandleRef(null, automationCoreHandle), StartListeningExportName);
            if (entryPoint != IntPtr.Zero)
            {
                return true;
            }
        }
        return false;
#endif
    }


    private static void CheckError(int hr)
    {
        if (hr >= 0) return;

        Marshal.ThrowExceptionForHR(hr, -1);
    }

#if !WPF_XPLAT
    [DllImport(DllImport.UIAutomationCore, EntryPoint = "UiaLookupId", CharSet = CharSet.Unicode)]
    private static extern int RawUiaLookupId(AutomationIdType type, ref Guid guid);

    [DllImport(DllImport.UIAutomationCore, EntryPoint = "UiaGetReservedNotSupportedValue", CharSet = CharSet.Unicode)]
    private static extern int RawUiaGetReservedNotSupportedValue([MarshalAs(UnmanagedType.IUnknown)] out object notSupportedValue);

    [DllImport(DllImport.UIAutomationCore, EntryPoint = "UiaGetReservedMixedAttributeValue", CharSet = CharSet.Unicode)]
    private static extern int RawUiaGetReservedMixedAttributeValue([MarshalAs(UnmanagedType.IUnknown)] out object mixedAttributeValue);
#endif


    private const string StartListeningExportName = "SynchronizedInputPattern_StartListening";
}