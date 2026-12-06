// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using MS.Internal;
using MS.Win32.PresentationCore;

namespace System.Windows.Media.Imaging;

public enum PngInterlaceOption
{
    Default = 0,

    On = 1,

    Off = 2
}

public sealed class PngBitmapEncoder : BitmapEncoder
{
    private const PngInterlaceOption c_defaultInterlaceOption = PngInterlaceOption.Default;


    public PngBitmapEncoder() :
        base(true)
    {
        _supportsPreview = false;
        _supportsGlobalThumbnail = false;
        _supportsGlobalMetadata = false;
        _supportsFrameThumbnails = false;
        _supportsMultipleFrames = false;
        _supportsFrameMetadata = true;
    }


    public PngInterlaceOption Interlace { get; set; } = c_defaultInterlaceOption;


    internal override Guid ContainerFormat { get; } = MILGuidData.GUID_ContainerFormatPng;

    internal override void SetupFrame(SafeMILHandle frameEncodeHandle, SafeMILHandle encoderOptions)
    {
        PROPBAG2 propBag = new();
        PROPVARIANT propValue = new();

        // There is only one encoder option supported here:

        if (Interlace != c_defaultInterlaceOption)
            try
            {
                propBag.Init("InterlaceOption");
                propValue.Init(Interlace == PngInterlaceOption.On);

                HRESULT.Check(UnsafeNativeMethods.IPropertyBag2.Write(
                    encoderOptions,
                    1,
                    ref propBag,
                    ref propValue));
            }
            finally
            {
                propBag.Clear();
                propValue.Clear();
            }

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