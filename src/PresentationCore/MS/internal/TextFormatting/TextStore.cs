// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using MS.Internal.Generic;

namespace MS.Internal.TextFormatting;

internal class TextStore
{
    // first negative cp of bullet marker
    internal const int LscpFirstMarker = -0x7FFFFFFF;

    // Note: Trident uses this figure
    internal const int TypicalCharactersPerLine = 100;

    internal const char CharLineSeparator = '\x2028';
    internal const char CharParaSeparator = '\x2029';
    internal const char CharLineFeed = '\x000a';
    internal const char CharCarriageReturn = '\x000d';
    internal const char CharTab = '\x0009';

    // Maximum number of characters per line. If we exceed this number of characters
    // without breaking in a normal way, we chop off the line by generating a fake
    // line break run. This is to mitigate potential denial-of-service attacks by
    // ensuring that there is a reasonable upper bound on the time required to
    // format a single line.
    //
    // In ordinary documents with word-wrap enabled, we should always reach the
    // right margin long before MaxCharactersPerLine characters. The only reason
    // we might forcibly break the line in such cases would be:
    //   (a) Extreme right margin
    //   (b) Extreme number of zero-width characters
    //   (c) Extremely small font size (i.e., fraction of a pixel)
    //   (d) Lack of break opportunity (e.g., no spaces)
    // All of these are security cases, for which chopping off the line is a
    // reasonable mitigation. Limiting the line length addresses all of these
    // potential attacks so we don't need separate mitigations for, e.g.,
    // zero-width characters.
    //
    // Extremely long lines are less unlikely in nowrap scenarios, such as a code
    // editor. However, the same security issues apply so we still chop off the line
    // if we exceed the maximum number of characters with no line break. Note that
    // Notepad (with nowrap) does the same thing.
    //
    // The value chosen corresponds roughly to four pages of text at 60 characters
    // per line and 40 lines per page. Testing shows this to be a resonable limit
    // in terms of run time.
    internal const int MaxCharactersPerLine = 9600; // 60 * 40 * 4

    private const int MaxCchWordToHyphenate = 80;

    internal static LSRun[] ControlRuns; // Control text runs e.g. Bidi reversal

    // Hardcoded strings in LS memory
    // They are kept as a pointer such that it would be fast to return
    // them as pointers back into LS.
    internal static IntPtr PwchParaSeparator;
    internal static IntPtr PwchLineSeparator;
    internal static IntPtr PwchNbsp;
    internal static IntPtr PwchHidden;
    internal static IntPtr PwchObjectTerminator;
    internal static IntPtr PwchObjectReplacement;

    private readonly int _lscpFirstValue; // first lscp value

    private int _accNominalWidthSoFar; // accumulated nominal width so far
    private int _accTextLengthSoFar; // accumulated count of text characters so far
    private BidiState _bidiState; // (defer initialization until FetchRun)
    private int _cchUpTo; // number of cp resolved
    private int _cpNumberContext; // cp at which _numberContext is valid
    private int _lscchUpTo; // number of lscp resolved
    private TextModifierScope _modifierScope; // top-most frame of the text modifier stack, or null
    private NumberContext _numberContext; // cached number context for contextual digit substitution
    private SpanPosition _plsrunVectorLatestPosition;
    private SpanVector _textObjectMetricsVector; // inline object cache


    static TextStore()
    {
        EscStringInfo esc = new();

        UnsafeNativeMethods.LoGetEscString(ref esc);

        ControlRuns = new LSRun[3];

        ControlRuns[0] = new LSRun(Plsrun.CloseAnchor, esc.szObjectTerminator);
        ControlRuns[1] = new LSRun(Plsrun.Reverse, esc.szObjectReplacement);
        ControlRuns[2] = new LSRun(Plsrun.FakeLineBreak, esc.szLineSeparator);

        PwchNbsp = esc.szNbsp;
        PwchHidden = esc.szHidden;
        PwchParaSeparator = esc.szParaSeparator;
        PwchLineSeparator = esc.szLineSeparator;
        PwchObjectReplacement = esc.szObjectReplacement;
        PwchObjectTerminator = esc.szObjectTerminator;
    }


    public TextStore(
        FormatSettings settings,
        int cpFirst,
        int lscpFirstValue,
        int formatWidth
    )
    {
        Settings = settings;
        FormatWidth = formatWidth;

        CpFirst = cpFirst;
        _lscpFirstValue = lscpFirstValue;

        LsrunList = new ArrayList(2);
        PlsrunVector = new SpanVector(null);
        _plsrunVectorLatestPosition = new SpanPosition();

        // Recreate the stack of text modifiers if there is one.
        var previousLineBreak = settings.PreviousLineBreak;

        if (previousLineBreak != null
            && previousLineBreak.TextModifierScope != null)
        {
            _modifierScope = previousLineBreak.TextModifierScope.CloneStack();

            // Construct bidi state from input settings and modifier scopes
            _bidiState = new BidiState(Settings, CpFirst, _modifierScope);
        }
    }


    private int BaseBidiLevel => Settings.Pap.RightToLeft ? 1 : 0;


    internal FormatSettings Settings { get; }

    internal ParaProp Pap => Settings.Pap;

    internal int CpFirst { get; }

    internal SpanVector PlsrunVector { get; }

    internal ArrayList LsrunList { get; }

    internal int FormatWidth { get; }

    internal int CchEol { get; set; }


