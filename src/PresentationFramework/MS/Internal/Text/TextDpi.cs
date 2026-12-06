// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: Helpers to handle text dpi conversions and limitations.
//


using System.Windows;
using MS.Internal.PtsHost.UnsafeNativeMethods;
// DependencyObject

// PTS

namespace MS.Internal.Text;

internal static class TextDpi
{
    private const double _scale = 28800.0 / 96; // 300

    private const int _maxSizeInt = 0x3FFFFFFE;
    private const double _maxSize = _maxSizeInt / _scale; // = 3,579,139.40 pixels

    private const int _minSizeInt = 1;
    private const double _minSize = _minSizeInt / _scale; // > 0

    private const double _maxObjSize = _maxSize / 3; // = 1,193,046.46 pixels
    internal static double MinWidth => _minSize;

    internal static double MaxWidth => _maxSize;

    internal static int ToTextDpi(double d)
    {
        if (DoubleUtil.IsZero(d)) return 0;

        if (d > 0)
        {
            if (d > _maxSize)
                d = _maxSize;
            else if (d < _minSize) d = _minSize;
        }
        else
        {
            if (d < -_maxSize)
                d = -_maxSize;
            else if (d > -_minSize) d = -_minSize;
        }

        return (int)Math.Round(d * _scale);
    }

    internal static double FromTextDpi(int i)
    {
        return i / _scale;
    }

    internal static PTS.FSPOINT ToTextPoint(Point point)
    {
        PTS.FSPOINT fspoint = new()
        {
            u = ToTextDpi(point.X),
            v = ToTextDpi(point.Y)
        };
        return fspoint;
    }

    internal static PTS.FSVECTOR ToTextSize(Size size)
    {
        PTS.FSVECTOR fsvector = new()
        {
            du = ToTextDpi(size.Width),
            dv = ToTextDpi(size.Height)
        };
        return fsvector;
    }

    internal static Rect FromTextRect(PTS.FSRECT fsrect)
    {
        return new Rect(
            FromTextDpi(fsrect.u),
            FromTextDpi(fsrect.v),
            FromTextDpi(fsrect.du),
            FromTextDpi(fsrect.dv));
    }

    internal static void EnsureValidLineOffset(ref double offset)
    {
        // Offset has to be > min allowed size && < max allowed size.
        if (offset > _maxSize)
            offset = _maxSize;
        else if (offset < -_maxSize) offset = -_maxSize;
    }

    internal static void SnapToTextDpi(ref Size size)
    {
        size = new Size(FromTextDpi(ToTextDpi(size.Width)), FromTextDpi(ToTextDpi(size.Height)));
    }

    internal static void EnsureValidLineWidth(ref double width)
    {
        // Line width has to be > 0 && < max allowed size.
        if (width > _maxSize)
            width = _maxSize;
        else if (width < _minSize) width = _minSize;
    }

    internal static void EnsureValidLineWidth(ref Size size)
    {
        // Line width has to be > 0 && < max allowed size.
        if (size.Width > _maxSize)
            size.Width = _maxSize;
        else if (size.Width < _minSize) size.Width = _minSize;
    }

    internal static void EnsureValidLineWidth(ref int width)
    {
        // Line width has to be > 0 && < max allowed size.
        if (width > _maxSizeInt)
            width = _maxSizeInt;
        else if (width < _minSizeInt) width = _minSizeInt;
    }

    internal static void EnsureValidPageSize(ref Size size)
    {
        // Page size has to be > 0 && < max allowed size.
        if (size.Width > _maxSize)
            size.Width = _maxSize;
        else if (size.Width < _minSize) size.Width = _minSize;
        if (size.Height > _maxSize)
            size.Height = _maxSize;
        else if (size.Height < _minSize) size.Height = _minSize;
    }

    internal static void EnsureValidPageWidth(ref double width)
    {
        // Page size has to be > 0 && < max allowed size.
        if (width > _maxSize)
            width = _maxSize;
        else if (width < _minSize) width = _minSize;
    }

    internal static void EnsureValidPageMargin(ref Thickness pageMargin, Size pageSize)
    {
        if (pageMargin.Left >= pageSize.Width) pageMargin.Right = 0.0;
        if (pageMargin.Left + pageMargin.Right >= pageSize.Width)
        {
            pageMargin.Right = Math.Max(0.0, pageSize.Width - pageMargin.Left - _minSize);
            if (pageMargin.Left + pageMargin.Right >= pageSize.Width) pageMargin.Left = pageSize.Width - _minSize;
        }

        if (pageMargin.Top >= pageSize.Height) pageMargin.Bottom = 0.0;
        if (pageMargin.Top + pageMargin.Bottom >= pageSize.Height)
        {
            pageMargin.Bottom = Math.Max(0.0, pageSize.Height - pageMargin.Top - _minSize);
            ;
            if (pageMargin.Top + pageMargin.Bottom >= pageSize.Height) pageMargin.Top = pageSize.Height - _minSize;
        }
    }

    internal static void EnsureValidObjSize(ref Size size)
    {
        // Embedded object can have size == 0, but its width and height
        // have to be less than max allowed size.
        if (size.Width > _maxObjSize) size.Width = _maxObjSize;
        if (size.Height > _maxObjSize) size.Height = _maxObjSize;
    }
}

#if TEXTLAYOUTDEBUG
internal static class TextDebug
{
    internal static void BeginScope(string name)
    {
        Log(name);
        ++_indent;
    }

    internal static void EndScope()
    {
        --_indent;
    }

    internal static void Log(string msg)
    {
        Console.WriteLine("> " + CurrentIndent + msg);
    }

    private static string CurrentIndent { get { return new string(' ', _indent * 2); } }

    private static int _indent;
}
#endif // TEXTLAYOUTDEBUG