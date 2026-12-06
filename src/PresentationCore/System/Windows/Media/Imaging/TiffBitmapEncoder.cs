// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using MS.Internal;
using MS.Win32.PresentationCore;

namespace System.Windows.Media.Imaging;

public enum TiffCompressOption
{
    Default = 0,

    None = 1,

    Ccitt3 = 2,

    Ccitt4 = 3,

    Lzw = 4,

    Rle = 5,

    Zip = 6
}

public sealed class TiffBitmapEncoder : BitmapEncoder
{
    private const TiffCompressOption c_defaultCompressionMethod = TiffCompressOption.Default;


    public TiffBitmapEncoder() :
        base(true)
    {
        _supportsPreview = false;
        _supportsGlobalThumbnail = false;
        _supportsGlobalMetadata = false;
        _supportsFrameThumbnails = true;
        _supportsMultipleFrames = true;
        _supportsFrameMetadata = true;
    }


    public TiffCompressOption Compression { get; set; } = c_defaultCompressionMethod;


    internal override Guid ContainerFormat { get; } = MILGuidData.GUID_ContainerFormatTiff;

    internal override bool IsMetadataFixedSize => true;

    internal override void SetupFrame(SafeMILHandle frameEncodeHandle, SafeMILHandle encoderOptions)
    {
        PROPBAG2 propBag = new();
        PROPVARIANT propValue = new();

        // There is only one encoder option supported here:

        if (Compression != c_defaultCompressionMethod)
            try
            {
                propBag.Init("TiffCompressionMethod");
                propValue.Init((byte)Compression);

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