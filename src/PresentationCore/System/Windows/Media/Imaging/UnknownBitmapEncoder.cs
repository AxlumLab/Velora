// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using MS.Internal;
using MS.Win32.PresentationCore;

namespace System.Windows.Media.Imaging;

internal sealed class UnknownBitmapEncoder : BitmapEncoder
{
    public UnknownBitmapEncoder(Guid containerFormat) :
        base(true)
    {
        ContainerFormat = containerFormat;

        // Assume it supports everything
        _supportsPreview = true;
        _supportsGlobalThumbnail = true;
        _supportsGlobalMetadata = false;
        _supportsFrameThumbnails = true;
        _supportsMultipleFrames = true;
        _supportsFrameMetadata = true;
    }


    internal override Guid ContainerFormat { get; }

    internal override void SetupFrame(SafeMILHandle frameEncodeHandle, SafeMILHandle encoderOptions)
    {
        HRESULT.Check(UnsafeNativeMethods.WICBitmapFrameEncode.Initialize(
            frameEncodeHandle,
            encoderOptions
        ));
    }


    internal override void SealObject()
    {
        throw new NotImplementedException();
    }
}