    internal LSRun FetchLSRun(
        int lscpFetch,
        TextFormattingMode textFormattingMode,
        bool isSideways,
        out Plsrun plsrun,
        out int lsrunOffset,
        out int lsrunLength
    )
    {
        lscpFetch -= _lscpFirstValue;

        Invariant.Assert(lscpFetch >= CpFirst);

        if (CpFirst + _lscchUpTo <= lscpFetch)
        {
            ushort charFlagsSoFar = 0;
            ushort bidiCharFlagsSoFar = 0;
            var cchResolved = 0;
            var cchFetched = _cchUpTo;
            var cch = 0;
            var cchText = 0;

            SpanVector runInfoVector = new(null);
            SpanVector textEffectsVector = new(null);
            byte[] bidiLevels = null;
            var lastBidiLevel = GetLastLevel();

            // Fetch runs until enough characters get resolved by bidi algorithm
            do
            {
                // Read runs up ahead to the point where accumulated run width exceeds the upper limit value.
                // We do this to optimize the cost of breaking down lsruns by doing as much as we can in
                // one go, thus generating smaller setup cost of run fetching.

                TextRunInfo runInfo;

                do
                {
                    runInfo = FetchTextRun(CpFirst + cchFetched);

                    if (runInfo == null)
                        // no more content to fetch
                        break;

                    if (_bidiState == null
                        &&
                        (IsDirectionalModifier(runInfo.TextRun as TextModifier)
                         || IsEndOfDirectionalModifier(runInfo)
                        )
                       )
                        // When directional embedding TextModifier or corresponding TextEndOfSegment
                        // is encountered, we need to do bidi analysis to correctly update the bidi state.
                        // We create a bidi state to trigger bidi analysis.
                        _bidiState = new BidiState(Settings, CpFirst);

                    var stringLength = runInfo.StringLength;

                    if (runInfo.TextRun is ITextSymbols)
                    {
                        // Let stopMask specify which types of characters need to be isolated in special runs.
                        // Let bidiMask specify which types of characters require bidi analysis.
                        ushort stopMask;
                        ushort bidiMask;

                        if (!runInfo.IsSymbol)
                        {
                            // It's an ordinary Unicode font. Isolate various line breaks and format anchor.
                            stopMask = (ushort)(CharacterAttributeFlags.CharacterLineBreak |
                                                CharacterAttributeFlags.CharacterParaBreak |
                                                CharacterAttributeFlags.CharacterFormatAnchor);

                            // Mask of character flags that require us to perform bidi analysis.
                            bidiMask = (ushort)CharacterAttributeFlags.CharacterRTL;
                        }
                        else
                        {
                            // It's a non-Unicode font, meaning code points have non-standard meanings. The only
                            // characters we recognize as line breaks are LF (0x0A) and CR (0x0D).
                            stopMask = (ushort)(CharacterAttributeFlags.CharacterCRLF |
                                                CharacterAttributeFlags.CharacterFormatAnchor);

                            // Layout is always left-to-right for non-Unicode fonts.
                            bidiMask = 0;
                        }

                        // Scan until end-of-run or one of the characters specified by stopMask. The accumulated
                        // flags of the characters we advanced past are stored in charFlags.
                        stringLength = Classification.AdvanceUntilUTF16(
                            runInfo.CharacterBuffer,
                            runInfo.OffsetToFirstChar,
                            runInfo.Length, // text is chopped at run length not string length
                            stopMask,
                            out var charFlags
                        );

                        // If it's a non-Unicode font we may have advanced past line break characters,
                        // but if so we don't want to treat them as such.
                        charFlags &= (ushort)~(CharacterAttributeFlags.CharacterLineBreak |
                                               CharacterAttributeFlags.CharacterParaBreak);

                        if (stringLength <= 0)
                        {
                            // There are special characters such as various linebreaks or format anchor
                            // character in the middle of text stream. We isolate such characters into
                            // a separate run and treat them accordingly.

                            runInfo = CreateSpecialRunFromTextContent(runInfo, cchFetched);
                            stringLength = runInfo.StringLength;
                            charFlags = runInfo.CharacterAttributeFlags;

                            Debug.Assert(stringLength > 0 && runInfo.Length > 0);
                        }
                        else if (stringLength != runInfo.Length)
                        {
                            // shorten the run length if the character string is being cut short
                            runInfo.Length = stringLength;
                        }

                        runInfo.CharacterAttributeFlags |= charFlags;
                        charFlagsSoFar |= charFlags;
                        bidiCharFlagsSoFar |= (ushort)(charFlags & bidiMask);
                        cchText += stringLength;
                    }

                    _accNominalWidthSoFar += runInfo.GetRoughWidth(TextFormatterImp.ToIdeal);

                    // store up the run info in a span indexed by actual character index
                    runInfoVector.SetReference(cch, stringLength, runInfo);

                    var textEffects = runInfo.Properties?.TextEffects;
                    if (textEffects != null && textEffects.Count != 0)
                        SetTextEffectsVector(textEffectsVector, cch, runInfo, textEffects);

                    cch += stringLength;

                    cchFetched += runInfo.Length;
                } while (
                    _accNominalWidthSoFar < FormatWidth
                    && !runInfo.IsEndOfLine
                    && !IsNewline(charFlagsSoFar)
                    && _accTextLengthSoFar + cchText <= MaxCharactersPerLine
                );


                // if bidi is detected, resolve all fetched runs

                if (lastBidiLevel > 0
                    || bidiCharFlagsSoFar != 0
                    || _bidiState != null
                   )
                {
                    cchResolved = BidiAnalyze(runInfoVector, cch, out bidiLevels);

                    // for security reasons, limit how far we'll scan ahead to resolve bidi levels
                    if (cchResolved == 0 && _accTextLengthSoFar + cchText >= MaxCharactersPerLine)
                    {
                        cchResolved = cch;
                        bidiLevels = null;
                    }
                }
                else
                {
                    cchResolved = cch;
                }
            } while (cchResolved <= 0);

            Debug.Assert(
                runInfoVector != null
                && (bidiLevels == null
                    || cchResolved <= bidiLevels.Length)
            );

            var forceBreak = IsForceBreakRequired(runInfoVector, ref cchResolved);

            if (bidiLevels == null)
            {
                // no bidi detected, all characters are left-to-right
                CreateLSRunsUniformBidiLevel(
                    runInfoVector,
                    textEffectsVector,
                    _cchUpTo,
                    0,
                    cchResolved,
                    0, // uniformBidiLevel
                    textFormattingMode,
                    isSideways,
                    ref lastBidiLevel
                );
            }
            else
            {
                var runInfoFirstCp = _cchUpTo;
                var ichUniform = 0;

                while (ichUniform < cchResolved)
                {
                    var cchUniform = 1;
                    int uniformBidiLevel = bidiLevels[ichUniform];

                    while (ichUniform + cchUniform < cchResolved
                           && bidiLevels[ichUniform + cchUniform] == uniformBidiLevel)
                        cchUniform++;

                    // create lsruns within a range of uniform level
                    CreateLSRunsUniformBidiLevel(
                        runInfoVector,
                        textEffectsVector,
                        runInfoFirstCp,
                        ichUniform,
                        cchUniform,
                        uniformBidiLevel,
                        textFormattingMode,
                        isSideways,
                        ref lastBidiLevel
                    );

                    ichUniform += cchUniform;
                }
            }

            if (forceBreak)
            {
                // close reverse runs
                if (lastBidiLevel != 0) lastBidiLevel = CreateReverseLSRuns(BaseBidiLevel, lastBidiLevel);

                // add a fake linebreak
                _plsrunVectorLatestPosition =
                    PlsrunVector.SetValue(_lscchUpTo, 1, Plsrun.FakeLineBreak, _plsrunVectorLatestPosition);
                _lscchUpTo += 1;
            }
        }

        // lsrun at the specified lscp was created, just grab it and go
        return GrabLSRun(
            lscpFetch,
            out plsrun,
            out lsrunOffset,
            out lsrunLength
        );
    }

    internal TextRunInfo FetchTextRun(int cpFetch)
    {
        // fetch TextRun from the formatting state
        var charString = Settings.FetchTextRun(
            cpFetch,
            CpFirst,
            out var textRun,
            out var runLength
        );

        CultureInfo digitCulture = null;
        var contextualSubstitution = false;
        var symbolTypeface = false;

        var runType = TextRunInfo.GetRunType(textRun);

        if (runType == Plsrun.Text)
        {
            var properties = textRun.Properties;
            symbolTypeface = properties.Typeface.Symbol;
            if (!symbolTypeface)
            {
                Settings.DigitState.SetTextRunProperties(properties);
                digitCulture = Settings.DigitState.DigitCulture;
                contextualSubstitution = Settings.DigitState.Contextual;
            }
        }

        var currentScope = _modifierScope;

        if (textRun is TextModifier modifier)
        {
            _modifierScope = new TextModifierScope(
                _modifierScope,
                modifier,
                cpFetch
            );

            // The new scope inclues the current TextModifier run
            currentScope = _modifierScope;
        }
        else if (_modifierScope != null && textRun is TextEndOfSegment)
        {
            // The new scope only affects subsequent runs. TextEndOfSegment run itself is
            // still in the old scope such that its coresponding TextModifier run can be tracked.
            _modifierScope = _modifierScope.ParentScope;
        }

        return new TextRunInfo(
            charString,
            runLength,
            cpFetch - CpFirst, // offsetToFirstCp
            textRun,
            runType,
            0, // charFlags
            digitCulture,
            contextualSubstitution,
            symbolTypeface,
            currentScope
        );
    }


    private void SetTextEffectsVector(
        SpanVector textEffectsVector,
        int ich,
        TextRunInfo runInfo,
        TextEffectCollection textEffects
    )
    {
        // We already check for empty text effects at the call site.
        Debug.Assert(textEffects != null && textEffects.Count != 0);

        var cpFetched = CpFirst + _cchUpTo + ich; // get text source character index

        // Offset from client Cp to text effect index.
        var offset = cpFetched - Settings.TextSource.GetTextEffectCharacterIndexFromTextSourceCharacterIndex(cpFetched);

        var textEffectsCount = textEffects.Count;
        var bounds = new TextEffectBoundary[textEffectsCount * 2];
        for (var i = 0; i < textEffectsCount; i++)
        {
            var effect = textEffects[i];
            bounds[2 * i] = new TextEffectBoundary(effect.PositionStart, true); // effect starting boundary
            bounds[2 * i + 1] =
                new TextEffectBoundary(effect.PositionStart + effect.PositionCount, false); // effect end boundary
        }

        Array.Sort(bounds); // sort the TextEffect bounds.

        var effectedRangeStart = Math.Max(cpFetched - offset, bounds[0].Position);
        var effectedRangeEnd = Math.Min(cpFetched - offset + runInfo.Length, bounds[^1].Position);

        var currentEffectsCount = 0;
        var currentPosition = effectedRangeStart;
        for (var i = 0; i < bounds.Length && currentPosition < effectedRangeEnd; i++)
        {
            // Have we reached the end of a non-empty subrange with at least one text effect?
            if (currentPosition < bounds[i].Position && currentEffectsCount > 0)
            {
                // Let [currentPosition,currentRangeEnd) delimit the subrange ending at bounds[i].
                var currentRangeEnd = Math.Min(bounds[i].Position, effectedRangeEnd);

                // Consolidate all the active effects in the subrange.
                IList<TextEffect> activeEffects = new TextEffect[currentEffectsCount];
                var effectIndex = 0;
                for (var j = 0; j < textEffectsCount; j++)
                {
                    var effect = textEffects[j];
                    if (currentPosition >= effect.PositionStart &&
                        currentPosition < effect.PositionStart + effect.PositionCount)
                        activeEffects[effectIndex++] = effect;
                }

                Invariant.Assert(effectIndex == currentEffectsCount);

                // Set the active effects for this CP subrange. The vector index is relative
                // to the starting cp of the current run-fetching loop.
                textEffectsVector.SetReference(
                    currentPosition + offset - _cchUpTo - CpFirst, // client cp index
                    currentRangeEnd - currentPosition, // length
                    activeEffects // text effects
                );

                currentPosition = currentRangeEnd;
            }

            // Adjust the current count depending on if it is a TextEffect's starting or ending boundary.
            currentEffectsCount += bounds[i].IsStart ? 1 : -1;

            if (currentEffectsCount == 0 && i < bounds.Length - 1)
            {
                // There is no effect on the current position. Move it to the start of next TextEffect.
                Invariant.Assert(bounds[i + 1].IsStart);
                currentPosition = Math.Max(currentPosition, bounds[i + 1].Position);
            }
        }
    }


