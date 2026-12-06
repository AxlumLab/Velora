// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using MS.Internal;

namespace System.Windows.Media;

public static class PixelFormats
{
    public static PixelFormat Default => new(PixelFormatEnum.Default);

    public static PixelFormat Indexed1 => new(PixelFormatEnum.Indexed1);

    public static PixelFormat Indexed2 => new(PixelFormatEnum.Indexed2);

    public static PixelFormat Indexed4 => new(PixelFormatEnum.Indexed4);

    public static PixelFormat Indexed8 => new(PixelFormatEnum.Indexed8);

    public static PixelFormat BlackWhite => new(PixelFormatEnum.BlackWhite);

    public static PixelFormat Gray2 => new(PixelFormatEnum.Gray2);

    public static PixelFormat Gray4 => new(PixelFormatEnum.Gray4);

    public static PixelFormat Gray8 => new(PixelFormatEnum.Gray8);

    public static PixelFormat Bgr555 => new(PixelFormatEnum.Bgr555);

    public static PixelFormat Bgr565 => new(PixelFormatEnum.Bgr565);

    public static PixelFormat Rgb128Float => new(PixelFormatEnum.Rgb128Float);

    public static PixelFormat Bgr24 => new(PixelFormatEnum.Bgr24);

    public static PixelFormat Rgb24 => new(PixelFormatEnum.Rgb24);

    public static PixelFormat Bgr101010 => new(PixelFormatEnum.Bgr101010);

    public static PixelFormat Bgr32 => new(PixelFormatEnum.Bgr32);

    public static PixelFormat Bgra32 => new(PixelFormatEnum.Bgra32);

    public static PixelFormat Pbgra32 => new(PixelFormatEnum.Pbgra32);

    public static PixelFormat Rgb48 => new(PixelFormatEnum.Rgb48);

    public static PixelFormat Rgba64 => new(PixelFormatEnum.Rgba64);

    public static PixelFormat Prgba64 => new(PixelFormatEnum.Prgba64);

    public static PixelFormat Gray16 => new(PixelFormatEnum.Gray16);

    public static PixelFormat Gray32Float => new(PixelFormatEnum.Gray32Float);

    public static PixelFormat Rgba128Float => new(PixelFormatEnum.Rgba128Float);

    public static PixelFormat Prgba128Float => new(PixelFormatEnum.Prgba128Float);

    public static PixelFormat Cmyk32 => new(PixelFormatEnum.Cmyk32);
}