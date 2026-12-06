// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace MS.Internal.TextFormatting;

internal sealed class FullTextState
{
    private const int MinCchWordToHyphenate = 7;
    private StatusFlags _statusFlags; // status flags


    private FullTextState(
        TextStore store,
        TextStore markerStore,
        bool isSideways
    )
    {
        IsSideways = isSideways;
        TextStore = store;
        TextMarkerStore = markerStore;
    }


    internal int CpMeasured { get; set; }


    internal int LscpHyphenationLookAhead { get; private set; }

    internal TextFormattingMode TextFormattingMode => Formatter.TextFormattingMode;

    internal bool IsSideways { get; }


    internal bool VerticalAdjust
    {
        get => (_statusFlags & StatusFlags.VerticalAdjust) != 0;
        set
        {
            if (value)
                _statusFlags |= StatusFlags.VerticalAdjust;
            else
                _statusFlags &= ~StatusFlags.VerticalAdjust;
        }
    }


    internal bool ForceWrap
    {
        get => (_statusFlags & StatusFlags.ForceWrap) != 0;
        set
        {
            if (value)
                _statusFlags |= StatusFlags.ForceWrap;
            else
                _statusFlags &= ~StatusFlags.ForceWrap;
        }
    }


    internal bool KeepState => (_statusFlags & StatusFlags.KeepState) != 0;


    internal TextStore TextStore { get; }


    internal TextStore TextMarkerStore { get; }


    internal TextFormatterImp Formatter => TextStore.Settings.Formatter;


    internal int FormatWidth => TextStore.FormatWidth;


    internal static FullTextState Create(
        FormatSettings settings,
        int cpFirst,
        int finiteFormatWidth
    )
    {
        // prepare text stores
        TextStore store = new(
            settings,
            cpFirst,
            0,
            settings.GetFormatWidth(finiteFormatWidth)
        );

        var pap = settings.Pap;
        TextStore markerStore = null;

        if (pap.FirstLineInParagraph
            && pap.TextMarkerProperties != null
            && pap.TextMarkerProperties.TextSource != null)
            // create text store specifically for marker
            markerStore = new TextStore(
                // create specialized settings for marker store e.g. with marker text source
                new FormatSettings(
                    settings.Formatter,
                    pap.TextMarkerProperties.TextSource,
                    new TextRunCacheImp(), // no cross-call run cache available for marker store
                    pap, // marker by default use the same paragraph properties
                    null, // not consider previousLineBreak
                    true, // isSingleLineFormatting
                    settings.TextFormattingMode,
                    settings.IsSideways
                ),
                0, // marker store always started with cp == 0
                TextStore.LscpFirstMarker, // first lscp value for marker text
                Constants.IdealInfiniteWidth // formatWidth 
            );

        // construct a new fulltext state object
        return new FullTextState(store, markerStore, settings.IsSideways);
    }

    internal void SetTabs(TextFormatterContext context)
    {
        unsafe
        {
            var pap = TextStore.Pap;
            var settings = TextStore.Settings;

            // set up appropriate tab stops
            var incrementalTab = TextFormatterImp.RealToIdeal(pap.DefaultIncrementalTab);
            var lsTbdCount = pap.Tabs != null ? pap.Tabs.Count : 0;
            LsTbd[] lsTbds;

            if (TextMarkerStore != null)
            {
                if (pap.Tabs != null && pap.Tabs.Count > 0)
                {
                    lsTbdCount = pap.Tabs.Count + 1;
                    lsTbds = new LsTbd[lsTbdCount];
                    lsTbds[0].ur = settings.TextIndent; // marker requires a tab stop at text start position
                    fixed (LsTbd* plsTbds = &lsTbds[1])
                    {
                        CreateLsTbds(pap, plsTbds, lsTbdCount - 1);
                        context.SetTabs(incrementalTab, plsTbds - 1, lsTbdCount);
                    }
                }
                else
                {
                    LsTbd markerRequiredLsTbd = new()
                    {
                        ur = settings.TextIndent // marker requires a tab stop at text start position
                    };
                    context.SetTabs(incrementalTab, &markerRequiredLsTbd, 1);
                }
            }
            else
            {
                if (pap.Tabs != null && pap.Tabs.Count > 0)
                {
                    lsTbds = new LsTbd[lsTbdCount];
                    fixed (LsTbd* plsTbds = &lsTbds[0])
                    {
                        CreateLsTbds(pap, plsTbds, lsTbdCount);
                        context.SetTabs(incrementalTab, plsTbds, lsTbdCount);
                    }
                }
                else
                {
                    // work with only incremental tab
                    context.SetTabs(incrementalTab, null, 0);
                }
            }
        }
    }


