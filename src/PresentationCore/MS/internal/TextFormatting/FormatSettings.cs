// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Settings to format text
//
//


using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace MS.Internal.TextFormatting;

internal sealed class FormatSettings
{
    private readonly TextRunCacheImp _runCache; // run cache owned by client


    internal FormatSettings(
        TextFormatterImp formatter,
        TextSource textSource,
        TextRunCacheImp runCache,
        ParaProp pap,
        TextLineBreak previousLineBreak,
        bool isSingleLineFormatting,
        TextFormattingMode textFormattingMode,
        bool isSideways
    )
    {
        IsSideways = isSideways;
        TextFormattingMode = textFormattingMode;
        Formatter = formatter;
        TextSource = textSource;
        _runCache = runCache;
        Pap = pap;
        DigitState = new DigitState();
        PreviousLineBreak = previousLineBreak;
        MaxLineWidth = Constants.IdealInfiniteWidth;

        if (isSingleLineFormatting)
            // Apply text indent on each line in single line mode
            TextIndent = Pap.Indent;
    }

    internal TextFormattingMode TextFormattingMode { get; }

    internal bool IsSideways { get; }

    internal TextFormatterImp Formatter { get; }


    internal TextSource TextSource { get; }


    internal TextLineBreak PreviousLineBreak { get; private set; }


    internal ParaProp Pap { get; }

    internal int MaxLineWidth { get; private set; }


    internal DigitState DigitState { get; private set; }


    internal int TextIndent { get; private set; }

    internal void UpdateSettingsForCurrentLine(
        int maxLineWidth,
        TextLineBreak previousLineBreak,
        bool isFirstLineInPara
    )
    {
        PreviousLineBreak = previousLineBreak;
        DigitState = new DigitState(); // reset digit state
        MaxLineWidth = Math.Max(maxLineWidth, 0);

        if (isFirstLineInPara)
            TextIndent = Pap.Indent;
        else
            // Do not apply text indentation to all but the first line in para
            TextIndent = 0;
    }


    internal int GetFormatWidth(int finiteFormatWidth)
    {
        // LS does not support no wrap, for such case, we would need to
        // simulate formatting a line within an infinite paragraph width
        // while still keeping the last legit boundary for trimming purpose.
        return Pap.Wrap ? finiteFormatWidth : Constants.IdealInfiniteWidth;
    }


    internal int GetFiniteFormatWidth(int paragraphWidth)
    {
        // indent is part of our text line but not of LS line
        // paragraph width == 0 means format width is unlimited
        var formatWidth = paragraphWidth <= 0 ? Constants.IdealInfiniteWidth : paragraphWidth;
        formatWidth -= Pap.ParagraphIndent;

        // sanitize the format width value before passing to LS
        formatWidth = Math.Max(formatWidth, 0);
        formatWidth = Math.Min(formatWidth, Constants.IdealInfiniteWidth);
        return formatWidth;
    }

    internal CharacterBufferRange FetchTextRun(
        int cpFetch,
        int cpFirst,
        out TextRun textRun,
        out int runLength
    )
    {
        textRun = _runCache.FetchTextRun(this, cpFetch, cpFirst, out var offsetToFirstCp, out runLength);

        CharacterBufferRange charString;

        switch (TextRunInfo.GetRunType(textRun))
        {
            case Plsrun.Text:
            {
                var charBufferRef = textRun.CharacterBufferReference;

                charString = new CharacterBufferRange(
                    charBufferRef.CharacterBuffer,
                    charBufferRef.OffsetToFirstChar + offsetToFirstCp,
                    runLength
                );

                break;
            }

            case Plsrun.InlineObject:
                Debug.Assert(offsetToFirstCp == 0);
                unsafe
                {
                    charString = new CharacterBufferRange((char*)TextStore.PwchObjectReplacement, 1);
                }

                break;

            case Plsrun.LineBreak:
                Debug.Assert(offsetToFirstCp == 0);
                unsafe
                {
                    //
                    // Line break is to be represented as "Line Separator" such that 
                    // it doesn't terminate the optimal paragraph formatting session, but still breaks the line
                    // unambiguously. 
                    //
                    charString = new CharacterBufferRange((char*)TextStore.PwchLineSeparator, 1);
                }

                break;

            case Plsrun.ParaBreak:
                Debug.Assert(offsetToFirstCp == 0);
                unsafe
                {
                    // 
                    // Paragraph break is special as it also terminates the paragraph. 
                    // It should be represented as "Paragraph Separator" such that it will be correctly handled
                    // in Bidi and Optimal paragraph formatting.
                    //
                    charString = new CharacterBufferRange((char*)TextStore.PwchParaSeparator, 1);
                }

                break;

            case Plsrun.Hidden:
                unsafe
                {
                    charString = new CharacterBufferRange((char*)TextStore.PwchHidden, 1);
                }

                break;

            default:
                charString = CharacterBufferRange.Empty;
                break;
        }

        return charString;
    }


    internal TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int cpLimit)
    {
        return _runCache.GetPrecedingText(TextSource, cpLimit);
    }
}