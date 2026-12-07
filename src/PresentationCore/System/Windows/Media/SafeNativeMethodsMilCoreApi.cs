// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.



//
//  ABOUT THIS FILE:
//   -- This file contains native methods which are deemed SAFE for partial trust callers
//   -- These methods DO have the SuppressUnmanagedCodeSecurity attribute which means 
//       stalk walks for unmanaged 
//      code will stop with the immediate caler. 
//   -- Put methods in here which are needed in partial trust scenarios
//   -- If you have questions about how to use this file, email avsee

namespace MS.Win32.PresentationCore;

internal static partial class SafeNativeMethods
{
    internal static int MilCompositionEngine_InitializePartitionManager(int nPriority)
    {
        return SafeNativeMethodsPrivate.MilCompositionEngine_InitializePartitionManager(nPriority);
    }

    internal static int MilCompositionEngine_DeinitializePartitionManager()
    {
        return SafeNativeMethodsPrivate.MilCompositionEngine_DeinitializePartitionManager();
    }

    internal static long GetNextPerfElementId()
    {
        return SafeNativeMethodsPrivate.GetNextPerfElementId();
    }

    private static class SafeNativeMethodsPrivate
    {
#if WPF_XPLAT
        internal static int MilCompositionEngine_InitializePartitionManager(int nPriority)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!MilCompositionEngine_InitializePartitionManager");
            return default;
        }
#else
        [DllImport(DllImport.MilCore)]
        internal static extern int MilCompositionEngine_InitializePartitionManager(int nPriority);
#endif

#if WPF_XPLAT
        internal static int MilCompositionEngine_DeinitializePartitionManager()
        {
            VeloraWin32Trace.LogUnimplemented("milcore!MilCompositionEngine_DeinitializePartitionManager");
            return default;
        }
#else
        [DllImport(DllImport.MilCore)]
        internal static extern int MilCompositionEngine_DeinitializePartitionManager();
#endif

#if WPF_XPLAT
        internal static long GetNextPerfElementId()
        {
            VeloraWin32Trace.LogUnimplemented("milcore!GetNextPerfElementId");
            return default;
        }
#else
        [DllImport(DllImport.MilCore)]
        internal static extern long GetNextPerfElementId();
#endif
    }
}