    private unsafe void CreateLsTbds(
        ParaProp pap,
        LsTbd* plsTbds,
        int lsTbdCount
    )
    {
        for (var i = 0; i < lsTbdCount; i++)
        {
            var tab = pap.Tabs[i];
            plsTbds[i].lskt = Convert.LsKTabFromTabAlignment(tab.Alignment);
            plsTbds[i].ur = TextFormatterImp.RealToIdeal(tab.Location);

            if (tab.TabLeader != 0)
            {
                // Note: LS does not currently support surrogate character as tab leader and aligning character
                plsTbds[i].wchTabLeader = (char)tab.TabLeader;

                // tab leader requires state at display time for tab leader width fetching
                _statusFlags |= StatusFlags.KeepState;
            }

            plsTbds[i].wchCharTab = (char)tab.AligningCharacter;
        }
    }


    internal int GetMainTextToMarkerIdealDistance()
    {
        if (TextMarkerStore != null)
            return Math.Min(0,
                TextFormatterImp.RealToIdeal(TextMarkerStore.Pap.TextMarkerProperties.Offset) -
                TextStore.Settings.TextIndent);
        return 0;
    }


    internal LSRun CountText(
        int lscpLim,
        int cpFirst,
        out int count
    )
    {
        LSRun lastRun = null;
        count = 0;

        var lsccp = lscpLim - TextStore.CpFirst;
        Debug.Assert(lsccp > 0, "Zero-length text line!");

        foreach (Span span in TextStore.PlsrunVector)
        {
            if (lsccp <= 0)
                break;

            var plsrun = (Plsrun)span.Element;

            // There should be no marker runs in _plsrunVector.
            Debug.Assert(!TextStore.IsMarker(plsrun));

            // Is it a normal, non-static, LSRun?
            if (plsrun >= Plsrun.FormatAnchor)
            {
                // Get the run and remember the last run.
                lastRun = TextStore.GetRun(plsrun);

                // Accumulate the length.
                var cpRun = lastRun.Length;
                if (cpRun > 0)
                {
                    if (lsccp < span.Length && cpRun == span.Length)
                    {
                        count += lsccp;
                        break;
                    }

                    count += cpRun;
                }
            }

            lsccp -= span.Length;
        }

        // make char count relative to cpFirst as the cpFirst of this metrics may not
        // be the same as the cpFirst of the store in optimal paragraph formatting.
        count = count - cpFirst + TextStore.CpFirst;

        return lastRun;
    }


    internal int GetBreakpointInternalCp(int cp)
    {
        var ccp = cp - TextStore.CpFirst;
        var lscp = TextStore.CpFirst;
        var ccpCurrent = 0;

        var plsrunVector = TextStore.PlsrunVector;
        LSRun lsrun;
        var i = 0;

        var lastSpanLength = 0;
        var lastRunLength = 0;

        do
        {
            var span = plsrunVector[i];
            var plsrun = (Plsrun)span.Element;
            lsrun = TextStore.GetRun(plsrun);

            if (ccp == ccpCurrent && lsrun.Type == Plsrun.Reverse) break;

            lastSpanLength = span.Length;
            lastRunLength = plsrun >= Plsrun.FormatAnchor ? lsrun.Length : 0;

            lscp += lastSpanLength;
            ccpCurrent += lastRunLength;
        } while (++i < plsrunVector.Count
                 && lsrun.Type != Plsrun.ParaBreak
                 && ccp >= ccpCurrent
                );

        // Since we may overread the span vector by one span,
        // we need to subtract the accumulated lscp by the number of cp we may have overread.

        if (ccpCurrent == ccp || lastSpanLength == lastRunLength)
            return lscp - ccpCurrent + ccp;

        Invariant.Assert(ccpCurrent - ccp == lastRunLength);
        return lscp - lastSpanLength;
    }


