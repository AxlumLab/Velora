// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using MS.Internal;
using MS.Win32;
using UnsafeNativeMethodsMilCoreApi = MS.Win32.PresentationCore.UnsafeNativeMethods;

namespace System.Windows.Media;

internal class SafeProfileHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    internal SafeProfileHandle()
        : base(true)
    {
    }

    internal SafeProfileHandle(IntPtr profile)
        : base(true)
    {
        SetHandle(profile);
    }

    protected override bool ReleaseHandle()
    {
        return UnsafeNativeMethodsMilCoreApi.Mscms.CloseColorProfile(handle);
    }
}

internal struct ColorContextHelper
{
    internal void OpenColorProfile(ref UnsafeNativeMethods.PROFILE profile)
    {
        // No need to get rid of the old handle as it will get GC'ed
        ProfileHandle = UnsafeNativeMethodsMilCoreApi.Mscms.OpenColorProfile(
            ref profile,
            NativeMethods.PROFILE_READ, // DesiredAccess
            NativeMethods.FILE_SHARE_READ, // ShareMode
            NativeMethods.OPEN_EXISTING // CreationMode
        );
    }

    internal bool GetColorProfileHeader(out UnsafeNativeMethods.PROFILEHEADER header)
    {
        if (IsInvalid) throw new InvalidOperationException(SR.Image_ColorContextInvalid);

        return UnsafeNativeMethodsMilCoreApi.Mscms.GetColorProfileHeader(ProfileHandle, out header);
    }

    internal void GetColorProfileFromHandle(byte[] buffer, ref uint bufferSize)
    {
        Invariant.Assert(buffer == null || bufferSize <= buffer.Length);

        if (IsInvalid) throw new InvalidOperationException(SR.Image_ColorContextInvalid);

        // If the buffer is null, this function will return FALSE because it didn't actually copy anything. That's fine and that's
        // what we want.
        if (!UnsafeNativeMethodsMilCoreApi.Mscms.GetColorProfileFromHandle(ProfileHandle, buffer, ref bufferSize) &&
            buffer != null) HRESULT.Check(Marshal.GetHRForLastWin32Error());
    }

    internal bool IsInvalid => ProfileHandle == null || ProfileHandle.IsInvalid;

    internal SafeProfileHandle ProfileHandle { get; private set; }
}