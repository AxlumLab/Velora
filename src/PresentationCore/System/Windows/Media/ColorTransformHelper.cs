// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using MS.Internal;
using UnsafeNativeMethods = MS.Win32.PresentationCore.UnsafeNativeMethods;

namespace System.Windows.Media;

internal class ColorTransformHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    internal ColorTransformHandle()
        : base(true)
    {
    }

    internal ColorTransformHandle(IntPtr profile)
        : base(true)
    {
        SetHandle(profile);
    }

    protected override bool ReleaseHandle()
    {
        return UnsafeNativeMethods.Mscms.DeleteColorTransform(handle);
    }
}

internal class ColorTransformHelper
{
    private const uint INTENT_PERCEPTUAL = 0;
    private const uint INTENT_RELATIVE_COLORIMETRIC = 1;
    private const uint INTENT_SATURATION = 2;
    private const uint INTENT_ABSOLUTE_COLORIMETRIC = 3;

    private const uint PROOF_MODE = 0x00000001;
    private const uint NORMAL_MODE = 0x00000002;
    private const uint BEST_MODE = 0x00000003;
    private const uint ENABLE_GAMUT_CHECKING = 0x00010000;
    private const uint USE_RELATIVE_COLORIMETRIC = 0x00020000;
    private const uint FAST_TRANSLATE = 0x00040000;


    private ColorTransformHandle _transformHandle;

    internal void CreateTransform(SafeProfileHandle sourceProfile, SafeProfileHandle destinationProfile)
    {
        if (sourceProfile == null || sourceProfile.IsInvalid) throw new ArgumentNullException(nameof(sourceProfile));

        if (destinationProfile == null || destinationProfile.IsInvalid)
            throw new ArgumentNullException(nameof(destinationProfile));

        var handles = new IntPtr[2];
        var success = true;

        sourceProfile.DangerousAddRef(ref success);
        Debug.Assert(success);
        destinationProfile.DangerousAddRef(ref success);
        Debug.Assert(success);

        try
        {
            handles[0] = sourceProfile.DangerousGetHandle();
            handles[1] = destinationProfile.DangerousGetHandle();

            uint[] dwIntents = [INTENT_PERCEPTUAL, INTENT_PERCEPTUAL];

            // No need to get rid of the old handle as it will get GC'ed
            _transformHandle = UnsafeNativeMethods.Mscms.CreateMultiProfileTransform(
                handles,
                (uint)handles.Length,
                dwIntents,
                (uint)dwIntents.Length,
                BEST_MODE | USE_RELATIVE_COLORIMETRIC,
                0
            );
        }
        finally
        {
            sourceProfile.DangerousRelease();
            destinationProfile.DangerousRelease();
        }

        if (_transformHandle == null || _transformHandle.IsInvalid) HRESULT.Check(Marshal.GetHRForLastWin32Error());
    }

    internal void TranslateColors(IntPtr paInputColors, uint numColors, uint inputColorType, IntPtr paOutputColors,
        uint outputColorType)
    {
        if (_transformHandle == null || _transformHandle.IsInvalid)
            throw new InvalidOperationException(SR.Image_ColorTransformInvalid);

        HRESULT.Check(UnsafeNativeMethods.Mscms.TranslateColors(
            _transformHandle,
            paInputColors,
            numColors,
            inputColorType,
            paOutputColors,
            outputColorType));
    }
}