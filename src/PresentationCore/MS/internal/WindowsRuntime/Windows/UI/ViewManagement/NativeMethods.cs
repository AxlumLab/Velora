// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using MS.Win32;

namespace MS.Internal.WindowsRuntime
{
    namespace Windows.UI.ViewManagement
    {
        internal static class NativeMethods
        {
#if WPF_XPLAT
            internal static int WindowsCreateString(string sourceString, int length, out IntPtr hstring)
            {
                VeloraWin32Trace.LogUnimplemented("apisetwinrtstring!WindowsCreateString");
                hstring = default;
                return default;
            }
#else
            [DllImport(DllImport.ApiSetWinRTString, CallingConvention = CallingConvention.StdCall)]
            internal static extern unsafe int WindowsCreateString([MarshalAs(UnmanagedType.LPWStr)] string sourceString,
                                                  int length,
                                                  out IntPtr hstring);
#endif

#if WPF_XPLAT
            internal static int WindowsDeleteString(IntPtr hstring)
            {
                VeloraWin32Trace.LogUnimplemented("apisetwinrtstring!WindowsDeleteString");
                return default;
            }
#else
            [DllImport(DllImport.ApiSetWinRTString, CallingConvention = CallingConvention.StdCall)]
            internal static extern int WindowsDeleteString(IntPtr hstring);
#endif

#if WPF_XPLAT
            internal static int RoGetActivationFactory(IntPtr runtimeClassId, ref Guid iid, out object factory)
            {
                VeloraWin32Trace.LogUnimplemented("apisetwinrt!RoGetActivationFactory");
                factory = default;
                return default;
            }
#else
            [DllImport(DllImport.ApiSetWinRT, CallingConvention = CallingConvention.StdCall)]
            internal static extern unsafe int RoGetActivationFactory(IntPtr runtimeClassId, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out object factory);
#endif

#if WPF_XPLAT
            internal static int RoActivateInstance(IntPtr runtimeClassId, out object instance)
            {
                VeloraWin32Trace.LogUnimplemented("apisetwinrt!RoActivateInstance");
                instance = default;
                return default;
            }
#else
            [DllImport(DllImport.ApiSetWinRT, CallingConvention = CallingConvention.StdCall)]
            internal static extern unsafe int RoActivateInstance(IntPtr runtimeClassId, [MarshalAs(UnmanagedType.Interface)] out object instance);
#endif

            internal const int E_NOINTERFACE = unchecked((int)0x80004002);

            internal const int REGDB_E_CLASSNOTREG = unchecked((int)0x80040154);
        }
    }
}