    private TextRunInfo CreateSpecialRunFromTextContent(
        TextRunInfo runInfo,
        int cchFetched
    )
    {
        // -FORMAT ANCHOR-
        //
        // Format anchor character is what we create internally to drive LS. If it
        // is present in the middle of text stream sent from the client, we will
        // have to filter it out and replace it with NBSP. This is to protect LS
        // from running into a bad state due to misinterpreting such character as
        // our format anchor. Following is the list of anchor character we use todate.
        //
        //      "\uFFFB" (Unicode 'Annotation Terminator')
        //
        // -LINEBREAK-
        //
        // Following the Unicode guideline on newline characters, we recognize
        // both LS (U+2028) and PS (U+2029) as explicit linebreak (PS also breaks
        // paragraph but that's handled outside line level formatting). We also
        // treat the following sequence of characters as linebreak
        //
        //      "CR"    ("\u000D")
        //      "LF"    ("\u000A")
        //      "CRLF"  ("\u000D\u000A")
        //      "NEL"   ("\u0085")
        //      "VT"    ("\u000B")
        //      "FF"    ("\u000C")
        //
        // Note: http://www.unicode.org/unicode/reports/tr13/tr13-9.html
        Debug.Assert(runInfo.StringLength > 0 && runInfo.Length > 0);

        var charBuffer = runInfo.CharacterBuffer;
        var offsetToFirstChar = runInfo.OffsetToFirstChar;
        var firstChar = charBuffer[offsetToFirstChar];
        ushort charFlags;

        charFlags = Classification.CharAttributeOf(
            Classification.GetUnicodeClassUTF16(firstChar)
        ).Flags;

        if ((charFlags & (ushort)CharacterAttributeFlags.CharacterLineBreak) != 0)
        {
            // Get cp length of newline sequence
            //
            // It is possible that client run ends in between two codepoints that
            // make up a single newline sequence e.g. CRLF. Therefore, when we
            // encounter the first codepoint of the sequence, we need to make sure
            // we have enough codepoints to determine the correct whole sequence.
            // In an uncommon event, we may be forced to look ahead by fetching more
            // runs.

            var newlineLength = 1; // most sequences take one cp

            if (firstChar == '\r')
            {
                if (runInfo.Length > 1)
                {
                    newlineLength += charBuffer[offsetToFirstChar + 1] == '\n' ? 1 : 0;
                }
                else
                {
                    var nextRunInfo = FetchTextRun(CpFirst + cchFetched + 1);

                    if (nextRunInfo != null && nextRunInfo.TextRun is ITextSymbols)
                        newlineLength += nextRunInfo.CharacterBuffer[nextRunInfo.OffsetToFirstChar] == '\n' ? 1 : 0;
                }
            }

            unsafe
            {
                runInfo = new TextRunInfo(
                    new CharacterBufferRange((char*)PwchLineSeparator, 1),
                    newlineLength, // run length
                    runInfo.OffsetToFirstCp,
                    runInfo.TextRun,
                    Plsrun.LineBreak, // LineBreak run
                    charFlags,
                    null, // digit culture
                    false, // contextual substitution
                    false, // is not Unicode
                    runInfo.TextModifierScope
                );
            }
        }
        else if ((charFlags & (ushort)CharacterAttributeFlags.CharacterParaBreak) != 0)
        {
            unsafe
            {
                // This character is a paragraph separator. Split it into a
                // separate run.
                runInfo = new TextRunInfo(
                    new CharacterBufferRange((char*)PwchParaSeparator, 1),
                    1,
                    runInfo.OffsetToFirstCp,
                    runInfo.TextRun,
                    Plsrun.ParaBreak, // parabreak run
                    charFlags,
                    null, // digit culture
                    false, // contextual substitution
                    false, // is not Unicode
                    runInfo.TextModifierScope
                );
            }
        }
        else
        {
            Invariant.Assert((charFlags & (ushort)CharacterAttributeFlags.CharacterFormatAnchor) != 0);

            unsafe
            {
                runInfo = new TextRunInfo(
                    new CharacterBufferRange((char*)PwchNbsp, 1),
                    1, // run length
                    runInfo.OffsetToFirstCp,
                    runInfo.TextRun,
                    runInfo.Plsrun,
                    charFlags,
                    null, // digit culture
                    false, // contextual substitution
                    false, // is not Unicode
                    runInfo.TextModifierScope
                );
            }
        }

        return runInfo;
    }


    private LSRun GrabLSRun(
        int lscpFetch,
        out Plsrun plsrun,
        out int lsrunOffset,
        out int lsrunLength
    )
    {
        var offsetToFirstCp = lscpFetch - CpFirst;

        SpanRider rider = new(PlsrunVector, _plsrunVectorLatestPosition, offsetToFirstCp);
        _plsrunVectorLatestPosition = rider.SpanPosition;
        plsrun = (Plsrun)rider.CurrentElement;

        LSRun lsrun;
        if (plsrun < Plsrun.FormatAnchor)
        {
            lsrun = ControlRuns[(int)plsrun];
            lsrunOffset = 0;
        }
        else
        {
            lsrun = (LSRun)LsrunList[(int)(ToIndex(plsrun) - Plsrun.FormatAnchor)];
            lsrunOffset = offsetToFirstCp - rider.CurrentSpanStart;
        }

        if (_lscpFirstValue != 0)
            // this is marker store, differentiate the plsrun from
            // plsrun from the main text store.
            plsrun = MakePlsrunMarker(plsrun);

        // SpanRider.Length yields the distance to the end of the Span, not
        // the total length of the Span.
        lsrunLength = rider.Length;

        return lsrun;
    }


    private int GetLastLevel()
    {
        if (_lscchUpTo > 0)
        {
            SpanRider rider = new(PlsrunVector, _plsrunVectorLatestPosition, _lscchUpTo - 1);
            _plsrunVectorLatestPosition = rider.SpanPosition;
            return GetRun((Plsrun)rider.CurrentElement).BidiLevel;
        }

        return BaseBidiLevel;
    }

    private int BidiAnalyze(
        SpanVector runInfoVector,
        int stringLength,
        out byte[] bidiLevels
    )
    {
        CharacterBuffer charBuffer = null;
        int offsetToFirstChar;

        SpanRider runInfoSpanRider = new(runInfoVector);
        if (runInfoSpanRider.Length >= stringLength)
        {
            // typical case, only one string is analyzed
            var runInfo = (TextRunInfo)runInfoSpanRider.CurrentElement;

            if (!runInfo.IsSymbol)
            {
                charBuffer = runInfo.CharacterBuffer;
                offsetToFirstChar = runInfo.OffsetToFirstChar;
                Debug.Assert(runInfo.StringLength >= stringLength);
            }
            else
            {
                // Treat all characters in non-Unicode runs as strong left-to-right.
                // The literal 'A' could be any Latin character.
                charBuffer = new StringCharacterBuffer(new string('A', stringLength));
                offsetToFirstChar = 0;
            }
        }
        else
        {
            // build up a consolidated character buffer for bidi analysis of
            // concatenated strings in multiple textruns.
            var ich = 0;
            int cch;

            StringBuilder stringBuilder = new(stringLength);

            while (ich < stringLength)
            {
                runInfoSpanRider.At(ich);
                cch = runInfoSpanRider.Length;
                var runInfo = (TextRunInfo)runInfoSpanRider.CurrentElement;

                Debug.Assert(cch <= runInfo.StringLength);

                if (!runInfo.IsSymbol)
                    runInfo.CharacterBuffer.AppendToStringBuilder(
                        stringBuilder,
                        runInfo.OffsetToFirstChar,
                        cch
                    );
                else
                    // Treat all characters in non-Unicode runs as strong left-to-right.
                    // The literal 'A' could be any Latin character.
                    stringBuilder.Append('A', cch);

                ich += cch;
            }

            charBuffer = new StringCharacterBuffer(stringBuilder.ToString());
            offsetToFirstChar = 0;
        }

        // make sure the initial state is setup
        _bidiState ??= new BidiState(Settings, CpFirst);

        bidiLevels = new byte[stringLength];
        var directionClasses = new DirectionClass[stringLength];

        var resolvedLength = 0;

        for (var i = 0; i < runInfoVector.Count; i++)
        {
            var cchResolved = 0;

            var currentRunInfo = (TextRunInfo)runInfoVector[i].Element;
            var modifier = currentRunInfo.TextRun as TextModifier;

            if (IsDirectionalModifier(modifier))
            {
                bidiLevels[resolvedLength] = AnalyzeDirectionalModifier(_bidiState, modifier.FlowDirection);
                cchResolved = 1;
            }
            else if (IsEndOfDirectionalModifier(currentRunInfo))
            {
                bidiLevels[resolvedLength] = AnalyzeEndOfDirectionalModifier(_bidiState);
                cchResolved = 1;
            }
            else
            {
                var ich = resolvedLength;
                do
                {
                    var culture = CultureMapper.GetSpecificCulture(currentRunInfo.Properties?.CultureInfo);
                    var europeanNumberOverride = _bidiState.GetEuropeanNumberClassOverride(culture);

                    //
                    // The European number in the input text is explictly set to AN or EN base on the
                    // culture of the text. We set the input DirectionClass of this range of text to
                    // AN or EN to indicate that any EN in this range should be explicitly set to this override
                    // value.
                    //
                    for (var k = 0; k < runInfoVector[i].Length; k++)
                        directionClasses[ich + k] = europeanNumberOverride;

                    ich += runInfoVector[i].Length;
                    if (++i >= runInfoVector.Count)
                        break; // end of all runs.

                    currentRunInfo = (TextRunInfo)runInfoVector[i].Element;
                    if (currentRunInfo.Plsrun == Plsrun.Hidden &&
                        (IsDirectionalModifier(currentRunInfo.TextRun as TextModifier)
                         || IsEndOfDirectionalModifier(currentRunInfo)
                        )
                       )
                    {
                        i--;
                        break; // break bidi analysis at the point of embedding level change
                    }
                } while (true);

                const Bidi.Flags BidiFlags = Bidi.Flags.ContinueAnalysis | Bidi.Flags.IgnoreDirectionalControls |
                                             Bidi.Flags.OverrideEuropeanNumberResolution;

                // The last runs will be marked as IncompleteText as their resolution
                // may depend on following runs that haven't been fetched yet.
                var flags = i < runInfoVector.Count
                    ? BidiFlags
                    : BidiFlags | Bidi.Flags.IncompleteText;


                Bidi.BidiAnalyzeInternal(
                    charBuffer,
                    offsetToFirstChar + resolvedLength,
                    ich - resolvedLength,
                    0, // no max hint
                    flags,
                    _bidiState,
                    new PartialArray<byte>(bidiLevels, resolvedLength, ich - resolvedLength),
                    new PartialArray<DirectionClass>(directionClasses, resolvedLength, ich - resolvedLength),
                    out cchResolved
                );

                // Text must be completely resolved if there is no IncompleteText flag.
                Invariant.Assert(cchResolved == ich - resolvedLength || (flags & Bidi.Flags.IncompleteText) != 0);
            }

            resolvedLength += cchResolved;
        }

        Invariant.Assert(resolvedLength <= bidiLevels.Length);
        return resolvedLength;
    }

