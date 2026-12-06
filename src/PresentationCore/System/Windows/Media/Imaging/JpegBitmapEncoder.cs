// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using MS.Internal;
using MS.Win32.PresentationCore;

namespace System.Windows.Media.Imaging;

public sealed class JpegBitmapEncoder : BitmapEncoder
{
    // This happens to be the default used by the jpeg lib.
    private const int c_defaultQualityLevel = 75;

    private const WICBitmapTransformOptions c_defaultTransformation =
        WICBitmapTransformOptions.WICBitmapTransformRotate0;


    private int _qualityLevel = c_defaultQualityLevel;
    private WICBitmapTransformOptions _transformation = c_defaultTransformation;

    public JpegBitmapEncoder() :
        base(true)
    {
        _supportsPreview = false;
        _supportsGlobalThumbnail = false;
        _supportsGlobalMetadata = false;
        _supportsFrameThumbnails = true;
        _supportsMultipleFrames = false;
        _supportsFrameMetadata = true;
    }


    public int QualityLevel
    {
        get => _qualityLevel;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, 100);

            _qualityLevel = value;
        }
    }

    public Rotation Rotation
    {
        get
        {
            if (Rotate90) return Rotation.Rotate90;

            if (Rotate180) return Rotation.Rotate180;

            if (Rotate270) return Rotation.Rotate270;

            return Rotation.Rotate0;
        }

        set
        {
            Rotate90 = false;
            Rotate180 = false;
            Rotate270 = false;

            switch (value)
            {
                case Rotation.Rotate0:
                    // do nothing, we reset everything above
                    // case statement is here for clearness
                    break;

                case Rotation.Rotate90:
                    Rotate90 = true;
                    break;

                case Rotation.Rotate180:
                    Rotate180 = true;
                    break;

                case Rotation.Rotate270:
                    Rotate270 = true;
                    break;
            }
        }
    }

    public bool FlipHorizontal
    {
        get =>
            Convert.ToBoolean((int)_transformation & (int)WICBitmapTransformOptions.WICBitmapTransformFlipHorizontal);
        set
        {
            if (value != FlipHorizontal)
            {
                if (value)
                    _transformation |= WICBitmapTransformOptions.WICBitmapTransformFlipHorizontal;
                else
                    _transformation &= ~WICBitmapTransformOptions.WICBitmapTransformFlipHorizontal;
            }
        }
    }

    public bool FlipVertical
    {
        get => Convert.ToBoolean((int)_transformation & (int)WICBitmapTransformOptions.WICBitmapTransformFlipVertical);
        set
        {
            if (value != FlipVertical)
            {
                if (value)
                    _transformation |= WICBitmapTransformOptions.WICBitmapTransformFlipVertical;
                else
                    _transformation &= ~WICBitmapTransformOptions.WICBitmapTransformFlipVertical;
            }
        }
    }


    internal override Guid ContainerFormat { get; } = MILGuidData.GUID_ContainerFormatJpeg;

    private bool Rotate90
    {
        get => Convert.ToBoolean((int)_transformation & (int)WICBitmapTransformOptions.WICBitmapTransformRotate90) &&
               !Rotate270;
        set
        {
            if (value != Rotate90)
            {
                var IsFlipH = FlipHorizontal;
                var IsFlipV = FlipVertical;
                if (value)
                    _transformation = WICBitmapTransformOptions.WICBitmapTransformRotate90;
                else
                    _transformation = WICBitmapTransformOptions.WICBitmapTransformRotate0;
                FlipHorizontal = IsFlipH;
                FlipVertical = IsFlipV;
            }
        }
    }

    private bool Rotate180
    {
        get => Convert.ToBoolean((int)_transformation & (int)WICBitmapTransformOptions.WICBitmapTransformRotate180) &&
               !Rotate270;
        set
        {
            if (value != Rotate180)
            {
                var IsFlipH = FlipHorizontal;
                var IsFlipV = FlipVertical;
                if (value)
                    _transformation = WICBitmapTransformOptions.WICBitmapTransformRotate180;
                else
                    _transformation = WICBitmapTransformOptions.WICBitmapTransformRotate0;
                FlipHorizontal = IsFlipH;
                FlipVertical = IsFlipV;
            }
        }
    }

    private bool Rotate270
    {
        get => Convert.ToBoolean(((int)_transformation & (int)WICBitmapTransformOptions.WICBitmapTransformRotate270) ==
                                 (int)WICBitmapTransformOptions.WICBitmapTransformRotate270);
        set
        {
            if (value != Rotate270)
            {
                var IsFlipH = FlipHorizontal;
                var IsFlipV = FlipVertical;
                if (value)
                    _transformation = WICBitmapTransformOptions.WICBitmapTransformRotate270;
                else
                    _transformation = WICBitmapTransformOptions.WICBitmapTransformRotate0;
                FlipHorizontal = IsFlipH;
                FlipVertical = IsFlipV;
            }
        }
    }

    internal override void SetupFrame(SafeMILHandle frameEncodeHandle, SafeMILHandle encoderOptions)
    {
        PROPBAG2 propBag = new();
        PROPVARIANT propValue = new();

        // There are only two encoder options supported here:

        if (_transformation != c_defaultTransformation)
            try
            {
                propBag.Init("BitmapTransform");
                propValue.Init((byte)_transformation);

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

        if (_qualityLevel != c_defaultQualityLevel)
            try
            {
                propBag.Init("ImageQuality");
                propValue.Init(_qualityLevel / 100.0f);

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