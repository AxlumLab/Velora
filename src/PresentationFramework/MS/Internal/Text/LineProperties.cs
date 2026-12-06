// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: Text line properties provider. 
//


using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media.TextFormatting;
using MS.Internal.PtsHost;

// TextParagraph

namespace MS.Internal.Text;

internal class LineProperties : TextParagraphProperties
{
    private readonly TextRunProperties _defaultTextProperties; // Line's default text properties.

    private readonly FlowDirection _flowDirection;
    private readonly double _lineHeight;
    private readonly TextMarkerProperties _markerProperties; // Marker properties
    private readonly double _textIndent;
    private readonly TextWrapping _textWrapping;
    private FirstLineProperties _firstLineProperties; // Local cache for first line properties.


    internal LineProperties(
        DependencyObject element,
        DependencyObject contentHost,
        TextProperties defaultTextProperties,
        MarkerProperties markerProperties)
        : this(element, contentHost, defaultTextProperties, markerProperties,
            (TextAlignment)element.GetValue(Block.TextAlignmentProperty))
    {
    }

    internal LineProperties(
        DependencyObject element,
        DependencyObject contentHost,
        TextProperties defaultTextProperties,
        MarkerProperties markerProperties,
        TextAlignment textAlignment)
    {
        _defaultTextProperties = defaultTextProperties;
        _markerProperties = markerProperties?.GetTextMarkerProperties(this);

        _flowDirection = (FlowDirection)element.GetValue(Block.FlowDirectionProperty);
        TextAlignmentInternal = textAlignment;
        _lineHeight = (double)element.GetValue(Block.LineHeightProperty);
        _textIndent = (double)element.GetValue(Paragraph.TextIndentProperty);
        LineStackingStrategy = (LineStackingStrategy)element.GetValue(Block.LineStackingStrategyProperty);

        _textWrapping = TextWrapping.Wrap;
        TextTrimming = TextTrimming.None;

        if (contentHost is TextBlock or ITextBoxViewHost)
        {
            // NB: we intentially don't try to find the "PropertyOwner" of
            // a FlowDocument here.  TextWrapping has a hard-coded
            // value SetValue'd when a FlowDocument is hosted by a TextBoxBase.
            _textWrapping = (TextWrapping)contentHost.GetValue(TextBlock.TextWrappingProperty);
            TextTrimming = (TextTrimming)contentHost.GetValue(TextBlock.TextTrimmingProperty);
        }
        else if (contentHost is FlowDocument)
        {
            _textWrapping = ((FlowDocument)contentHost).TextWrapping;
        }
    }


    public override FlowDirection FlowDirection => _flowDirection;

    public override TextAlignment TextAlignment => IgnoreTextAlignment ? TextAlignment.Left : TextAlignmentInternal;

    public override double LineHeight
    {
        get
        {
            if (LineStackingStrategy == LineStackingStrategy.BlockLineHeight && !double.IsNaN(_lineHeight))
                return _lineHeight;
            return 0.0;
        }
    }

    public override bool FirstLineInParagraph => false;

    public override TextRunProperties DefaultTextRunProperties => _defaultTextProperties;

    public override TextDecorationCollection TextDecorations => _defaultTextProperties.TextDecorations;

    public override TextWrapping TextWrapping => _textWrapping;

    public override TextMarkerProperties TextMarkerProperties => _markerProperties;

    public override double Indent => 0.0;

    internal TextAlignment TextAlignmentInternal { get; }

    internal bool IgnoreTextAlignment { get; set; }

    internal LineStackingStrategy LineStackingStrategy { get; }

    internal TextTrimming TextTrimming { get; }

    internal bool HasFirstLineProperties => _markerProperties != null || !DoubleUtil.IsZero(_textIndent);

    internal TextParagraphProperties FirstLineProps
    {
        get
        {
            _firstLineProperties ??= new FirstLineProperties(this);
            return _firstLineProperties;
        }
    }