    private byte AnalyzeDirectionalModifier(
        BidiState state,
        FlowDirection flowDirection
    )
    {
        var leftToRight = flowDirection == FlowDirection.LeftToRight;

        var levelStack = state.LevelStack;

        var parentLevel = Bidi.BidiStack.GetMaximumLevel(levelStack);


        // Push to Bidi stack. Increment overflow counter if so.
        if (!Bidi.BidiStack.Push(ref levelStack, leftToRight, out var topLevel)) state.Overflow++;

        state.LevelStack = levelStack;

        // set the default last strong such that text without CultureInfo
        // can be resolved correctly.
        state.SetLastDirectionClassesAtLevelChange();
        return parentLevel;
    }

    private byte AnalyzeEndOfDirectionalModifier(BidiState state)
    {
        // Pop level stack
        if (state.Overflow > 0)
        {
            state.Overflow--;
            return state.CurrentLevel;
        }

        var stack = state.LevelStack;

        var success = Bidi.BidiStack.Pop(ref stack, out var parentLevel);
        Invariant.Assert(success);
        state.LevelStack = stack;

        // set the default last strong such that text without CultureInfo
        // can be resolved correctly.
        state.SetLastDirectionClassesAtLevelChange();
        return parentLevel;
    }

    private bool IsEndOfDirectionalModifier(TextRunInfo runInfo)
    {
        return runInfo.TextModifierScope != null
               && runInfo.TextModifierScope.TextModifier.HasDirectionalEmbedding
               && runInfo.TextRun is TextEndOfSegment;
    }

    private bool IsDirectionalModifier(TextModifier modifier)
    {
        return modifier != null && modifier.HasDirectionalEmbedding;
    }

    internal bool InsertFakeLineBreak(int cpLimit)
    {
        for (int i = 0, cp = 0, lscp = 0; i < PlsrunVector.Count; ++i)
        {
            var span = PlsrunVector[i];
            var plsrun = (Plsrun)span.Element;

            // Is it a normal, non-static, LSRun?
            if (plsrun >= Plsrun.FormatAnchor)
            {
                // Get the run.
                var lsrun = GetRun(plsrun);

                // Have we reached the limit?
                if (cp + lsrun.Length >= cpLimit)
                {
                    // Remove all subsequent runs.
                    PlsrunVector.Delete(i + 1, PlsrunVector.Count - (i + 1), ref _plsrunVectorLatestPosition);

                    // Truncate the run if it exeeds the limit.
                    if (lsrun.Type == Plsrun.Text && cp + lsrun.Length > cpLimit)
                    {
                        lsrun.Truncate(cpLimit - cp);
                        span.Length = lsrun.Length;
                    }

                    _lscchUpTo = lscp + lsrun.Length;

                    // Close any reverse runs.
                    CreateReverseLSRuns(BaseBidiLevel, lsrun.BidiLevel);

                    // Add the fake line break.
                    _plsrunVectorLatestPosition = PlsrunVector.SetValue(_lscchUpTo, 1, Plsrun.FakeLineBreak,
                        _plsrunVectorLatestPosition);
                    _lscchUpTo += 1;

                    return true;
                }

                cp += lsrun.Length;
            }

            lscp += span.Length;
        }

        return false;
    }

    private bool IsForceBreakRequired(SpanVector runInfoVector, ref int cchToAdd)
    {
        var forceBreak = false;
        var ichRun = 0;

        for (var i = 0; i < runInfoVector.Count && ichRun < cchToAdd; ++i)
        {
            var span = runInfoVector[i];
            var runInfo = (TextRunInfo)span.Element;

            var runLength = Math.Min(span.Length, cchToAdd - ichRun);

            // Only Plsrun.Text runs count against the limit
            if (runInfo.Plsrun == Plsrun.Text && !IsNewline(runInfo.CharacterAttributeFlags))
            {
                if (_accTextLengthSoFar + runLength <= MaxCharactersPerLine)
                {
                    // we're still under the limit; accumulate the number of characters so far
                    _accTextLengthSoFar += runLength;
                }
                else
                {
                    // accumulated number of characters has exceeded the maximum allowed number
                    // of characters per line; we need to generate a fake line break
                    runLength = MaxCharactersPerLine - _accTextLengthSoFar;
                    _accTextLengthSoFar = MaxCharactersPerLine;
                    cchToAdd = ichRun + runLength;
                    forceBreak = true;
                }
            }

            ichRun += runLength;
        }

        return forceBreak;
    }

    private NumberContext GetNumberContext(TextModifierScope scope)
    {
        var limitCp = CpFirst + _cchUpTo;
        var firstCp = _cpNumberContext;
        var cachedNumberContext = _numberContext;

        // Is there a current bidi scope?
        for (; scope != null; scope = scope.ParentScope)
            if (scope.TextModifier.HasDirectionalEmbedding)
            {
                var cpScope = scope.TextSourceCharacterIndex;
                if (cpScope >= _cpNumberContext)
                {
                    // Only scan back to the start of the current scope and don't use the cached number
                    // context since it's outside the current scope.
                    firstCp = cpScope;
                    cachedNumberContext = NumberContext.Unknown;
                }

                break;
            }

        // Is it a right to left context?
        var rightToLeft =
            scope != null ? scope.TextModifier.FlowDirection == FlowDirection.RightToLeft : Pap.RightToLeft;

        // Scan for a preceding letter.
        while (limitCp > firstCp)
        {
            var textSpan = Settings.GetPrecedingText(limitCp);

            // Stop if there's an empty TextSpan
            if (textSpan.Length <= 0) break;

            var charRange = textSpan.Value.CharacterBufferRange;
            if (!charRange.IsEmpty)
            {
                var charBuffer = charRange.CharacterBuffer;

                // Index just past the last character in the range.
                var limit = charRange.OffsetToFirstChar + charRange.Length;

                // Index of the first character in the range, not including any characters before firstCp.
                var first = limit - Math.Min(charRange.Length, limitCp - firstCp);

                // We'll stop scanning at letter or line break.
                const ushort flagsMask =
                    (ushort)CharacterAttributeFlags.CharacterLetter |
                    (ushort)CharacterAttributeFlags.CharacterLineBreak;

                // Iterate over the characters in reverse order.
                for (var i = limit - 1; i >= first; --i)
                {
                    var ch = charBuffer[i];
                    var charAttributes = Classification.CharAttributeOf(Classification.GetUnicodeClassUTF16(ch));

                    var flags = (ushort)(charAttributes.Flags & flagsMask);
                    if (flags != 0)
                    {
                        if ((flags & (ushort)CharacterAttributeFlags.CharacterLetter) != 0)
                            // It's a letter so the number context depends on its script.
                            return charAttributes.Script is (byte)ScriptID.Arabic or (byte)ScriptID.Syriac
                                ? NumberContext.Arabic | NumberContext.FromLetter
                                : NumberContext.European | NumberContext.FromLetter;

                        // It's a line break. There are no preceding letters so number context depends only on
                        // whether the current bidi scope is right to left.
                        return rightToLeft
                            ? NumberContext.Arabic | NumberContext.FromFlowDirection
                            : NumberContext.European | NumberContext.FromFlowDirection;
                    }
                }
            }

            limitCp -= textSpan.Length;
        }

        // If we have a cached number context that's still valid the use it. Valid means (1) we
        // scanned back as far as the cp of the number context, and (2) the number context was
        // determined from a letter. (A cached number context derived from flow direction might
        // not be valid because an embedded bidi level may have ended.)
        if (limitCp <= firstCp && (cachedNumberContext & NumberContext.FromLetter) != 0) return cachedNumberContext;

        // There are no preceding letters so number context depends only on whether the current
        // bidi scope is right to left.
        return rightToLeft
            ? NumberContext.Arabic | NumberContext.FromFlowDirection
            : NumberContext.European | NumberContext.FromFlowDirection;
    }

