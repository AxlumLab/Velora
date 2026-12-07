// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//#define OLD_ISF

using System.Windows.Interop;
using MS.Internal;

namespace MS.Win32.Penimc;

internal static class UnsafeNativeMethods
{
    // The flags in this region are all in support of COM hardening to add resilience
    // to (OSGVSO:10779198).
    // They are special arguments to COM calls that allow us to re-purpose them for
    // functions relating to this hardening.

    private const uint ReleaseManagerExt = 0xFFFFDEAD;

    private const int ReleaseTabletExt = -1;

    private const int GetWispTabletKey = -2;

    private const int GetWispManagerKey = -3;

    private const int LockTabletExt = -4;

    private const int GetWispContextKey = -1;


    [ThreadStatic] private static uint? _wispManagerKey;

    [ThreadStatic] private static bool _wispManagerLocked;

    [ThreadStatic] private static IPimcManager3 _pimcManagerThreadStatic;

    [ThreadStatic] private static IntPtr _pimcActCtxCookie;


#if WPF_XPLAT
    internal static IntPtr RegisterDllForSxSCOM()
    {
        VeloraWin32Trace.LogUnimplemented("penimc!RegisterDllForSxSCOM");
        return default;
    }
#else
    [DllImport(ExternDll.Penimc, CharSet = CharSet.Auto)]
    internal static extern IntPtr RegisterDllForSxSCOM();
#endif

#if WPF_XPLAT
    internal static void SetDisablePenImcBoundsCheckProtection(bool value)
    {
        VeloraWin32Trace.LogUnimplemented("penimc!SetDisablePenImcBoundsCheckProtection");
    }
#else
    [DllImport(ExternDll.Penimc, CharSet = CharSet.Auto)]
    internal static extern void SetDisablePenImcBoundsCheckProtection([MarshalAs(UnmanagedType.Bool)] bool value);
#endif


    internal static void EnsurePenImcClassesActivated()
    {
        if (_pimcActCtxCookie == IntPtr.Zero)
        {
            // Register PenIMC for SxS COM for the lifetime of the thread.
            //
            // RegisterDllForSxSCOM returns a non-zero ActivationContextCookie if SxS registration
            // succeeds, or IntPtr.Zero if SxS registration fails.
            if ((_pimcActCtxCookie = RegisterDllForSxSCOM()) == IntPtr.Zero)
                throw new InvalidOperationException(SR.Format(SR.PenImcSxSRegistrationFailed, ExternDll.Penimc));

            // Pass security mitigation switch to native PenImc code.
            SetDisablePenImcBoundsCheckProtection(CoreAppContextSwitches.DisablePenImcBoundsCheckProtection);
        }
    }

    internal static void DeactivatePenImcClasses()
    {
        if (_pimcActCtxCookie != IntPtr.Zero)
            if (DeactivateActCtx(0, _pimcActCtxCookie))
                _pimcActCtxCookie = IntPtr.Zero;
    }

    internal static IPimcManager3 PimcManager
    {
        get
        {
            _pimcManagerThreadStatic ??= CreatePimcManager();

            return _pimcManagerThreadStatic;
        }
    }

    private static IPimcManager3 CreatePimcManager()
    {
        // Instantiating PimcManager using "new PimcManager()" results
        // in calling CoCreateInstanceForApp from an immersive process
        // (like designer). Such a call would fail because PimcManager is not
        // in the allowlist for that call. Hence we call CoCreateInstance directly.
        // Note: Normally WPF is not supported for immersive processes
        // but designer is an exception.
        var clsid = Guid.Parse(PimcConstants.PimcManager3CLSID);
        var iid = Guid.Parse(PimcConstants.IPimcManager3IID);
        var pimcManagerObj = CoCreateInstance(ref clsid,
            null,
            0x1, /*CLSCTX_INPROC_SERVER*/
            ref iid);
        return (IPimcManager3)pimcManagerObj;
    }


    internal static void CheckedLockWispObjectFromGit(uint gitKey)
    {
        if (OSVersionHelper.IsOsWindows8OrGreater)
            if (!LockWispObjectFromGit(gitKey))
                throw new InvalidOperationException();
    }

    internal static void CheckedUnlockWispObjectFromGit(uint gitKey)
    {
        if (OSVersionHelper.IsOsWindows8OrGreater)
            if (!UnlockWispObjectFromGit(gitKey))
                throw new InvalidOperationException();
    }


