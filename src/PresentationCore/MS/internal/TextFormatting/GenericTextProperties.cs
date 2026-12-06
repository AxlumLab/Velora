// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//+-----------------------------------------------------------------------
//
//
//
//  Contents:  Generic implementation of TextFormatter abstract classes
//
//

using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace MS.Internal.TextFormatting;

internal sealed class GenericTextRunProperties : TextRunProperties
{
    public GenericTextRunProperties(
        Typeface typeface,
        double size,
        double hintingSize,
        double pixelsPerDip,
        TextDecorationCollection textDecorations,
        Brush foregroundBrush,
        Brush backgroundBrush,
        BaselineAlignment baselineAlignment,
        CultureInfo culture,
        NumberSubstitution substitution
    )
    {
        Typeface = typeface;
        FontRenderingEmSize = size;
        FontHintingEmSize = hintingSize;
        TextDecorations = textDecorations;
        ForegroundBrush = foregroundBrush;
        BackgroundBrush = backgroundBrush;
        BaselineAlignment = baselineAlignment;
        CultureInfo = culture;
        NumberSubstitution = substitution;
        PixelsPerDip = pixelsPerDip;
    }


    public override Typeface Typeface { get; }


    public override double FontRenderingEmSize { get; }


    public override double FontHintingEmSize { get; }


    public override TextDecorationCollection TextDecorations { get; }

    public override Brush ForegroundBrush { get; }


    public override Brush BackgroundBrush { get; }


    public override BaselineAlignment BaselineAlignment { get; }


    public override CultureInfo CultureInfo { get; }

    public override TextRunTypographyProperties TypographyProperties => null;

    public override TextEffectCollection TextEffects => null;


    public override NumberSubstitution NumberSubstitution { get; }

    public override int GetHashCode()
    {
        return
            Typeface.GetHashCode()
            ^ FontRenderingEmSize.GetHashCode()
            ^ FontHintingEmSize.GetHashCode()
            ^ (ForegroundBrush == null ? 0 : ForegroundBrush.GetHashCode())
            ^ (BackgroundBrush == null ? 0 : BackgroundBrush.GetHashCode())
            ^ (TextDecorations == null ? 0 : TextDecorations.GetHashCode())
            ^ ((int)BaselineAlignment << 3)
            ^ (CultureInfo.GetHashCode() << 6)
            ^ (NumberSubstitution == null ? 0 : NumberSubstitution.GetHashCode());
    }


    public override bool Equals(object o)
    {
        if (o is null or not TextRunProperties) return false;

        var textRunProperties = (TextRunProperties)o;

        return
            FontRenderingEmSize == textRunProperties.FontRenderingEmSize
            && FontHintingEmSize == textRunProperties.FontHintingEmSize
            && CultureInfo == textRunProperties.CultureInfo
            && Typeface.Equals(textRunProperties.Typeface)
            && (TextDecorations == null
                ? textRunProperties.TextDecorations == null
                : TextDecorations.ValueEquals(textRunProperties.TextDecorations))
            && BaselineAlignment == textRunProperties.BaselineAlignment
            && (ForegroundBrush == null
                ? textRunProperties.ForegroundBrush == null
                : ForegroundBrush.Equals(textRunProperties.ForegroundBrush))
            && (BackgroundBrush == null
                ? textRunProperties.BackgroundBrush == null
                : BackgroundBrush.Equals(textRunProperties.BackgroundBrush))
            && (NumberSubstitution == null
                ? textRunProperties.NumberSubstitution == null
                : NumberSubstitution.Equals(textRunProperties.NumberSubstitution));
    }
}

internal sealed class GenericTextParagraphProperties : TextParagraphProperties
{
    private FlowDirection _flowDirection;
    private double _lineHeight;
    private TextAlignment _textAlignment;
    private TextWrapping _textWrap;

    public GenericTextParagraphProperties(
        FlowDirection flowDirection,
        TextAlignment textAlignment,
        bool firstLineInParagraph,
        bool alwaysCollapsible,
        TextRunProperties defaultTextRunProperties,
        TextWrapping textWrap,
        double lineHeight,
        double indent
    )
    {
        _flowDirection = flowDirection;
        _textAlignment = textAlignment;
        FirstLineInParagraph = firstLineInParagraph;
        AlwaysCollapsible = alwaysCollapsible;
        DefaultTextRunProperties = defaultTextRunProperties;
        _textWrap = textWrap;
        _lineHeight = lineHeight;
        Indent = indent;
    }

    public GenericTextParagraphProperties(TextParagraphProperties textParagraphProperties)
    {
        _flowDirection = textParagraphProperties.FlowDirection;
        DefaultTextRunProperties = textParagraphProperties.DefaultTextRunProperties;
        _textAlignment = textParagraphProperties.TextAlignment;
        _lineHeight = textParagraphProperties.LineHeight;
        FirstLineInParagraph = textParagraphProperties.FirstLineInParagraph;
        AlwaysCollapsible = textParagraphProperties.AlwaysCollapsible;
        _textWrap = textParagraphProperties.TextWrapping;
        Indent = textParagraphProperties.Indent;
    }


    public override FlowDirection FlowDirection => _flowDirection;


    public override TextAlignment TextAlignment => _textAlignment;


    public override double LineHeight => _lineHeight;


    public override bool FirstLineInParagraph { get; }


    public override bool AlwaysCollapsible { get; }


    public override TextRunProperties DefaultTextRunProperties { get; }


    public override TextWrapping TextWrapping => _textWrap;


    public override TextMarkerProperties TextMarkerProperties => null;


    public override double Indent { get; }

    internal void SetFlowDirection(FlowDirection flowDirection)
    {
        _flowDirection = flowDirection;
    }


    internal void SetTextAlignment(TextAlignment textAlignment)
    {
        _textAlignment = textAlignment;
    }


    internal void SetLineHeight(double lineHeight)
    {
        _lineHeight = lineHeight;
    }

    internal void SetTextWrapping(TextWrapping textWrap)
    {
        _textWrap = textWrap;
    }
}