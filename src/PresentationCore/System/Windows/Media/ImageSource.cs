// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.ComponentModel;
using System.Windows.Markup;
using System.Windows.Media.Animation;
using MS.Internal;

namespace System.Windows.Media;

[TypeConverter(typeof(ImageSourceConverter))]
[ValueSerializer(typeof(ImageSourceValueSerializer))]
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public abstract partial class ImageSource : Animatable
{
    internal ImageSource()
    {
    }


    public abstract double Width { get; }

    public abstract double Height { get; }

    public abstract ImageMetadata Metadata { get; }

    internal virtual Size Size => new(Width, Height);

    internal virtual bool CanSerializeToString()
    {
        return false;
    }


    protected static double PixelsToDIPs(double dpi, int pixels)
    {
        // Obtain the natural size in MIL Device Independant Pixels (DIPs, or 1/96") of the bitmap.
        // This is: (Bitmap Pixels) / (Bitmap DotsPerInch) * (DIPs per inch)

        var dpif = (float)dpi;

        // To be consistent with BitmapBrush
        //
        // Floating-point precision is used to maintain consistent
        // logic with BitmapBrush DPI scaling, which is implemented in
        // unmanaged code using single-precision math.  Any changes to
        // this logic must also be updated in the UCE BitmapBrush
        // resource to maintain this consistency.

        if (dpif < 0.0F || FloatUtil.IsCloseToDivideByZero(96.0F, dpif)) return pixels;

        return pixels * (96.0F / dpif);
    }
}