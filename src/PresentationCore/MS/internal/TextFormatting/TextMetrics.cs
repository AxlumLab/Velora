// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows;
using System.Windows.Media.TextFormatting;

namespace MS.Internal.TextFormatting;

internal partial struct TextMetrics : ITextMetrics
{
    private TextFormatterImp _formatter; // text formatter formatting this metrics
    private int _lscpLim; // number of LSCP in the line (for boundary condition handling)
    private int _cchLength; // actual character count    
    private int _cchDepend; // number of chars after linebreak that triggers reformatting this line
    private int _height; // line height
    private int _textHeight; // measured height of text within the line
    private int _baselineOffset; // offset from top of line height to baseline    
    private int _textAscent; // offset from top of text height to baseline
    private int _textStart; // distance from LS origin to text start
    private int _textWidth; // text start to end
    private int _textWidthAtTrailing; // text start to end excluding trailing whitespaces    
    private int _paragraphToText; // paragraph start to text start
    private LSRun _lastRun; // Last Text LSRun
    private double _pixelsPerDip; // PixelsPerDip

    internal unsafe void Compute(
        FullTextState fullText,
        int firstCharIndex,
        int paragraphWidth,
        FormattedTextSymbols collapsingSymbol,
        ref LsLineWidths lineWidths,
        LsLInfo* plsLineInfo
    )
    {
        _formatter = fullText.Formatter;
        var store = fullText.TextStore;

        _pixelsPerDip = store.Settings.TextSource.PixelsPerDip;
        // obtain position of important distances
        _textStart = lineWidths.upStartMainText;
        _textWidthAtTrailing = lineWidths.upStartTrailing;
        _textWidth = lineWidths.upLimLine;

        // append line end collapsing symbol if any
        if (collapsingSymbol != null) AppendCollapsingSymbolWidth(TextFormatterImp.RealToIdeal(collapsingSymbol.Width));

        // make all widths relative to text start
        _textWidth -= _textStart;
        _textWidthAtTrailing -= _textStart;

        // keep the newline character count if any
        NewlineLength = store.CchEol;

        // count text and dependant characters
        _lscpLim = plsLineInfo->cpLimToContinue;
        _lastRun = fullText.CountText(_lscpLim, firstCharIndex, out _cchLength);

        Debug.Assert(_cchLength > 0);

        if (plsLineInfo->endr is not LsEndRes.endrEndPara
            and not LsEndRes.endrSoftCR)
        {
            // endrEndPara denotes that the line ends at paragraph end. It is a result of submitting Paragraph Separator to LS.
            // endrSoftCR denotes end of line but not end of paragraph. This is a result of submitting Line Separator to LS.
            NewlineLength = 0;

            if (plsLineInfo->dcpDepend >= 0)
            {
                // According to SergeyGe [2/16/2006], dcpDepend reported from LS cannot made precise when considering
                // the line ending with hyphenation - this is because LS does not have the knowledge about the amount 
                // of text, after the hyphenation point, being examined by its client during the process of finding
                // the right place to hyphenate. LS client must therefore take into account the number of lookahead 
                // LSCP examined by hyphenator when computing the correct dcpDepend for the line. In our implementation
                // it would just mean we take the max of the two values. 
                var lscpFirstIndependence = Math.Max(
                    plsLineInfo->cpLimToContinue + plsLineInfo->dcpDepend,
                    fullText.LscpHyphenationLookAhead
                );

                fullText.CountText(lscpFirstIndependence, firstCharIndex, out _cchDepend);
                _cchDepend -= _cchLength;
            }
        }

        var pap = store.Pap;

        if (_height <= 0)
        {
            // if height has not been settled, 
            // calculate line height and baseline offset
            if (pap.LineHeight > 0)
            {
                // Host specifies line height, honor it.
                _height = pap.LineHeight;
                _baselineOffset = (int)Math.Round(
                    _height
                    * pap.DefaultTypeface.Baseline(pap.EmSize, Constants.DefaultIdealToReal, _pixelsPerDip,
                        fullText.TextFormattingMode)
                    / pap.DefaultTypeface.LineSpacing(pap.EmSize, Constants.DefaultIdealToReal, _pixelsPerDip,
                        fullText.TextFormattingMode)
                );
            }

            if (plsLineInfo->dvrMultiLineHeight == int.MaxValue)
            {
                // Line is empty so text height and text baseline are based on the default typeface;
                // it doesn't make sense even for an emtpy line to have zero text height
                _textAscent = (int)Math.Round(pap.DefaultTypeface.Baseline(pap.EmSize, Constants.DefaultIdealToReal,
                    _pixelsPerDip, fullText.TextFormattingMode));
                _textHeight = (int)Math.Round(pap.DefaultTypeface.LineSpacing(pap.EmSize, Constants.DefaultIdealToReal,
                    _pixelsPerDip, fullText.TextFormattingMode));
            }
            else
            {
                _textAscent = plsLineInfo->dvrAscent;
                _textHeight = _textAscent + plsLineInfo->dvrDescent;

                if (fullText.VerticalAdjust)
                    // Line requires vertical repositioning of text runs
                    store.AdjustRunsVerticalOffset(
                        plsLineInfo->cpLimToContinue - firstCharIndex,
                        _height,
                        _baselineOffset,
                        out _textHeight,
                        out _textAscent
                    );
            }

            // if the client hasn't specified a line height then the line height and baseline
            // are the same as the text height and text baseline
            if (_height <= 0)
            {
                _height = _textHeight;
                _baselineOffset = _textAscent;
            }
        }

        // Text alignment aligns the line to correspondent paragraph alignment start edge
        _paragraphToText = pap.Align switch
        {
            TextAlignment.Right => paragraphWidth - _textWidthAtTrailing, // alignment rule: 
            //   "The sum of paragraph start to line start and line width is equal to paragraph width"
            //
            //        PTL + LW = PW
            //        (PTT - LTT) + (LTT + TW) = PW
            // (thus) PTT = PW - TW
            TextAlignment.Center => (int)Math.Round((paragraphWidth + _textStart - _textWidthAtTrailing) *
                                                    0.5), // alignment rule: 
            //   "The sum of paragraph start to line start and half the line width is equal to half the paragraph width"
            //
            //        PTL + 0.5*LW = 0.5*PW
            //        (PTT - LTT) + 0.5*(LTT + TW) = 0.5*PW
            // (thus) PTT = 0.5 * (PW + LTT - TW)
            _ => pap.ParagraphIndent + _textStart // alignment rule: 
            //   "Paragraph start to line start is paragraph indent"
            //
            //        PTL = PI
            //        PTT - LTT = PI
            // (thus) PTT = PI + LTT
        };
    }

