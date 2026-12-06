// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Typeface metrics of a composite font
//
//


using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using MS.Internal.FontFace;
// for XmlLanguage


namespace MS.Internal.Shaping;

internal class CompositeTypefaceMetrics : ITypefaceMetrics
{
    // the following figures are collected from observation of 'Times New Roman'
    // at 72 pt in MS-Word. [wchao, 5/26/2003]

    // The following Offsets are offsets from baseline. Negative means below the baseline. 
    private const double UnderlineOffsetDefaultInEm = -0.15625;
    private const double UnderlineSizeDefaultInEm = -UnderlineOffsetDefaultInEm / 2;
    private const double StrikethroughOffsetDefaultInEm = 0.3125;
    private const double StrikethroughSizeDefaultInEm = UnderlineSizeDefaultInEm;
    private const double CapsHeightDefaultInEm = 1;
    private const double XHeightDefaultInEm = 0.671875;
    private readonly FontStretch _stretch;
    private readonly FontStyle _style;
    private readonly FontWeight _weight;


    internal CompositeTypefaceMetrics(
        double underlinePosition,
        double underlineThickness,
        double strikethroughPosition,
        double strikethroughThickness,
        double capsHeight,
        double xHeight,
        FontStyle style,
        FontWeight weight,
        FontStretch stretch
    )
    {
        UnderlinePosition = underlinePosition != 0 ? underlinePosition : UnderlineOffsetDefaultInEm;
        UnderlineThickness = underlineThickness > 0 ? underlineThickness : UnderlineSizeDefaultInEm;
        StrikethroughPosition = strikethroughPosition != 0 ? strikethroughPosition : StrikethroughOffsetDefaultInEm;
        StrikethroughThickness = strikethroughThickness > 0 ? strikethroughThickness : StrikethroughSizeDefaultInEm;
        CapsHeight = capsHeight > 0 ? capsHeight : CapsHeightDefaultInEm;
        XHeight = xHeight > 0 ? xHeight : XHeightDefaultInEm;
        _style = style;
        _weight = weight;
        _stretch = stretch;
    }


    internal CompositeTypefaceMetrics()
        : this(
            UnderlineOffsetDefaultInEm,
            UnderlineSizeDefaultInEm,
            StrikethroughOffsetDefaultInEm,
            StrikethroughSizeDefaultInEm,
            CapsHeightDefaultInEm,
            XHeightDefaultInEm,
            FontStyles.Normal,
            FontWeights.Regular,
            FontStretches.Normal
        )
    {
    }

    public double XHeight { get; }


    public double CapsHeight { get; }


    public double UnderlinePosition { get; }


    public double UnderlineThickness { get; }


    public double StrikethroughPosition { get; }


    public double StrikethroughThickness { get; }


    public bool Symbol => false;

    public StyleSimulations StyleSimulations => StyleSimulations.None;

    public IDictionary<XmlLanguage, string> AdjustedFaceNames =>
        FontDifferentiator.ConstructFaceNamesByStyleWeightStretch(_style, _weight, _stretch);
}