// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media.TextFormatting;
using MS.Internal.Documents;
using MS.Internal.PtsHost.UnsafeNativeMethods;
using MS.Internal.Text;

namespace MS.Internal.PtsHost;

internal sealed class OptimalTextSource : LineBase
{
    private readonly int _cpPara;

    private readonly int _durTrack;


    private readonly TextFormatterHost _host;

    private readonly TextRunCache _runCache;


    internal OptimalTextSource(TextFormatterHost host, int cpPara, int durTrack, TextParaClient paraClient,
        TextRunCache runCache) : base(paraClient)
    {
        _host = host;
        _durTrack = durTrack;
        _runCache = runCache;
        _cpPara = cpPara;
    }


    public override void Dispose()
    {
        base.Dispose();
    }


    internal override TextRun GetTextRun(int dcp)
    {
        TextRun run = null;
        ITextContainer textContainer = _paraClient.Paragraph.StructuralCache.TextContainer;
        var position = textContainer.CreateStaticPointerAtOffset(_cpPara + dcp);

        switch (position.GetPointerContext(LogicalDirection.Forward))
        {
            case TextPointerContext.Text:
                run = HandleText(position);
                break;

            case TextPointerContext.ElementStart:
                run = HandleElementStartEdge(position);
                break;

            case TextPointerContext.ElementEnd:
                run = HandleElementEndEdge(position);
                break;

            case TextPointerContext.EmbeddedElement:
                run = HandleEmbeddedObject(dcp, position);
                break;

            case TextPointerContext.None:
                run = new ParagraphBreakRun(_syntheticCharacterLength, PTS.FSFLRES.fsflrEndOfParagraph);
                break;
        }

        Invariant.Assert(run != null, "TextRun has not been created.");
        Invariant.Assert(run.Length > 0, "TextRun has to have positive length.");

        return run;
    }

    internal override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int dcp)
    {
        // Parameter validation
        Invariant.Assert(dcp >= 0);

        var nonTextLength = 0;
        var precedingText = CharacterBufferRange.Empty;
        CultureInfo culture = null;

        if (dcp > 0)
        {
            // Create TextPointer at dcp, and pointer at paragraph start to compare
            var startPosition =
                TextContainerHelper.GetTextPointerFromCP(_paraClient.Paragraph.StructuralCache.TextContainer, _cpPara,
                    LogicalDirection.Forward);
            var position = TextContainerHelper.GetTextPointerFromCP(_paraClient.Paragraph.StructuralCache.TextContainer,
                _cpPara + dcp, LogicalDirection.Forward);

            // Move backward until we find a position at the end of a text run, or reach start of TextContainer
            while (position.GetPointerContext(LogicalDirection.Backward) != TextPointerContext.Text &&
                   position.CompareTo(startPosition) != 0)
            {
                position.MoveByOffset(-1);
                nonTextLength++;
            }


            // Return text in run. If it is at start of TextContainer this will return an empty string
            var precedingTextString = position.GetTextInRun(LogicalDirection.Backward);
            precedingText = new CharacterBufferRange(precedingTextString, 0, precedingTextString.Length);


            var pointer = position.CreateStaticPointer();
            var element = pointer.Parent ?? _paraClient.Paragraph.Element;
            culture = DynamicPropertyReader.GetCultureInfo(element);
        }

        return new TextSpan<CultureSpecificCharacterBufferRange>(
            nonTextLength + precedingText.Length,
            new CultureSpecificCharacterBufferRange(culture, precedingText)
        );
    }

    internal override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int dcp)
    {
        // Text effect index is an index relative to the start of the Text Container.
        // To convert a text source index to text effect index, we first convert the dcp into text pointer
        // and call GetDistance() from the start of the text container.
        var position = TextContainerHelper.GetTextPointerFromCP(_paraClient.Paragraph.StructuralCache.TextContainer,
            _cpPara + dcp, LogicalDirection.Forward);
        return position.TextContainer.Start.GetOffsetToPosition(position);
    }


    internal PTS.FSFLRES GetFormatResultForBreakpoint(int dcp, TextBreakpoint textBreakpoint)
    {
        var dcpRun = 0;
        var formatResult = PTS.FSFLRES.fsflrOutOfSpace;

        foreach (var textSpan in _runCache.GetTextRunSpans())
        {
            var run = textSpan.Value;


            if (run != null && dcpRun + run.Length >= dcp + textBreakpoint.Length)
            {
                if (run is ParagraphBreakRun)
                    formatResult = ((ParagraphBreakRun)run).BreakReason;
                else if (run is LineBreakRun) formatResult = ((LineBreakRun)run).BreakReason;
                break;
            }

            dcpRun += textSpan.Length;
        }

        return formatResult;
    }

    internal Size MeasureChild(InlineObjectRun inlineObject)
    {
        // Always measure at infinity for bottomless, consistent constraint.
        var pageHeight = _paraClient.Paragraph.StructuralCache.CurrentFormatContext.DocumentPageSize.Height;
        if (!_paraClient.Paragraph.StructuralCache.CurrentFormatContext.FinitePage)
            pageHeight = double.PositiveInfinity;

        return inlineObject.UIElementIsland.DoLayout(new Size(TextDpi.FromTextDpi(_durTrack), pageHeight), true, true);
    }
}