    internal double CalcLineAdvanceForTextParagraph(TextParagraph textParagraph, int dcp, double lineAdvance)
    {
        if (!double.IsNaN(_lineHeight))
            switch (LineStackingStrategy)
            {
                case LineStackingStrategy.BlockLineHeight:
                    lineAdvance = _lineHeight;
                    break;

                case LineStackingStrategy.MaxHeight:
                default:
                    if (dcp == 0 && textParagraph.HasFiguresOrFloaters() &&
                        textParagraph.GetLastDcpAttachedObjectBeforeLine(0) +
                        textParagraph.ParagraphStartCharacterPosition
                        == textParagraph.ParagraphEndCharacterPosition)
                        // The Paragraph element contains only figures and floaters and has LineHeight set. In this case LineHeight
                        // should be respected
                        lineAdvance = _lineHeight;
                    else
                        lineAdvance = Math.Max(lineAdvance, _lineHeight);
                    break;
                //    case LineStackingStrategy.InlineLineHeight:
                //        // Inline uses the height of the line just processed.
                //        break;
                //    case LineStackingStrategy.GridHeight:
                //        lineAdvance = (((TextDpi.ToTextDpi(lineAdvance) - 1) / TextDpi.ToTextDpi(_lineHeight)) + 1) * _lineHeight;
                //        break;
                //}
            }

        return lineAdvance;
    }

    internal double CalcLineAdvance(double lineAdvance)
    {
        // We support MaxHeight and BlockLineHeight stacking strategies
        if (!double.IsNaN(_lineHeight))
            lineAdvance = LineStackingStrategy switch
            {
                LineStackingStrategy.BlockLineHeight => _lineHeight,
                _ => Math.Max(lineAdvance, _lineHeight)
            };

        return lineAdvance;
    }

    internal TextParagraphProperties GetParaEllipsisLineProps(bool firstLine)
    {
        return new ParaEllipsisLineProperties(firstLine ? FirstLineProps : this);
    }

    private sealed class FirstLineProperties : TextParagraphProperties
    {
        private readonly LineProperties _lp;


        internal FirstLineProperties(LineProperties lp)
        {
            _lp = lp;
            // properly set the local copy of hyphenator accordingly.
            Hyphenator = lp.Hyphenator;
        }


        public override FlowDirection FlowDirection => _lp.FlowDirection;

        public override TextAlignment TextAlignment => _lp.TextAlignment;

        public override double LineHeight => _lp.LineHeight;

        public override bool FirstLineInParagraph => true;

        public override TextRunProperties DefaultTextRunProperties => _lp.DefaultTextRunProperties;

        public override TextDecorationCollection TextDecorations => _lp.TextDecorations;

        public override TextWrapping TextWrapping => _lp.TextWrapping;

        public override TextMarkerProperties TextMarkerProperties => _lp.TextMarkerProperties;

        public override double Indent => _lp._textIndent;
    }

    private sealed class ParaEllipsisLineProperties : TextParagraphProperties
    {
        private readonly TextParagraphProperties _lp;


        internal ParaEllipsisLineProperties(TextParagraphProperties lp)
        {
            _lp = lp;
        }


        public override FlowDirection FlowDirection => _lp.FlowDirection;

        public override TextAlignment TextAlignment => _lp.TextAlignment;

        public override double LineHeight => _lp.LineHeight;

        public override bool FirstLineInParagraph => _lp.FirstLineInParagraph;

        public override bool AlwaysCollapsible => _lp.AlwaysCollapsible;

        public override TextRunProperties DefaultTextRunProperties => _lp.DefaultTextRunProperties;

        public override TextDecorationCollection TextDecorations => _lp.TextDecorations;

        public override TextWrapping TextWrapping => TextWrapping.NoWrap;

        public override TextMarkerProperties TextMarkerProperties => _lp.TextMarkerProperties;

        public override double Indent => _lp.Indent;
    }
}