    private void CreateLSRunsUniformBidiLevel(
        SpanVector runInfoVector,
        SpanVector textEffectsVector,
        int runInfoFirstCp,
        int ichUniform,
        int cchUniform,
        int uniformBidiLevel,
        TextFormattingMode textFormattingMode,
        bool isSideways,
        ref int lastBidiLevel
    )
    {
        var ichRun = 0;

        // a range of characters with uniform level may span multiple
        // textruns. Create lsrun at runInfo boundary.

        SpanRider runInfoSpanRider = new(runInfoVector);
        SpanRider textEffectsSpanRider = new(textEffectsVector);

        while (ichRun < cchUniform)
        {
            runInfoSpanRider.At(ichUniform + ichRun);
            textEffectsSpanRider.At(ichUniform + ichRun);

            // Limit the span base on effected ranges.
            var spanLength = Math.Min(runInfoSpanRider.Length, textEffectsSpanRider.Length);
            var ichEnd = Math.Min(ichRun + spanLength, cchUniform);

            int textRunLength;

            var runInfo = (TextRunInfo)runInfoSpanRider.CurrentElement;
            var textEffects = (IList<TextEffect>)textEffectsSpanRider.CurrentElement;

            // Initialize digitCulture only if there are digits.
            CultureInfo digitCulture = null;

            // Number context; used only if we do contextual digit substitution.
            var numberContext = NumberContext.Unknown;

            if ((runInfo.CharacterAttributeFlags & (ushort)CharacterAttributeFlags.CharacterDigit) == 0)
            {
                // No digits so digitCulture isn't used.
            }
            else if (!runInfo.ContextualSubstitution)
            {
                // Render all numbers using the digit culture of the run.
                digitCulture = runInfo.DigitCulture;
            }
            else
            {
                // Contextual number substitution means the digit culture of a given number depends on the
                // nearest preceding letter. If it's an Arabic letter we use the digit culture of the run;
                // otherwise we use European digits (null digit culture).

                // Number context of the previous number, if any.
                var previousNumberContext = NumberContext.Unknown;

                var charBuffer = runInfo.CharacterBuffer;

                // The character indexes ichRun, ich, etc., are relative to the start of the uniform range;
                // In order to yield an index into charBuffer, we need to calculate the offset from the
                // start of the uniform range to the start of the character buffer.
                //
                //
                // _cpFirst
                //    |----_cchUpTo---->|-----------------runInfoVector----------------------->|
                //                      |
                //                      |--ichUniform-->|----ich------>|
                //                      |               |              |
                //                      |-----CurrentSpanStart-->|=====x=====runInfo========|
                //                                      |        |     |
                // charBuffer=> [---runInfo.OffsetToFirstChar--->|-----x----------------------------]
                //              |                       |              |

                //              |---characterOffset---->|----ich------>|
                //

                var characterOffset =
                    ichUniform // start of the uniform range
                    - runInfoSpanRider.CurrentSpanStart // make relative to the the start of the runInfo
                    + runInfo.OffsetToFirstChar; // make relative to the start of the character buffer in runInfo

                for (var ich = ichRun; ich < ichEnd; ++ich)
                {
                    var ch = charBuffer[ich + characterOffset];
                    var charAttributes = Classification.CharAttributeOf(Classification.GetUnicodeClassUTF16(ch));

                    if ((charAttributes.Flags & (ushort)CharacterAttributeFlags.CharacterDigit) != 0)
                    {
                        // If there were no preceding letters in the current run we need to scan backwards to
                        // determine the current number context.
                        if (numberContext == NumberContext.Unknown)
                            numberContext = GetNumberContext(runInfo.TextModifierScope);

                        // We need to set the digit culture if
                        //   (a) we haven't set it yet (i.e., this is the first number) or
                        //   (b) we set it but the previous number had a different number context
                        if ((previousNumberContext & NumberContext.Mask) != (numberContext & NumberContext.Mask))
                        {
                            // If there was a previous number with a different digit culture we need to split the run.
                            if (previousNumberContext != NumberContext.Unknown)
                            {
                                CreateLSRuns(
                                    runInfo,
                                    textEffects,
                                    digitCulture,
                                    ichUniform + ichRun - runInfoSpanRider.CurrentSpanStart,
                                    ich - ichRun,
                                    uniformBidiLevel,
                                    textFormattingMode,
                                    isSideways,
                                    ref lastBidiLevel,
                                    out textRunLength
                                );
                                _cchUpTo += textRunLength;
                                ichRun = ich;
                            }

                            // Set the digitCulture to use for this and subsequent characters.
                            digitCulture = (numberContext & NumberContext.Mask) == NumberContext.Arabic
                                ? runInfo.DigitCulture
                                : // subsequent digits use Arabic symbols
                                null; // subsequent digits use European symbols

                            previousNumberContext = numberContext;
                        }
                    }
                    else if ((charAttributes.Flags & (ushort)CharacterAttributeFlags.CharacterLetter) != 0)
                    {
                        // It's a letter so set the current number context based on the letter's script.
                        // Don't set the digit culture until we actually encounter a number.
                        numberContext = charAttributes.Script is (byte)ScriptID.Arabic or (byte)ScriptID.Syriac
                            ? NumberContext.Arabic | NumberContext.FromLetter
                            : NumberContext.European | NumberContext.FromLetter;
                    }
                }
            }

            // Even if we split the run we still have to add the last part.
            Debug.Assert(ichRun < ichEnd);

            // Add the run (or what's left of it).
            CreateLSRuns(
                runInfo,
                textEffects,
                digitCulture,
                ichUniform + ichRun - runInfoSpanRider.CurrentSpanStart,
                ichEnd - ichRun,
                uniformBidiLevel,
                textFormattingMode,
                isSideways,
                ref lastBidiLevel,
                out textRunLength
            );
            _cchUpTo += textRunLength;
            ichRun = ichEnd;

            // Save the number of context if known. This reduces the number of calls to GetPrecedingText for
            // lines with more than one number. We do this now, after calling CreateLSRuns, so that _cchUpTo
            // holds the correct cp that corresponds to all the characters scanned so far.
            if (numberContext != NumberContext.Unknown)
            {
                _numberContext = numberContext;
                _cpNumberContext = CpFirst + _cchUpTo;
            }
        }

        Debug.Assert(ichRun == cchUniform);
    }


    private int CreateReverseLSRuns(
        int currentBidiLevel,
        int lastBidiLevel
    )
    {
        Plsrun plsrun;
        var levelDiff = currentBidiLevel - lastBidiLevel;

        if (levelDiff > 0)
        {
            // level up
            plsrun = Plsrun.Reverse;
        }
        else
        {
            // level down
            plsrun = Plsrun.CloseAnchor;
            levelDiff = -levelDiff;
        }

        for (var i = 0; i < levelDiff; i++)
        {
            _plsrunVectorLatestPosition = PlsrunVector.SetValue(_lscchUpTo, 1, plsrun, _plsrunVectorLatestPosition);
            _lscchUpTo++;
        }

        return currentBidiLevel;
    }