    internal TextLineBreak GetTextLineBreak(IntPtr ploline)
    {
        var pbreakrec = IntPtr.Zero;

        if (ploline != IntPtr.Zero)
        {
            var lserr = UnsafeNativeMethods.LoAcquireBreakRecord(ploline, out pbreakrec);

            if (lserr != LsErr.None)
                TextFormatterContext.ThrowExceptionFromLsError(SR.Format(SR.AcquireBreakRecordFailure, lserr), lserr);
        }

        if (_lastRun != null
            && _lastRun.TextModifierScope != null
            && _lastRun.TextRun is not TextEndOfParagraph)
            return new TextLineBreak(
                _lastRun.TextModifierScope,
                pbreakrec
            );
        return pbreakrec != IntPtr.Zero ? new TextLineBreak(null, pbreakrec) : null;
    }


    private void AppendCollapsingSymbolWidth(
        int symbolIdealWidth
    )
    {
        _textWidth += symbolIdealWidth;
        _textWidthAtTrailing += symbolIdealWidth;
    }


    public int Length => _cchLength;


    public int DependentLength => _cchDepend;


    public int NewlineLength { get; private set; }


    public double Start => _formatter.IdealToReal(_paragraphToText - _textStart, _pixelsPerDip);


    public double Width => _formatter.IdealToReal(_textWidthAtTrailing + _textStart, _pixelsPerDip);


    public double WidthIncludingTrailingWhitespace => _formatter.IdealToReal(_textWidth + _textStart, _pixelsPerDip);


    public double Height => _formatter.IdealToReal(_height, _pixelsPerDip);


    public double TextHeight => _formatter.IdealToReal(_textHeight, _pixelsPerDip);


    public double Baseline => _formatter.IdealToReal(_baselineOffset, _pixelsPerDip);


    public double TextBaseline => _formatter.IdealToReal(_textAscent, _pixelsPerDip);


    public double MarkerBaseline => Baseline;


    public double MarkerHeight => Height;
}