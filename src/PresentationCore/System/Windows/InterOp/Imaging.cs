// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.Windows.Media;
using System.Windows.Media.Imaging;
using MS.Internal;

namespace System.Windows.Interop;

public static class Imaging
{
    public static BitmapSource CreateBitmapSourceFromHBitmap(
        IntPtr bitmap,
        IntPtr palette,
        Int32Rect sourceRect,
        BitmapSizeOptions sizeOptions)
    {
        return CriticalCreateBitmapSourceFromHBitmap(bitmap, palette, sourceRect, sizeOptions,
            WICBitmapAlphaChannelOption.WICBitmapUseAlpha);
    }

    internal static BitmapSource CriticalCreateBitmapSourceFromHBitmap(
        IntPtr bitmap,
        IntPtr palette,
        Int32Rect sourceRect,
        BitmapSizeOptions sizeOptions,
        WICBitmapAlphaChannelOption alphaOptions)
    {
        if (bitmap == IntPtr.Zero) throw new ArgumentNullException(nameof(bitmap));

        return new InteropBitmap(bitmap, palette, sourceRect, sizeOptions, alphaOptions); // use the critical version
    }

    public static BitmapSource CreateBitmapSourceFromHIcon(
        IntPtr icon,
        Int32Rect sourceRect,
        BitmapSizeOptions sizeOptions)
    {
        if (icon == IntPtr.Zero) throw new ArgumentNullException(nameof(icon));

        return new InteropBitmap(icon, sourceRect, sizeOptions);
    }

    public static BitmapSource CreateBitmapSourceFromMemorySection(
        IntPtr section,
        int pixelWidth,
        int pixelHeight,
        PixelFormat format,
        int stride,
        int offset)
    {
        if (section == IntPtr.Zero) throw new ArgumentNullException(nameof(section));

        return new InteropBitmap(section, pixelWidth, pixelHeight, format, stride, offset);
    }
}