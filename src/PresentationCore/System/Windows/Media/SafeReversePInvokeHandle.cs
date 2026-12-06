// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: 
//      A safe way to deal with unmanaged MIL interface pointers.

using Microsoft.Win32.SafeHandles;
using MS.Internal;
using UnsafeNativeMethods = MS.Win32.PresentationCore.UnsafeNativeMethods;

namespace System.Windows.Media;

internal class SafeReversePInvokeWrapper : SafeHandleZeroOrMinusOneIsInvalid
{
    internal SafeReversePInvokeWrapper() : base(true)
    {
    }

    internal SafeReversePInvokeWrapper(IntPtr delegatePtr) : base(true)
    {
        // Wrap the reverse p-invoke into a reversePInvokeWrapper.
        HRESULT.Check(
            UnsafeNativeMethods.MilCoreApi.MilCreateReversePInvokeWrapper(delegatePtr, out var reversePInvokeWrapper));

        SetHandle(reversePInvokeWrapper);
    }

    protected override bool ReleaseHandle()
    {
        if (handle != IntPtr.Zero) UnsafeNativeMethods.MilCoreApi.MilReleasePInvokePtrBlocking(handle);
        UnsafeNativeMethods.MILUnknown.ReleaseInterface(ref handle);

        return true;
    }
}