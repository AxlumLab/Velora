// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using MS.Internal;

namespace System.Windows.Media.Imaging;

public class BitmapSizeOptions
{
    private BitmapSizeOptions()
    {
    }

    public bool PreservesAspectRatio { get; private set; }

    public int PixelWidth { get; private set; }

    public int PixelHeight { get; private set; }

    public Rotation Rotation { get; private set; }

    internal bool DoesScale => PixelWidth != 0 || PixelHeight != 0;

    internal WICBitmapTransformOptions WICTransformOptions
    {
        get
        {
            WICBitmapTransformOptions options = 0;

            switch (Rotation)
            {
                case Rotation.Rotate0:
                    options = WICBitmapTransformOptions.WICBitmapTransformRotate0;
                    break;
                case Rotation.Rotate90:
                    options = WICBitmapTransformOptions.WICBitmapTransformRotate90;
                    break;
                case Rotation.Rotate180:
                    options = WICBitmapTransformOptions.WICBitmapTransformRotate180;
                    break;
                case Rotation.Rotate270:
                    options = WICBitmapTransformOptions.WICBitmapTransformRotate270;
                    break;
                default:
                    Debug.Assert(false);
                    break;
            }

            return options;
        }
    }

    public static BitmapSizeOptions FromEmptyOptions()
    {
        BitmapSizeOptions sizeOptions = new()
        {
            Rotation = Rotation.Rotate0,
            PreservesAspectRatio = true,
            PixelHeight = 0,
            PixelWidth = 0
        };

        return sizeOptions;
    }

    public static BitmapSizeOptions FromHeight(int pixelHeight)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelHeight);

        BitmapSizeOptions sizeOptions = new()
        {
            Rotation = Rotation.Rotate0,
            PreservesAspectRatio = true,
            PixelHeight = pixelHeight,
            PixelWidth = 0
        };

        return sizeOptions;
    }

    public static BitmapSizeOptions FromWidth(int pixelWidth)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelWidth);

        BitmapSizeOptions sizeOptions = new()
        {
            Rotation = Rotation.Rotate0,
            PreservesAspectRatio = true,
            PixelWidth = pixelWidth,
            PixelHeight = 0
        };

        return sizeOptions;
    }

    public static BitmapSizeOptions FromWidthAndHeight(int pixelWidth, int pixelHeight)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelHeight);

        BitmapSizeOptions sizeOptions = new()
        {
            Rotation = Rotation.Rotate0,
            PreservesAspectRatio = false,
            PixelWidth = pixelWidth,
            PixelHeight = pixelHeight
        };

        return sizeOptions;
    }

    public static BitmapSizeOptions FromRotation(Rotation rotation)
    {
        switch (rotation)
        {
            case Rotation.Rotate0:
            case Rotation.Rotate90:
            case Rotation.Rotate180:
            case Rotation.Rotate270:
                break;
            default:
                throw new ArgumentException(SR.Image_SizeOptionsAngle, nameof(rotation));
        }

        BitmapSizeOptions sizeOptions = new()
        {
            Rotation = rotation,
            PreservesAspectRatio = true,
            PixelWidth = 0,
            PixelHeight = 0
        };

        return sizeOptions;
    }

    // Note: In this method, newWidth, newHeight are not affected by the
    // rotation angle.
    internal void GetScaledWidthAndHeight(
        uint width,
        uint height,
        out uint newWidth,
        out uint newHeight)
    {
        if (PixelWidth == 0 && PixelHeight != 0)
        {
            Debug.Assert(PreservesAspectRatio);

            newWidth = (uint)(PixelHeight * width / height);
            newHeight = (uint)PixelHeight;
        }
        else if (PixelWidth != 0 && PixelHeight == 0)
        {
            Debug.Assert(PreservesAspectRatio);

            newWidth = (uint)PixelWidth;
            newHeight = (uint)(PixelWidth * height / width);
        }
        else if (PixelWidth != 0 && PixelHeight != 0)
        {
            Debug.Assert(!PreservesAspectRatio);

            newWidth = (uint)PixelWidth;
            newHeight = (uint)PixelHeight;
        }
        else
        {
            newWidth = width;
            newHeight = height;
        }
    }
}