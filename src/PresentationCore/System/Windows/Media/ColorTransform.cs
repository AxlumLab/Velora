// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Media;

internal class ColorTransform
{
    private readonly uint _inputColorType;

    private readonly uint _outputColorType;


    private ColorTransformHelper _colorTransformHelper;


    private ColorTransform()
    {
    }

    internal ColorTransform(ColorContext srcContext, ColorContext dstContext)
    {
        InitializeICM();

        if (srcContext == null) srcContext = new ColorContext(PixelFormats.Bgra32);

        if (dstContext == null) dstContext = new ColorContext(PixelFormats.Bgra32);

        _inputColorType = srcContext.ColorType;
        _outputColorType = dstContext.ColorType;

        _colorTransformHelper.CreateTransform(srcContext.ProfileHandle, dstContext.ProfileHandle);
    }

    internal ColorTransform(SafeMILHandle bitmapSource, ColorContext srcContext, ColorContext dstContext,
        PixelFormat pixelFormat)
    {
        InitializeICM();

        if (srcContext == null) srcContext = new ColorContext(pixelFormat);
        if (dstContext == null) dstContext = new ColorContext(pixelFormat);

        _inputColorType = srcContext.ColorType;
        _outputColorType = dstContext.ColorType;

        //if this failed or the handle is invalid, we can't continue
        if (srcContext.ProfileHandle != null && !srcContext.ProfileHandle.IsInvalid)
            //if this failed or the handle is invalid, we can't continue
            if (dstContext.ProfileHandle != null && !dstContext.ProfileHandle.IsInvalid)
                _colorTransformHelper.CreateTransform(srcContext.ProfileHandle, dstContext.ProfileHandle);
    }


    internal unsafe void Translate(Span<float> srcValue, Span<float> dstValue)
    {
        // Transform colors using TranslateColors
        const uint NumColors = 1;

        // There's no SkipLocalsInit, will be all zeroes
        var paInputColors = stackalloc long[64 / sizeof(long)];
        var paOutputColors = stackalloc long[64 / sizeof(long)];

        var inputColor = ICM2Color(srcValue);
        paInputColors[0] = inputColor;

        _colorTransformHelper.TranslateColors((nint)paInputColors, NumColors, _inputColorType, (nint)paOutputColors,
            _outputColorType);

        var outputColor = paOutputColors[0];
        for (var i = 0; i < dstValue.Length; i++)
        {
            var result = 0x0000ffff & (uint)(outputColor >> (16 * i));
            var a = (result & 0x7fffffff) / (float)0x10000;

            if (result < 0)
                dstValue[i] = -a;
            else
                dstValue[i] = a;
        }
    }


    private void InitializeICM()
    {
        _colorTransformHelper = new ColorTransformHelper();
    }

    private long ICM2Color(Span<float> srcValue)
    {
        long colorValue;

        if (srcValue.Length is < 3 or > 8)
            throw new NotSupportedException(); // Only support color spaces with 3,4,5,6,7,8 channels

        if (srcValue.Length <= 4)
        {
            Span<ushort> channel = stackalloc ushort[4];

            for (var i = 0; i < srcValue.Length; i++)
                if (srcValue[i] >= 1.0) // this fails for values above 1.0 and below 0.0
                    channel[i] = 0xffff;
                else if (srcValue[i] <= 0.0)
                    channel[i] = 0x0;
                else
                    channel[i] = (ushort)(srcValue[i] * 0xFFFF);

            colorValue = (long)(((ulong)channel[3] << 48) + ((ulong)channel[2] << 32) + ((ulong)channel[1] << 16) +
                                channel[0]);
        }
        else
        {
            Span<byte> channel = stackalloc byte[8];

            for (var i = 0; i < srcValue.Length; i++)
                if (srcValue[i] >= 1.0) // this fails for values above 1.0 and below 0.0
                    channel[i] = 0xff;
                else if (srcValue[i] <= 0.0)
                    channel[i] = 0x0;
                else
                    channel[i] = (byte)(srcValue[i] * 0xFF);

            colorValue = (long)(((ulong)channel[7] << 56) + ((ulong)channel[6] << 48) +
                                ((ulong)channel[5] << 40) + ((ulong)channel[4] << 32) +
                                ((ulong)channel[3] << 24) + ((ulong)channel[2] << 16) +
                                ((ulong)channel[1] << 8) + ((ulong)channel[0] << 0));
        }

        return colorValue;
    }
}