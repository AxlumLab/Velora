// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: TextServicesDisplayAttribute
//

using System.Windows.Media;
using MS.Internal;
using MS.Win32;

namespace System.Windows.Documents;

internal class TextServicesDisplayAttribute
{
    /**
     * Shift count and bit mask for A, R, G, B components
     */
    private const int AlphaShift = 24;

    private const int RedShift = 16;
    private const int GreenShift = 8;
    private const int BlueShift = 0;

    private const int Win32RedShift = 0;
    private const int Win32GreenShift = 8;
    private const int Win32BlueShift = 16;


    private readonly UnsafeNativeMethods.TF_DISPLAYATTRIBUTE _attr;

    internal TextServicesDisplayAttribute(UnsafeNativeMethods.TF_DISPLAYATTRIBUTE attr)
    {
        _attr = attr;
    }

    internal UnsafeNativeMethods.TF_DA_LINESTYLE LineStyle => _attr.lsStyle;

    internal bool IsBoldLine => _attr.fBoldLine;

    internal UnsafeNativeMethods.TF_DA_ATTR_INFO AttrInfo => _attr.bAttr;


    internal bool IsEmptyAttribute()
    {
        if (_attr.crText.type != UnsafeNativeMethods.TF_DA_COLORTYPE.TF_CT_NONE ||
            _attr.crBk.type != UnsafeNativeMethods.TF_DA_COLORTYPE.TF_CT_NONE ||
            _attr.crLine.type != UnsafeNativeMethods.TF_DA_COLORTYPE.TF_CT_NONE ||
            _attr.lsStyle != UnsafeNativeMethods.TF_DA_LINESTYLE.TF_LS_NONE)
            return false;

        return true;
    }

    internal void Apply(ITextPointer start, ITextPointer end)
    {
        //
        //   need to support line color and line style.
        //

#if NOT_YET
        if (_attr.crText.type != UnsafeNativeMethods.TF_DA_COLORTYPE.TF_CT_NONE)
        {
        }

        if (_attr.crBk.type != UnsafeNativeMethods.TF_DA_COLORTYPE.TF_CT_NONE)
        {
        }

        if (_attr.lsStyle != UnsafeNativeMethods.TF_DA_LINESTYLE.TF_LS_NONE)
        {
        }
#endif
    }

    internal static Color GetColor(UnsafeNativeMethods.TF_DA_COLOR dacolor, ITextPointer position)
    {
        if (dacolor.type == UnsafeNativeMethods.TF_DA_COLORTYPE.TF_CT_SYSCOLOR)
            return GetSystemColor(dacolor.indexOrColorRef);

        if (dacolor.type == UnsafeNativeMethods.TF_DA_COLORTYPE.TF_CT_COLORREF)
        {
            int color = dacolor.indexOrColorRef;
            var argb = (uint)FromWin32Value(color);
            return Color.FromArgb((byte)((argb & 0xff000000) >> 24), (byte)((argb & 0x00ff0000) >> 16),
                (byte)((argb & 0x0000ff00) >> 8), (byte)(argb & 0x000000ff));
        }

        Invariant.Assert(position != null, "position can't be null");
        return ((SolidColorBrush)position.GetValue(TextElement.ForegroundProperty)).Color;
    }

    internal Color GetLineColor(ITextPointer position)
    {
        return GetColor(_attr.crLine, position);
    }

    private static int Encode(int alpha, int red, int green, int blue)
    {
        return (red << RedShift) | (green << GreenShift) | (blue << BlueShift) | (alpha << AlphaShift);
    }

    private static int FromWin32Value(int value)
    {
        return Encode(255,
            (value >> Win32RedShift) & 0xFF,
            (value >> Win32GreenShift) & 0xFF,
            (value >> Win32BlueShift) & 0xFF);
    }

    private static Color GetSystemColor(int index)
    {
        uint argb;

        var color = SafeNativeMethods.GetSysColor(index);

        argb = (uint)FromWin32Value(color);
        return Color.FromArgb((byte)((argb & 0xff000000) >> 24), (byte)((argb & 0x00ff0000) >> 16),
            (byte)((argb & 0x0000ff00) >> 8), (byte)(argb & 0x000000ff));
    }
}