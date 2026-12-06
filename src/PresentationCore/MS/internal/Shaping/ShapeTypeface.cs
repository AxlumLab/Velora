// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  GlyphTypeface with shaping capability
//
//

using System.Windows.Media;
using MS.Internal.FontCache;
using MS.Internal.FontFace;

namespace MS.Internal.Shaping;

internal class ShapeTypeface
{
    internal ShapeTypeface(
        GlyphTypeface glyphTypeface,
        IDeviceFont deviceFont
    )
    {
        Invariant.Assert(glyphTypeface != null);
        GlyphTypeface = glyphTypeface;
        DeviceFont = deviceFont;
    }

    internal IDeviceFont DeviceFont { get; }

    internal GlyphTypeface GlyphTypeface { get; }

    public override int GetHashCode()
    {
        return HashFn.HashMultiply(GlyphTypeface.GetHashCode())
               + (DeviceFont == null ? 0 : DeviceFont.Name.GetHashCode());
    }

    public override bool Equals(object o)
    {
        if (o is not ShapeTypeface t)
            return false;

        if (DeviceFont == null)
        {
            if (t.DeviceFont != null)
                return false;
        }
        else
        {
            if (t.DeviceFont == null || t.DeviceFont.Name != DeviceFont.Name)
                return false;
        }

        return GlyphTypeface.Equals(t.GlyphTypeface);
    }
}

internal class ScaledShapeTypeface
{
    internal ScaledShapeTypeface(
        GlyphTypeface glyphTypeface,
        IDeviceFont deviceFont,
        double scaleInEm,
        bool nullShape
    )
    {
        ShapeTypeface = new ShapeTypeface(glyphTypeface, deviceFont);
        ScaleInEm = scaleInEm;
        NullShape = nullShape;
    }

    internal ShapeTypeface ShapeTypeface { get; }

    internal double ScaleInEm { get; }

    internal bool NullShape { get; }

    public override int GetHashCode()
    {
        var hash = ShapeTypeface.GetHashCode();

        hash = HashFn.HashMultiply(hash) + (NullShape ? 1 : 0);
        hash = HashFn.HashMultiply(hash) + ScaleInEm.GetHashCode();
        return HashFn.HashScramble(hash);
    }

    public override bool Equals(object o)
    {
        if (o is not ScaledShapeTypeface t)
            return false;

        return
            ShapeTypeface.Equals(t.ShapeTypeface)
            && ScaleInEm == t.ScaleInEm
            && NullShape == t.NullShape;
    }
}