    private static void ReleaseManagerExternalLockImpl(IPimcManager3 manager)
    {
        manager.GetTablet(ReleaseManagerExt, out var unused);
    }

    internal static void ReleaseManagerExternalLock()
    {
        if (_pimcManagerThreadStatic != null) ReleaseManagerExternalLockImpl(_pimcManagerThreadStatic);
    }

    internal static void SetWispManagerKey(IPimcTablet3 tablet)
    {
        var latestKey = QueryWispKeyFromTablet(GetWispManagerKey, tablet);

        // Assert here to ensure that every call through to this specific manager has the same
        // key.  This should be guaranteed since these calls are always done on the thread the tablet
        // is created on and all tablets created on a particular thread should be through the same
        // manager.
        Invariant.Assert(!_wispManagerKey.HasValue || _wispManagerKey.Value == latestKey);

        _wispManagerKey = latestKey;
    }

    internal static void LockWispManager()
    {
        if (!_wispManagerLocked && _wispManagerKey.HasValue)
        {
            CheckedLockWispObjectFromGit(_wispManagerKey.Value);
            _wispManagerLocked = true;
        }
    }

    internal static void UnlockWispManager()
    {
        if (_wispManagerLocked && _wispManagerKey.HasValue)
        {
            CheckedUnlockWispObjectFromGit(_wispManagerKey.Value);
            _wispManagerLocked = false;
        }
    }


    internal static void AcquireTabletExternalLock(IPimcTablet3 tablet)
    {
        // Call through with special param to release the external lock on the tablet.
        tablet.GetCursorButtonCount(LockTabletExt, out var unused);
    }

    internal static void ReleaseTabletExternalLock(IPimcTablet3 tablet)
    {
        // Call through with special param to release the external lock on the tablet.
        tablet.GetCursorButtonCount(ReleaseTabletExt, out var unused);
    }

    private static uint QueryWispKeyFromTablet(int keyType, IPimcTablet3 tablet)
    {
        tablet.GetCursorButtonCount(keyType, out var key);

        if (key == 0) throw new InvalidOperationException();

        return (uint)key;
    }

    internal static uint QueryWispTabletKey(IPimcTablet3 tablet)
    {
        return QueryWispKeyFromTablet(GetWispTabletKey, tablet);
    }