    private void CreateLSRuns(
        TextRunInfo runInfo,
        IList<TextEffect> textEffects,
        CultureInfo digitCulture,
        int offsetToFirstChar,
        int stringLength,
        int uniformBidiLevel,
        TextFormattingMode textFormattingMode,
        bool isSideways,
        ref int lastBidiLevel,
        out int textRunLength
    )
    {
        LSRun lsrun = null;
        var lsrunLength = 0;
        textRunLength = 0;

        switch (runInfo.Plsrun)
        {
            case Plsrun.Text:
            {
                var charFlags = runInfo.CharacterAttributeFlags;

                // LineBreak & ParaBreak are separated into individual TextRunInfo with Plsrun.LineBreak or Plsrun.ParaBreak.
                Invariant.Assert(!IsNewline(charFlags));

                if ((charFlags & (ushort)CharacterAttributeFlags.CharacterFormatAnchor) != 0)
                {
                    lsrun = new LSRun(
                        runInfo,
                        Plsrun.FormatAnchor,
                        PwchNbsp,
                        1,
                        runInfo.OffsetToFirstCp,
                        (byte)uniformBidiLevel
                    );

                    lsrunLength = textRunLength = lsrun.StringLength;
                }
                else
                {
                    // Normal text, run length is character length

                    textRunLength = lsrunLength = stringLength;
                    Debug.Assert(runInfo.OffsetToFirstChar + offsetToFirstChar + lsrunLength <=
                                 runInfo.CharacterBuffer.Count);

                    CreateTextLSRuns(
                        runInfo,
                        textEffects,
                        digitCulture,
                        offsetToFirstChar,
                        stringLength,
                        uniformBidiLevel,
                        textFormattingMode,
                        isSideways,
                        ref lastBidiLevel
                    );
                }

                break;
            }

            case Plsrun.InlineObject:
            {
                Debug.Assert(offsetToFirstChar == 0);

                var realToIdeal = TextFormatterImp.ToIdeal;

                lsrun = new LSRun(
                    runInfo,
                    textEffects,
                    Plsrun.InlineObject,
                    runInfo.OffsetToFirstCp,
                    runInfo.Length,
                    (int)Math.Round(realToIdeal * runInfo.TextRun.Properties.FontRenderingEmSize),
                    0, // character flags
                    new CharacterBufferRange(runInfo.CharacterBuffer, 0, stringLength),
                    null, // no shapeable
                    realToIdeal,
                    (byte)uniformBidiLevel
                );

                lsrunLength = stringLength;
                textRunLength = runInfo.Length;
                break;
            }

            case Plsrun.LineBreak:
            {
                //
                // Line Separator's BIDI class is Neutral (WS). It would take the class of surrounding
                // characters so it might end up in a reverse run. However, LS would not process Line Separator
                // in reverse run. Here we always override the BIDI level of Line Separator to paragraph's
                // embedding level such that it is out of reverse run and LS would process it correctly.
                //
                uniformBidiLevel = Pap.RightToLeft ? 1 : 0;
                lsrun = CreateLineBreakLSRun(
                    runInfo,
                    stringLength,
                    out lsrunLength,
                    out textRunLength
                );
                break;
            }

            case Plsrun.ParaBreak:
            {
                //
                // Paragraph Separator ends the paragraph. Its bidi level must be the embedding level.
                //
                Debug.Assert(uniformBidiLevel == (Pap.RightToLeft ? 1 : 0));
                lsrun = CreateLineBreakLSRun(
                    runInfo,
                    stringLength,
                    out lsrunLength,
                    out textRunLength
                );
                break;
            }
            case Plsrun.Hidden:
            {
                // hidden run yields the same cp as its lscp
                lsrunLength = runInfo.Length - offsetToFirstChar;
                textRunLength = lsrunLength;
                lsrun = new LSRun(
                    runInfo,
                    Plsrun.Hidden,
                    PwchHidden,
                    textRunLength,
                    runInfo.OffsetToFirstCp,
                    (byte)uniformBidiLevel
                );

                break;
            }
        }

        if (lsrun != null)
        {
            Debug.Assert(lsrunLength > 0);

            if (lastBidiLevel != uniformBidiLevel) lastBidiLevel = CreateReverseLSRuns(uniformBidiLevel, lastBidiLevel);

            // Add the plsrun to the span vector.
            _plsrunVectorLatestPosition =
                PlsrunVector.SetValue(_lscchUpTo, lsrunLength, AddLSRun(lsrun), _plsrunVectorLatestPosition);
            _lscchUpTo += lsrunLength;
        }
    }


    private void CreateTextLSRuns(
        TextRunInfo runInfo,
        IList<TextEffect> textEffects,
        CultureInfo digitCulture,
        int offsetToFirstChar,
        int stringLength,
        int uniformBidiLevel,
        TextFormattingMode textFormattingMode,
        bool isSideways,
        ref int lastBidiLevel
    )
    {
        IList<TextShapeableSymbols> shapeables = null;


        if (runInfo.TextRun is ITextSymbols textSymbols)
        {
            var isRightToLeftParagraph = runInfo.TextModifierScope != null
                ? runInfo.TextModifierScope.TextModifier.FlowDirection == FlowDirection.RightToLeft
                : Settings.Pap.RightToLeft;

            shapeables = textSymbols.GetTextShapeableSymbols(
                Settings.Formatter.GlyphingCache,
                new CharacterBufferReference(
                    runInfo.CharacterBuffer, runInfo.OffsetToFirstChar + offsetToFirstChar
                ),
                stringLength,
                (uniformBidiLevel & 1) != 0, // Indicates the RTL based on the bidi level of text.
                isRightToLeftParagraph,
                digitCulture,
                runInfo.TextModifierScope,
                textFormattingMode,
                isSideways
            );
        }
        else
        {
            if (runInfo.TextRun is TextShapeableSymbols textShapeableSymbols)
                shapeables = new[] { textShapeableSymbols };
        }

        if (shapeables == null)
        {
            Debug.Assert(false);
            throw new NotSupportedException();
        }

        var realToIdeal = TextFormatterImp.ToIdeal;
        var ich = 0;

        var shapeablesCount = shapeables.Count;
        for (var i = 0; i < shapeablesCount; i++)
        {
            var shapeable = shapeables[i];

            var cch = shapeable.Length;
            Debug.Assert(cch > 0 && cch <= stringLength - ich);

            var currentBidiLevel = uniformBidiLevel;

            LSRun lsrun = new(
                runInfo,
                textEffects,
                Plsrun.Text,
                runInfo.OffsetToFirstCp + offsetToFirstChar + ich,
                cch,
                (int)Math.Round(realToIdeal * runInfo.TextRun.Properties.FontRenderingEmSize),
                runInfo.CharacterAttributeFlags,
                new CharacterBufferRange(runInfo.CharacterBuffer, runInfo.OffsetToFirstChar + offsetToFirstChar + ich,
                    cch),
                shapeable,
                realToIdeal,
                (byte)currentBidiLevel
            );

            if (currentBidiLevel != lastBidiLevel) lastBidiLevel = CreateReverseLSRuns(currentBidiLevel, lastBidiLevel);

            // set up an LSRun for each shapeable.
            _plsrunVectorLatestPosition =
                PlsrunVector.SetValue(_lscchUpTo, cch, AddLSRun(lsrun), _plsrunVectorLatestPosition);
            _lscchUpTo += cch;

            ich += cch;
        }
    }


    private LSRun CreateLineBreakLSRun(
        TextRunInfo runInfo,
        int stringLength,
        out int lsrunLength,
        out int textRunLength
    )
    {
        lsrunLength = stringLength;
        textRunLength = runInfo.Length;

        return new LSRun(
            runInfo,
            null, // No TextEffects on LineBreak
            runInfo.Plsrun,
            runInfo.OffsetToFirstCp,
            runInfo.Length,
            0, // emSize
            runInfo.CharacterAttributeFlags,
            new CharacterBufferRange(runInfo.CharacterBuffer, runInfo.OffsetToFirstChar, stringLength),
            null, // no shapebale
            TextFormatterImp.ToIdeal,
            (byte)(Pap.RightToLeft ? 1 : 0)
        );
    }


    private Plsrun AddLSRun(LSRun lsrun)
    {
        if (lsrun.Type < Plsrun.FormatAnchor) return lsrun.Type;

        var plsrun = (uint)LsrunList.Count + Plsrun.FormatAnchor;

        if (lsrun.IsSymbol) plsrun = MakePlsrunSymbol(plsrun);

        LsrunList.Add(lsrun);

        return plsrun;
    }


    internal int GetExternalCp(int lscp)
    {
        lscp -= _lscpFirstValue;

        SpanRider rider = new(PlsrunVector, _plsrunVectorLatestPosition, lscp - CpFirst);
        _plsrunVectorLatestPosition = rider.SpanPosition;

        return GetRun((Plsrun)rider.CurrentElement).OffsetToFirstCp +
            lscp - rider.CurrentSpanStart;
    }


    internal LSRun GetRun(Plsrun plsrun)
    {
        plsrun = ToIndex(plsrun);

        return (LSRun)(
            IsContent(plsrun) ? LsrunList[(int)(plsrun - Plsrun.FormatAnchor)] : ControlRuns[(int)plsrun]
        );
    }


    internal static bool IsMarker(Plsrun plsrun)
    {
        return (plsrun & Plsrun.IsMarker) != 0;
    }


    internal static Plsrun MakePlsrunMarker(Plsrun plsrun)
    {
        return plsrun | Plsrun.IsMarker;
    }


    internal static Plsrun MakePlsrunSymbol(Plsrun plsrun)
    {
        return plsrun | Plsrun.IsSymbol;
    }


    internal static Plsrun ToIndex(Plsrun plsrun)
    {
        return plsrun & Plsrun.UnmaskAll;
    }


    internal static bool IsContent(Plsrun plsrun)
    {
        plsrun = ToIndex(plsrun);
        return plsrun >= Plsrun.FormatAnchor;
    }


    internal static bool IsSpace(char ch)
    {
        return ch is ' ' or '\u00a0';
    }


    internal static bool IsStrong(char ch)
    {
        int unicodeClass = Classification.GetUnicodeClass(ch);
        var itemClass = (ItemClass)Classification.CharAttributeOf(unicodeClass).ItemClass;
        return itemClass == ItemClass.StrongClass;
    }


    internal static bool IsNewline(Plsrun plsrun)
    {
        return plsrun is Plsrun.LineBreak or Plsrun.ParaBreak;
    }