    internal bool FindNextHyphenBreak(
        int lscpCurrent,
        int lscchLim,
        bool isCurrentAtWordStart,
        ref int lscpHyphen,
        ref LsHyph lshyph
    )
    {
        lshyph = new LsHyph(); // no additional hyphen properties for now

        if (TextStore.Pap.Hyphenator != null)
        {
            var chunk = GetChunk(
                TextStore.Pap.Hyphenator,
                lscpCurrent,
                lscchLim,
                isCurrentAtWordStart,
                out var lscpChunk,
                out var lscchChunk
            );

            LscpHyphenationLookAhead = lscpChunk + lscchChunk;

            if (!chunk.IsNoBreak)
            {
                var ichCurrent = chunk.LSCPToCharacterIndex(lscpCurrent - lscpChunk);
                var ichLim = chunk.LSCPToCharacterIndex(lscpCurrent + lscchLim - lscpChunk);

                if (lscchLim >= 0)
                {
                    var ichNext = chunk.Breaks.GetNextBreak(ichCurrent);

                    if (ichNext >= 0 && ichNext > ichCurrent && ichNext <= ichLim)
                    {
                        // -1 because ichNext is the character index where break occurs in front of it,
                        // while LSCP is the position where break occurs after it. 
                        lscpHyphen = chunk.CharacterIndexToLSCP(ichNext - 1) + lscpChunk;
                        return true;
                    }
                }
                else
                {
                    var ichPrev = chunk.Breaks.GetPreviousBreak(ichCurrent);

                    if (ichPrev >= 0 && ichPrev <= ichCurrent && ichPrev > ichLim)
                    {
                        // -1 because ichPrev is the character index where break occurs in front of it,
                        // while LSCP is the position where break occurs after it. 
                        lscpHyphen = chunk.CharacterIndexToLSCP(ichPrev - 1) + lscpChunk;
                        return true;
                    }
                }
            }
        }

        return false;
    }


    private LexicalChunk GetChunk(
        TextLexicalService lexicalService,
        int lscpCurrent,
        int lscchLim,
        bool isCurrentAtWordStart,
        out int lscpChunk,
        out int lscchChunk
    )
    {
        var lscpStart = lscpCurrent;
        var lscpLim = lscpStart + lscchLim;

        var cpFirst = TextStore.CpFirst;

        if (lscpStart > lscpLim)
        {
            // Start is always before limit
            lscpStart = lscpLim;
            lscpLim = lscpCurrent;
        }

        LexicalChunk chunk = new();

        var rawText = TextStore.CollectRawWord(
            lscpStart,
            isCurrentAtWordStart,
            IsSideways,
            out lscpChunk,
            out lscchChunk,
            out var textCulture,
            out var cchWordMax,
            out var textVector
        );

        if (rawText != null
            && cchWordMax >= MinCchWordToHyphenate
            && lscpLim < lscpChunk + lscchChunk
            && textCulture != null
            && lexicalService != null
            && lexicalService.IsCultureSupported(textCulture)
           )
        {
            // analyze the chunk and produce the lexical chunk to cache
            var breaks = lexicalService.AnalyzeText(
                rawText,
                rawText.Length,
                textCulture
            );

            if (breaks != null) chunk = new LexicalChunk(breaks, textVector);
        }

        return chunk;
    }


    internal TextStore StoreFrom(Plsrun plsrun)
    {
        return TextStore.IsMarker(plsrun) ? TextMarkerStore : TextStore;
    }


    internal TextStore StoreFrom(int lscp)
    {
        return lscp < 0 ? TextMarkerStore : TextStore;
    }


    [Flags]
    private enum StatusFlags
    {
        None = 0,
        VerticalAdjust = 0x00000001, // vertical adjustment on some runs required
        ForceWrap = 0x00000002, // force wrap
        KeepState = 0x00000040 // state should be kept in the line
    }
}