    internal static uint QueryWispContextKey(IPimcContext3 context)
    {
        var unused = Guid.Empty;

        context.GetPacketPropertyInfo(GetWispContextKey, out unused, out var key, out var unused2, out var unused3,
            out var unused4);

        if (key == 0) throw new InvalidOperationException();

        return (uint)key;
    }


#if OLD_ISF
#if WPF_XPLAT
    internal static int IsfCompressPropertyData(byte [] pbInput, uint cbInput, ref byte pnAlgoByte, ref uint pcbOutput, byte [] pbOutput)
    {
        MS.Win32.VeloraWin32Trace.LogUnimplemented("penimc!IsfCompressPropertyData");
        return default;
    }
#else
    [DllImport(ExternDll.Penimc, CharSet = CharSet.Auto)]
    internal static extern int IsfCompressPropertyData(
            [In] byte [] pbInput,
            uint cbInput,
            ref byte pnAlgoByte,
            ref uint pcbOutput,
            [In, Out] byte [] pbOutput
        );
#endif

#if WPF_XPLAT
    internal static int IsfDecompressPropertyData(byte [] pbCompressed, uint cbCompressed, ref uint pcbOutput, byte [] pbOutput, ref byte pnAlgoByte)
    {
        MS.Win32.VeloraWin32Trace.LogUnimplemented("penimc!IsfDecompressPropertyData");
        return default;
    }
#else
    [DllImport(ExternDll.Penimc, CharSet = CharSet.Auto)]
    internal static extern int IsfDecompressPropertyData(
            [In] byte [] pbCompressed,
            uint cbCompressed,
            ref uint pcbOutput,
            [In, Out] byte [] pbOutput,
            ref byte pnAlgoByte
        );
#endif

#if WPF_XPLAT
    internal static int IsfCompressPacketData(CompressorSafeHandle hCompress, int [] pbInput, uint cInCount, ref byte pnAlgoByte, ref uint pcbOutput, byte [] pbOutput)
    {
        MS.Win32.VeloraWin32Trace.LogUnimplemented("penimc!IsfCompressPacketData");
        return default;
    }
#else
    [DllImport(ExternDll.Penimc, CharSet = CharSet.Auto)]
    internal static extern int IsfCompressPacketData(
            CompressorSafeHandle hCompress,
            [In] int [] pbInput,
            [In] uint cInCount,
            ref byte pnAlgoByte,
            ref uint pcbOutput,
            [In, Out] byte [] pbOutput
        );
#endif

#if WPF_XPLAT
    internal static int IsfDecompressPacketData(CompressorSafeHandle hCompress, byte [] pbCompressed, ref uint pcbCompressed, uint cInCount, int [] pbOutput, ref byte pnAlgoData)
    {
        MS.Win32.VeloraWin32Trace.LogUnimplemented("penimc!IsfDecompressPacketData");
        return default;
    }
#else
    [DllImport(ExternDll.Penimc, CharSet = CharSet.Auto)]
    internal static extern int IsfDecompressPacketData(
            CompressorSafeHandle hCompress,
            [In] byte [] pbCompressed,
            ref uint pcbCompressed,
            uint cInCount,
            [In, Out] int [] pbOutput,
            ref byte pnAlgoData
        );
#endif

#if WPF_XPLAT
    internal static CompressorSafeHandle IsfLoadCompressor(byte [] pbInput, ref uint pcbInput)
    {
        MS.Win32.VeloraWin32Trace.LogUnimplemented("penimc!IsfLoadCompressor");
        return default;
    }
#else
    [DllImport(ExternDll.Penimc, CharSet = CharSet.Auto)]
    internal static extern CompressorSafeHandle IsfLoadCompressor(
            [In] byte [] pbInput,
            ref uint pcbInput
        );
#endif

#if WPF_XPLAT
    internal static void IsfReleaseCompressor(IntPtr hCompress)
    {
        MS.Win32.VeloraWin32Trace.LogUnimplemented("penimc!IsfReleaseCompressor");
    }
#else
    [DllImport(ExternDll.Penimc, CharSet = CharSet.Auto)]
    internal static extern void IsfReleaseCompressor(
            IntPtr hCompress
        );
#endif
#endif

#if WPF_XPLAT
    internal static bool GetPenEvent(IntPtr commHandle, IntPtr handleReset, out int evt, out int stylusPointerId,
        out int cPackets, out int cbPacket, out IntPtr pPackets)
    {
        VeloraWin32Trace.LogUnimplemented("penimc!GetPenEvent");
        evt = default;
        stylusPointerId = default;
        cPackets = default;
        cbPacket = default;
        pPackets = default;
        return default;
    }
#else
    [DllImport(ExternDll.Penimc, CharSet = CharSet.Auto)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetPenEvent(
        IntPtr      commHandle,
        IntPtr      handleReset,
        out int     evt,
        out int     stylusPointerId,
        out int     cPackets,
        out int     cbPacket,
        out IntPtr  pPackets);
#endif

#if WPF_XPLAT
    internal static bool GetPenEventMultiple(int cCommHandles, IntPtr[] commHandles, IntPtr handleReset,
        out int iHandle, out int evt, out int stylusPointerId, out int cPackets, out int cbPacket, out IntPtr pPackets)
    {
        VeloraWin32Trace.LogUnimplemented("penimc!GetPenEventMultiple");
        iHandle = default;
        evt = default;
        stylusPointerId = default;
        cPackets = default;
        cbPacket = default;
        pPackets = default;
        return default;
    }
#else
    [DllImport(ExternDll.Penimc, CharSet = CharSet.Auto)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetPenEventMultiple(
        int         cCommHandles,
        IntPtr[]    commHandles,
        IntPtr      handleReset,
        out int     iHandle,
        out int     evt,
        out int     stylusPointerId,
        out int     cPackets,
        out int     cbPacket,
        out IntPtr  pPackets);
#endif

#if WPF_XPLAT
    internal static bool GetLastSystemEventData(IntPtr commHandle, out int evt, out int modifier, out int key,
        out int x, out int y, out int cursorMode, out int buttonState)
    {
        VeloraWin32Trace.LogUnimplemented("penimc!GetLastSystemEventData");
        evt = default;
        modifier = default;
        key = default;
        x = default;
        y = default;
        cursorMode = default;
        buttonState = default;
        return default;
    }
#else
    [DllImport(ExternDll.Penimc, CharSet = CharSet.Auto)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetLastSystemEventData(
        IntPtr      commHandle,
        out int     evt,
        out int     modifier,
        out int     key,
        out int     x,
        out int     y,
        out int     cursorMode,
        out int     buttonState);
#endif

#if WPF_XPLAT
    internal static bool CreateResetEvent(out IntPtr handle)
    {
        VeloraWin32Trace.LogUnimplemented("penimc!CreateResetEvent");
        handle = default;
        return default;
    }
#else
    [DllImport(ExternDll.Penimc, CharSet = CharSet.Auto)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool CreateResetEvent(out IntPtr handle);
#endif

#if WPF_XPLAT
    internal static bool DestroyResetEvent(IntPtr handle)
    {
        VeloraWin32Trace.LogUnimplemented("penimc!DestroyResetEvent");
        return default;
    }
#else
    [DllImport(ExternDll.Penimc, CharSet = CharSet.Auto)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool DestroyResetEvent(IntPtr handle);
#endif

#if WPF_XPLAT
    internal static bool RaiseResetEvent(IntPtr handle)
    {
        VeloraWin32Trace.LogUnimplemented("penimc!RaiseResetEvent");
        return default;
    }
#else
    [DllImport(ExternDll.Penimc, CharSet = CharSet.Auto)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool RaiseResetEvent(IntPtr handle);
#endif

#if WPF_XPLAT
    private static bool LockWispObjectFromGit(uint gitKey)
    {
        VeloraWin32Trace.LogUnimplemented("penimc!LockWispObjectFromGit");
        return default;
    }
#else
    [DllImport(ExternDll.Penimc, CharSet = CharSet.Auto)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool LockWispObjectFromGit(UInt32 gitKey);
#endif

#if WPF_XPLAT
    private static bool UnlockWispObjectFromGit(uint gitKey)
    {
        VeloraWin32Trace.LogUnimplemented("penimc!UnlockWispObjectFromGit");
        return default;
    }
#else
    [DllImport(ExternDll.Penimc, CharSet = CharSet.Auto)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnlockWispObjectFromGit(UInt32 gitKey);
#endif

#if WPF_XPLAT
    private static object CoCreateInstance(ref Guid clsid, object punkOuter, int context, ref Guid iid)
    {
        VeloraWin32Trace.LogUnimplemented("ole32!CoCreateInstance");
        return default;
    }
#else
    [return: MarshalAs(UnmanagedType.Interface)]
    [DllImport(ExternDll.Ole32, ExactSpelling = true, PreserveSig = false)]
    private static extern object CoCreateInstance(
        [In]
        ref Guid clsid,
        [MarshalAs(UnmanagedType.Interface)]
        object punkOuter,
        int context,
        [In]
        ref Guid iid);
#endif

#if WPF_XPLAT
    private static bool DeactivateActCtx(int flags, IntPtr activationCtxCookie)
    {
        VeloraWin32Trace.LogUnimplemented("kernel32!DeactivateActCtx");
        return default;
    }
#else
    [return: MarshalAs(UnmanagedType.Bool)]
    [DllImport(ExternDll.Kernel32, ExactSpelling = true)]
    private static extern bool DeactivateActCtx(int flags, IntPtr activationCtxCookie);
#endif
}

#if OLD_ISF
internal class CompressorSafeHandle: SafeHandle
{
    private CompressorSafeHandle()
        : this(true)
    {
    }

    private CompressorSafeHandle(bool ownHandle)
        : base(IntPtr.Zero, ownHandle)
    {
    }

    // Do not provide a finalizer - SafeHandle's critical finalizer will
    // call ReleaseHandle for you.
    public override bool IsInvalid
    {
        [ReliabilityContract(Consistency.WillNotCorruptState, Cer.Success)]
        get
        {
            return IsClosed || handle == IntPtr.Zero;
        }
    }

    [ReliabilityContract(Consistency.WillNotCorruptState, Cer.Success)]
    override protected bool ReleaseHandle()
    {
        //
        // return code from this is void.
        // internally it just calls delete on
        // the compressor pointer
        //
        UnsafeNativeMethods.IsfReleaseCompressor(handle);
        handle = IntPtr.Zero;
        return true;
    }

    public static CompressorSafeHandle Null
    {
        get
        {
          return new CompressorSafeHandle(false);
        }
    }
}
#endif