    internal static bool IsNewline(ushort flags)
    {
        return (flags & (ushort)CharacterAttributeFlags.CharacterLineBreak) != 0
               || (flags & (ushort)CharacterAttributeFlags.CharacterParaBreak) != 0;
    }


    internal void AdjustRunsVerticalOffset(
        int dcpLimit,
        int height,
        int baselineOffset,
        out int cellHeight,
        out int cellAscent
    )
    {
        // Following are all alignment point offsets from the baseline of the line.
        // Value grows positively in paragraph flow direction.
        var top = 0;
        var bottom = 0;
        var textTop = 0;
        var textBottom = 0;
        var super = 0;
        var sub = 0;
        var center = 0;

        ArrayList lsruns = new(3);

        // Find TextTop from all Baseline lsruns

        var dcp = 0;
        var i = 0;
        while (dcp < dcpLimit)
        {
            Debug.Assert(i < PlsrunVector.Count);

            var span = PlsrunVector[i++];
            var lsrun = GetRun((Plsrun)span.Element);

            if (lsrun.Type is Plsrun.Text
                or Plsrun.InlineObject)
            {
                if (lsrun.RunProp.BaselineAlignment == BaselineAlignment.Baseline)
                {
                    textTop = Math.Max(textTop, lsrun.BaselineOffset);
                    textBottom = Math.Max(textBottom, lsrun.Descent);
                }

                lsruns.Add(lsrun);
            }

            dcp += span.Length;
        }

        textTop = -textTop; // offset from the baseline in paragraph flow direction

        top = height > 0 ? -baselineOffset : textTop;

        // Finalize Bottom by ignoring all but Top, TextTop and Baseline lsruns

        foreach (LSRun lsrun in lsruns)
            switch (lsrun.RunProp.BaselineAlignment)
            {
                case BaselineAlignment.Top:
                    textBottom = Math.Max(textBottom, lsrun.Height + top);
                    break;

                case BaselineAlignment.TextTop:
                    textBottom = Math.Max(textBottom, lsrun.Height + textTop);
                    break;
            }

        bottom = height > 0 ? height - baselineOffset : textBottom;


        // hardcode the positions for now
        center = (top + bottom) / 2;
        sub = bottom / 2;
        super = top * 2 / 3;


        // Now move all lsruns according to its BaselineAlignment property

        cellAscent = 0;
        var cellDescent = 0;

        foreach (LSRun lsrun in lsruns)
        {
            var move = 0;

            switch (lsrun.RunProp.BaselineAlignment)
            {
                case BaselineAlignment.Top:
                    // lsrun top to line top
                    move = top + lsrun.BaselineOffset;
                    break;

                case BaselineAlignment.Bottom:
                    // lsrun bottom to line bottom
                    move = bottom - lsrun.Height + lsrun.BaselineOffset;
                    break;

                case BaselineAlignment.TextTop:
                    // lsrun top to line text top
                    move = textTop + lsrun.BaselineOffset;
                    break;

                case BaselineAlignment.TextBottom:
                    // lsrun bottom to line text bottom
                    move = textBottom - lsrun.Height + lsrun.BaselineOffset;
                    break;

                case BaselineAlignment.Center:
                    // lsrun center to line center
                    move = center - lsrun.Height / 2 + lsrun.BaselineOffset;
                    break;

                case BaselineAlignment.Superscript:
                    // lsrun baseline to line superscript
                    move = super;
                    break;

                case BaselineAlignment.Subscript:
                    // lsrun baseline to line subscript
                    move = sub;
                    break;
            }

            lsrun.Move(move);

            // Recalculate line ascent and descent
            cellAscent = Math.Max(cellAscent, lsrun.BaselineOffset - move);
            cellDescent = Math.Max(cellDescent, lsrun.Descent + move);
        }

        cellHeight = cellAscent + cellDescent;
    }


    internal char[] CollectRawWord(
        int lscpCurrent,
        bool isCurrentAtWordStart,
        bool isSideways,
        out int lscpChunk,
        out int lscchChunk,
        out CultureInfo textCulture,
        out int cchWordMax,
        out SpanVector<int> textVector
    )
    {
        // Fetch the lsrun containing the current position make sure
        // all LSCP before it are properly retained in plsrun vector.
        // We need this before we could reliably walk back the plsrun
        // vector to establish the chunk's start position in the following
        // step.

        textVector = new SpanVector<int>();
        textCulture = null;

        lscpChunk = lscpCurrent;
        lscchChunk = 0;
        cchWordMax = 0;


        var lsrun = FetchLSRun(
            lscpCurrent,
            Settings.Formatter.TextFormattingMode,
            isSideways,
            out var plsrun,
            out var lsrunOffset,
            out var lsrunLength
        );

        if (lsrun == null)
            return null;

        textCulture = lsrun.TextCulture;

        int lscpLim;
        var cchBefore = 0;

        if (!isCurrentAtWordStart && lscpChunk > CpFirst)
        {
            // The specified position may not be start of word.
            // Expand backward to the first non-space character following a space
            // before the current position. If the current position is already
            // at space, no skip is needed.

            SpanRider rider = new(PlsrunVector, _plsrunVectorLatestPosition);

            do
            {
                rider.At(lscpChunk - CpFirst - 1);

                lscpLim = rider.CurrentSpanStart + CpFirst;

                lsrun = GetRun((Plsrun)rider.CurrentElement);

                if (IsNewline(lsrun.Type)
                    || lsrun.Type == Plsrun.InlineObject)
                    // Stop expanding due to hard break
                    break;

                if (lsrun.Type == Plsrun.Text)
                {
                    if (!lsrun.TextCulture.Equals(textCulture))
                        // Stop expanding due to change of text culture
                        break;

                    var cchLim = lscpChunk - lscpLim;
                    var ichFirst = lsrun.OffsetToFirstChar + lscpChunk - CpFirst - rider.CurrentSpanStart;
                    var cch = 0;

                    // Skip all non-space characters until a space is found
                    while (cch < cchLim && !IsSpace(lsrun.CharacterBuffer[ichFirst - cch - 1]))
                        cch++;

                    cchBefore += cch;

                    if (cch < cchLim)
                    {
                        // Start of chunk is found
                        lscpChunk -= cch;
                        break;
                    }
                }

                // Reposition start of chunk to the beginning of the current run and continue expanding
                Invariant.Assert(lscpLim < lscpChunk);
                lscpChunk = lscpLim;
            } while (lscpChunk > CpFirst && cchBefore <= MaxCchWordToHyphenate);

            _plsrunVectorLatestPosition = rider.SpanPosition;
        }

        if (cchBefore > MaxCchWordToHyphenate)
            // The word is unusually long. This is already a situation we dont want
            // bring hyphenation into the picture.
            return null;


        // Expand forward from the beginning of a word to the end of the word.
        // If the start position is already at space, skip passed all leading spaces

        StringBuilder stringBuilder = null;
        var lscp = lscpChunk;
        var cchText = 0;
        var cchLastWord = 0;

        do
        {
            lsrun = FetchLSRun(
                lscp,
                Settings.Formatter.TextFormattingMode,
                isSideways,
                out plsrun,
                out lsrunOffset,
                out lsrunLength
            );

            if (lsrun == null)
                return null;

            lscpLim = lscp + lsrunLength;

            if (IsNewline(lsrun.Type)
                || lsrun.Type == Plsrun.InlineObject)
                // Stop expanding due to hard break
                break;

            if (lsrun.Type == Plsrun.Text)
            {
                if (!lsrun.TextCulture.Equals(textCulture))
                    // Stop expanding due to change of text culture
                    break;

                var cchLim = lscpLim - lscp;
                var ichFirst = lsrun.OffsetToFirstChar + lsrun.Length - lsrunLength;
                var cch = 0;

                if (cchText == 0)
                    // Skip all leading spaces
                    while (cch < cchLim && IsSpace(lsrun.CharacterBuffer[ichFirst + cch]))
                        cch++;

                // Skip all non-space characters until a following space is found
                char ch;
                var cchWord = cchLastWord;

                while (cch < cchLim
                       && cchText + cch < MaxCchWordToHyphenate
                       && !IsSpace(ch = lsrun.CharacterBuffer[ichFirst + cch]))
                {
                    cch++;

                    if (IsStrong(ch))
                    {
                        cchWord++;
                    }
                    else
                    {
                        // Non-strong character marks the end of the current word length,
                        // Keep the length of the greatest length word found so far.
                        if (cchWord > cchWordMax)
                            cchWordMax = cchWord;

                        cchWord = 0;
                    }
                }

                // Keep the length so far of the last word found.
                cchLastWord = cchWord;

                if (cchLastWord > cchWordMax)
                    // Keep the length of the greatest length word found so far.
                    cchWordMax = cchLastWord;

                stringBuilder ??= new StringBuilder();

                // Gathering the raw text
                lsrun.CharacterBuffer.AppendToStringBuilder(stringBuilder, ichFirst, cch);

                // Keep the map between indices to raw text and its correspondent LSCP
                textVector.Set(cchText, cch, lscp - lscpChunk);

                cchText += cch;

                if (cch < cchLim)
                {
                    // End of chunk is found
                    lscp += cch;
                    break;
                }
            }

            Invariant.Assert(lscpLim > lscp);
            lscp = lscpLim;
        } while (cchText < MaxCchWordToHyphenate);

        if (stringBuilder == null)
            return null;

        lscchChunk = lscp - lscpChunk;
        Invariant.Assert(stringBuilder.Length == cchText);

        var rawText = new char[stringBuilder.Length];
        stringBuilder.CopyTo(0, rawText, 0, rawText.Length);
        return rawText;
    }


