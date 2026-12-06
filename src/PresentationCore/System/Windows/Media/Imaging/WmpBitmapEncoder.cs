// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using MS.Internal;
using MS.Win32.PresentationCore;

namespace System.Windows.Media.Imaging;

public sealed class WmpBitmapEncoder : BitmapEncoder
{
    private const bool c_defaultLossless = false;

    private const float c_defaultImageQualityLevel = 0.9f;

    private const WICBitmapTransformOptions c_defaultTransformation =
        WICBitmapTransformOptions.WICBitmapTransformRotate0;

    private const bool c_defaultUseCodecOptions = false;

    private const byte c_defaultQualityLevel = 10;

    private const byte c_defaultSubsamplingLevel = 3;

    private const byte c_defaultOverlapLevel = 1;

    private const short c_defaultHorizontalTileSlices = 0;

    private const short c_defaultVerticalTileSlices = 0;

    private const bool c_defaultFrequencyOrder = true;

    private const bool c_defaultInterleavedAlpha = false;

    private const byte c_defaultAlphaQualityLevel = 1;

    private const bool c_defaultCompressedDomainTranscode = true;

    private const byte c_defaultImageDataDiscardLevel = 0;

    private const byte c_defaultAlphaDataDiscardLevel = 0;

    private const bool c_defaultIgnoreOverlap = false;


    private byte _alphadatadiscardlevel = c_defaultAlphaDataDiscardLevel;
    private short _horizontaltileslices = c_defaultHorizontalTileSlices;
    private byte _imagedatadiscardlevel = c_defaultImageDataDiscardLevel;
    private float _imagequalitylevel = c_defaultImageQualityLevel;
    private byte _overlaplevel = c_defaultOverlapLevel;
    private byte _qualitylevel = c_defaultQualityLevel;
    private byte _subsamplinglevel = c_defaultSubsamplingLevel;
    private WICBitmapTransformOptions _transformation = c_defaultTransformation;
    private short _verticaltileslices = c_defaultVerticalTileSlices;

    public WmpBitmapEncoder() :
        base(true)
    {
        _supportsPreview = false;
        _supportsGlobalThumbnail = false;
        _supportsGlobalMetadata = false;
        _supportsMultipleFrames = false;
    }


    // Begin WMPhoto-Canonical Encoder Parameter Properties

    public float ImageQualityLevel
    {
        get => _imagequalitylevel;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, 1);

            _imagequalitylevel = value;
        }
    }

    public bool Lossless { get; set; } = c_defaultLossless;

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

    // End WMPhoto-Canonical Encoder Parameter Properties

    // Begin WMPhoto-Specific Encoder Parameter Properties

    public bool UseCodecOptions { get; set; } = c_defaultUseCodecOptions;

    public byte QualityLevel
    {
        get => _qualitylevel;
        set
        {
            ArgumentOutOfRangeException.ThrowIfZero(value);

            _qualitylevel = value;
        }
    }

    public byte SubsamplingLevel
    {
        get => _subsamplinglevel;
        set
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, 3);

            _subsamplinglevel = value;
        }
    }

    public byte OverlapLevel
    {
        get => _overlaplevel;
        set
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, 2);

            _overlaplevel = value;
        }
    }

    public short HorizontalTileSlices
    {
        get => _horizontaltileslices;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, 4096);

            _horizontaltileslices = value;
        }
    }

    public short VerticalTileSlices
    {
        get => _verticaltileslices;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, 4096);

            _verticaltileslices = value;
        }
    }

    public bool FrequencyOrder { get; set; } = c_defaultFrequencyOrder;

    public bool InterleavedAlpha { get; set; } = c_defaultInterleavedAlpha;

    public byte AlphaQualityLevel { get; set; } = c_defaultAlphaQualityLevel;

    public bool CompressedDomainTranscode { get; set; } = c_defaultCompressedDomainTranscode;

    public byte ImageDataDiscardLevel
    {
        get => _imagedatadiscardlevel;
        set
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, 3);

            _imagedatadiscardlevel = value;
        }
    }

    public byte AlphaDataDiscardLevel
    {
        get => _alphadatadiscardlevel;
        set
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, 4);

            _alphadatadiscardlevel = value;
        }
    }

    public bool IgnoreOverlap { get; set; } = c_defaultIgnoreOverlap;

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


    internal override Guid ContainerFormat { get; } = MILGuidData.GUID_ContainerFormatWmp;

    // End WMPhoto-Specific Encoder Parameter Properties

    internal override void SetupFrame(SafeMILHandle frameEncodeHandle, SafeMILHandle encoderOptions)
    {
        PROPBAG2 propBag = new();
        PROPVARIANT propValue = new();

        if (_imagequalitylevel != c_defaultImageQualityLevel)
            try
            {
                propBag.Init("ImageQuality");
                propValue.Init(_imagequalitylevel);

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

        if (Lossless != c_defaultLossless)
            try
            {
                propBag.Init("Lossless");
                propValue.Init(Lossless);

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

        if (UseCodecOptions != c_defaultUseCodecOptions)
            try
            {
                propBag.Init("UseCodecOptions");
                propValue.Init(UseCodecOptions);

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

        if (_qualitylevel != c_defaultQualityLevel)
            try
            {
                propBag.Init("Quality");
                propValue.Init(_qualitylevel);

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

        if (_subsamplinglevel != c_defaultSubsamplingLevel)
            try
            {
                propBag.Init("Subsampling");
                propValue.Init(_subsamplinglevel);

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

        if (_overlaplevel != c_defaultOverlapLevel)
            try
            {
                propBag.Init("Overlap");
                propValue.Init(_overlaplevel);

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

        if (_horizontaltileslices != c_defaultHorizontalTileSlices)
            try
            {
                propBag.Init("HorizontalTileSlices");
                propValue.Init((ushort)_horizontaltileslices);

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

        if (_verticaltileslices != c_defaultVerticalTileSlices)
            try
            {
                propBag.Init("VerticalTileSlices");
                propValue.Init((ushort)_verticaltileslices);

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

        if (FrequencyOrder != c_defaultFrequencyOrder)
            try
            {
                propBag.Init("FrequencyOrder");
                propValue.Init(FrequencyOrder);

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

        if (InterleavedAlpha != c_defaultInterleavedAlpha)
            try
            {
                propBag.Init("InterleavedAlpha");
                propValue.Init(InterleavedAlpha);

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

        if (AlphaQualityLevel != c_defaultAlphaQualityLevel)
            try
            {
                propBag.Init("AlphaQuality");
                propValue.Init(AlphaQualityLevel);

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

        if (CompressedDomainTranscode != c_defaultCompressedDomainTranscode)
            try
            {
                propBag.Init("CompressedDomainTranscode");
                propValue.Init(CompressedDomainTranscode);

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

        if (_imagedatadiscardlevel != c_defaultImageDataDiscardLevel)
            try
            {
                propBag.Init("ImageDataDiscard");
                propValue.Init(_imagedatadiscardlevel);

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

        if (_alphadatadiscardlevel != c_defaultAlphaDataDiscardLevel)
            try
            {
                propBag.Init("AlphaDataDiscard");
                propValue.Init(_alphadatadiscardlevel);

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

        if (IgnoreOverlap != c_defaultIgnoreOverlap)
            try
            {
                propBag.Init("IgnoreOverlap");
                propValue.Init(IgnoreOverlap);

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