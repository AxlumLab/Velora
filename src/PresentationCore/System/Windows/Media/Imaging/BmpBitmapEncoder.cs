// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using MS.Internal;
using MS.Win32.PresentationCore;

namespace System.Windows.Media.Imaging;

public sealed class BmpBitmapEncoder : BitmapEncoder
{
    public BmpBitmapEncoder() :
        base(true)
    {
        _supportsPreview = false;
        _supportsGlobalThumbnail = false;
        _supportsGlobalMetadata = false;
        _supportsFrameThumbnails = false;
        _supportsMultipleFrames = false;
        _supportsFrameMetadata = false;
    }


    internal override Guid ContainerFormat { get; } = MILGuidData.GUID_ContainerFormatBmp;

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