    internal TextEmbeddedObjectMetrics FormatTextObject(
        TextEmbeddedObject textObject,
        int cpFirst,
        int currentPosition,
        int rightMargin
    )
    {
        _textObjectMetricsVector ??= new SpanVector(null);

        SpanRider rider = new(_textObjectMetricsVector);
        rider.At(cpFirst);

        var metrics = (TextEmbeddedObjectMetrics)rider.CurrentElement;

        if (metrics == null)
        {
            var widthLeft = FormatWidth - currentPosition;

            if (widthLeft <= 0)
                // we're formatting this object outside the actual column width,
                // we give the host the max width from the current position up
                // to the margin.
                widthLeft = rightMargin - FormatWidth;

            metrics = textObject.Format(Settings.Formatter.IdealToReal(widthLeft, Settings.TextSource.PixelsPerDip));

            if (double.IsPositiveInfinity(metrics.Width))
                // If the inline object has Width to be positive infinity, trim the width to
                // the maximum value that LS can handle.
                metrics = new TextEmbeddedObjectMetrics(
                    Settings.Formatter.IdealToReal(Constants.IdealInfiniteWidth - currentPosition,
                        Settings.TextSource.PixelsPerDip),
                    metrics.Height,
                    metrics.Baseline
                );
            else if (metrics.Width > Settings.Formatter.IdealToReal(Constants.IdealInfiniteWidth - currentPosition,
                         Settings.TextSource.PixelsPerDip))
                // LS cannot compute value greater than its maximum computable value
                throw new ArgumentException(SR.TextObjectMetrics_WidthOutOfRange);

            _textObjectMetricsVector.SetReference(cpFirst, textObject.Length, metrics);
        }

        Debug.Assert(metrics != null);
        return metrics;
    }

    private struct TextEffectBoundary : IComparable<TextEffectBoundary>
    {
        internal TextEffectBoundary(int position, bool isStart)
        {
            Position = position;
            IsStart = isStart;
        }

        internal int Position { get; }

        internal bool IsStart { get; }

        public int CompareTo(TextEffectBoundary other)
        {
            if (Position != other.Position)
                return Position - other.Position;

            if (IsStart == other.IsStart) return 0;

            // Starting edge is always in front.
            return IsStart ? -1 : 1;
        }
    }

    [Flags]
    private enum NumberContext
    {
        Unknown = 0,

        Arabic = 0x0001,
        European = 0x0002,
        Mask = 0x0003,

        FromLetter = 0x0004,
        FromFlowDirection = 0x0008
    }


    //
    internal enum ObjectId : ushort
    {
        Reverse = 0,
        MaxNative = 1,
        InlineObject = 1,
        Max = 2,
        Text_chp = 0xffff
    }
}

internal sealed class BidiState : Bidi.State
{
    private readonly int _cpFirstScope; // The first Cp of the current scope. GetLastStrong() should not go beyond it.

    private readonly FormatSettings _settings;
    private int _cpFirst;

    public BidiState(FormatSettings settings, int cpFirst)
        : this(settings, cpFirst, null)
    {
    }

    public BidiState(FormatSettings settings, int cpFirst, TextModifierScope modifierScope)
        : base(settings.Pap.RightToLeft)
    {
        _settings = settings;
        _cpFirst = cpFirst;

        NumberClass = DirectionClass.ClassInvalid;
        StrongCharClass = DirectionClass.ClassInvalid;


        // find the top most scope that has the direction embedding
        while (modifierScope != null && !modifierScope.TextModifier.HasDirectionalEmbedding)
            modifierScope = modifierScope.ParentScope;

        if (modifierScope != null)
        {
            _cpFirstScope = modifierScope.TextSourceCharacterIndex;

            // Initialize Bidi stack base on modifier scope
            Bidi.BidiStack stack = new();
            stack.Init(LevelStack);

            ushort overflowLevels = 0;
            InitLevelStackFromModifierScope(stack, modifierScope, ref overflowLevels);

            LevelStack = stack.GetData();
            Overflow = overflowLevels;
        }
    }

    internal byte CurrentLevel => Bidi.BidiStack.GetMaximumLevel(LevelStack);


    public override DirectionClass LastNumberClass
    {
        get
        {
            if (NumberClass == DirectionClass.ClassInvalid) GetLastDirectionClasses();

            return NumberClass;
        }

        set => NumberClass = value;
    }


    public override DirectionClass LastStrongClass
    {
        get
        {
            if (StrongCharClass == DirectionClass.ClassInvalid) GetLastDirectionClasses();
            return StrongCharClass;
        }

        set
        {
            StrongCharClass = value;
            NumberClass = value;
        }
    }


    internal void SetLastDirectionClassesAtLevelChange()
    {
        if ((CurrentLevel & 1) == 0)
        {
            LastStrongClass = DirectionClass.Left;
            LastNumberClass = DirectionClass.Left;
        }
        else
        {
            LastStrongClass = DirectionClass.ArabicLetter;
            LastNumberClass = DirectionClass.ArabicNumber;
        }
    }


    private void GetLastDirectionClasses()
    {
        var strongClass = DirectionClass.ClassInvalid;
        var numberClass = DirectionClass.ClassInvalid;

        // It is a flag to indicate whether to continue calling GetPrecedingText.
        // Because Bidi algorithm works within a paragraph only, we should terminate the
        // loop at paragraph boundary and fall back to the appropriate defaults.

        var continueScanning = true;

        while (continueScanning && _cpFirst > _cpFirstScope)
        {
            var textSpan = _settings.GetPrecedingText(_cpFirst);
            var charString = textSpan.Value;

            if (textSpan.Length <= 0) break; // stop when preceding text span has length 0.

            if (!charString.CharacterBufferRange.IsEmpty)
            {
                continueScanning = Bidi.GetLastStongAndNumberClass(
                    charString.CharacterBufferRange,
                    ref strongClass,
                    ref numberClass
                );

                if (strongClass != DirectionClass.ClassInvalid)
                {
                    StrongCharClass = strongClass;

                    if (NumberClass == DirectionClass.ClassInvalid)
                    {
                        if (numberClass == DirectionClass.EuropeanNumber)
                            // Override EuropeanNumber class as appropriate.
                            numberClass =
                                GetEuropeanNumberClassOverride(
                                    CultureMapper.GetSpecificCulture(charString.CultureInfo));

                        NumberClass = numberClass;
                    }

                    break;
                }
            }

            _cpFirst -= textSpan.Length;
        }


        // If we don't have the strong class and/or number class, select appropriate defaults
        // according to the base bidi level.
        //
        // To determine the base bidi level, we look at bit 0 if the LevelStack. This is NOT
        // an even/odd test. LevelStack is an array of bits corresponding to all of the bidl
        // levels on the stack. Thus, bit 0 is set if and only if the base bidi level is zero,
        // i.e., it's a left-to-right paragraph.

        if (strongClass == DirectionClass.ClassInvalid)
            StrongCharClass = (CurrentLevel & 1) == 0 ? DirectionClass.Left : DirectionClass.ArabicLetter;

        if (numberClass == DirectionClass.ClassInvalid)
            NumberClass = (CurrentLevel & 1) == 0 ? DirectionClass.Left : DirectionClass.ArabicNumber;
    }

    private static void InitLevelStackFromModifierScope(
        Bidi.BidiStack stack,
        TextModifierScope scope,
        ref ushort overflowLevels
    )
    {
        Stack<TextModifier> directionalEmbeddingStack = new(32);

        for (var currentScope = scope; currentScope != null; currentScope = currentScope.ParentScope)
            if (currentScope.TextModifier.HasDirectionalEmbedding)
                directionalEmbeddingStack.Push(currentScope.TextModifier);

        while (directionalEmbeddingStack.Count > 0)
        {
            var modifier = directionalEmbeddingStack.Pop();

            if (overflowLevels > 0)
                // Bidi level stack overflows. Just increment the bidi stack overflow number
                overflowLevels++;
            else if (!stack.Push(modifier.FlowDirection == FlowDirection.LeftToRight))
                // Push stack not successful. Stack starts to overflow.
                overflowLevels = 1;
        }
    }

    internal DirectionClass GetEuropeanNumberClassOverride(CultureInfo cultureInfo)
    {
        if (cultureInfo != null
            && ((cultureInfo.LCID & 0xFF) == 0x01 // Arabic culture
                || (cultureInfo.LCID & 0xFF) == 0x29 // Farsi culture
            )
            && (CurrentLevel & 1) != 0 // RTL flow direction
           )
            return DirectionClass.ArabicNumber;

        return DirectionClass.EuropeanNumber;
    }
}