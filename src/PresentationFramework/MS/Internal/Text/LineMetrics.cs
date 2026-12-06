// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Cached metrics of a text line. 
//


using System.Windows.Media.TextFormatting;

namespace MS.Internal.Text;

internal struct LineMetrics
{
    internal LineMetrics(
#if DEBUG
        double wrappingWidth,
#endif
        int length,
        double width,
        double height,
        double baseline,
        bool hasInlineObjects,
        TextLineBreak textLineBreak)
    {
#if DEBUG
        WrappingWidth = wrappingWidth;
#endif
        _start = 0;
        _width = width;
        Height = height;
        Baseline = baseline;
        TextLineBreak = textLineBreak;

        _packedData = ((uint)length & LengthMask) | (hasInlineObjects ? HasInlineObjectsMask : 0);
    }

    internal LineMetrics(LineMetrics source, double start, double width)
    {
#if DEBUG
        WrappingWidth = source.WrappingWidth;
#endif
        _start = start;
        _width = width;

        Height = source.Height;
        Baseline = source.Baseline;
        TextLineBreak = source.TextLineBreak;

        _packedData = source._packedData | HasBeenUpdatedMask;
    }

    internal LineMetrics Dispose(bool returnUpdatedMetrics)
    {
        if (TextLineBreak != null)
        {
            TextLineBreak.Dispose();
            if (returnUpdatedMetrics)
                return new LineMetrics(
#if DEBUG
                    WrappingWidth,
#endif
                    Length,
                    _width,
                    Height,
                    Baseline,
                    HasInlineObjects,
                    null);
        }

        return this;
    }


#if DEBUG
    internal double WrappingWidth { get; }

#endif

    internal int Length => (int)(_packedData & LengthMask);
    private readonly uint _packedData;

    internal double Width
    {
        get
        {
            Debug.Assert((_packedData & HasBeenUpdatedMask) != 0);
            return _width;
        }
    }

    private readonly double _width;

    internal double Height { get; }

    internal double Start
    {
        get
        {
            Debug.Assert((_packedData & HasBeenUpdatedMask) != 0);
            return _start;
        }
    }

    private readonly double _start;

    internal double Baseline { get; }

    internal bool HasInlineObjects => (_packedData & HasInlineObjectsMask) != 0;

    internal TextLineBreak TextLineBreak { get; }

    private static readonly uint HasBeenUpdatedMask = 0x40000000;
    private static readonly uint LengthMask = 0x3FFFFFFF;
    private static readonly uint HasInlineObjectsMask = 0x80000000;
}