// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Media.TextFormatting;

namespace MS.Internal.TextFormatting;

internal sealed class FullTextBreakpoint : TextBreakpoint
{
    private bool _isDisposed; // flag indicates whether this object is disposed
    private TextMetrics _metrics; // full text metrics

    private IntPtr
        _penaltyResource; // unsafe handle to the internal factors used to determines penalty of the break. By default, the lifetime of this resource is managed by _ploline.

    private IntPtr _ploline; // native object representing this break


    private FullTextBreakpoint(
        FullTextState fullText,
        int firstCharIndex,
        int maxLineWidth,
        ref LsBreaks lsbreaks,
        int breakIndex
    ) : this()
    {
        // According to antons: PTS only uses the width of a feasible break to avoid
        // clipping in subpage. At the moment, there is no good solution as of how
        // PTS client would be able to compute this width efficiently using LS. 
        // The work around - although could be conceived would simply be too slow.
        // The width should therefore be set to the paragraph width for the time being.
        //
        // Client of text formatter would simply pass the value of TextBreakpoint.Width
        // back to PTS pfnFormatLineVariants call.
        LsLineWidths lineWidths = new()
        {
            upLimLine = maxLineWidth,
            upStartMainText = fullText.TextStore.Settings.TextIndent
        };
        lineWidths.upStartMarker = lineWidths.upStartMainText;
        lineWidths.upStartTrailing = lineWidths.upLimLine;
        lineWidths.upMinStartTrailing = lineWidths.upStartTrailing;

        // construct the correspondent text metrics
        unsafe
        {
            _metrics.Compute(
                fullText,
                firstCharIndex,
                maxLineWidth,
                null, // collapsingSymbol
                ref lineWidths,
                &lsbreaks.plslinfoArray[breakIndex]
            );

            _ploline = lsbreaks.pplolineArray[breakIndex];

            // keep the line penalty handle
            _penaltyResource = lsbreaks.plinepenaltyArray[breakIndex];

            if (lsbreaks.plslinfoArray[breakIndex].fForcedBreak != 0)
                IsTruncated = true;
        }
    }


    private FullTextBreakpoint()
    {
        _metrics = new TextMetrics();
    }


    public override bool IsTruncated { get; }


    public override int Length => _metrics.Length;


    public override int DependentLength => _metrics.DependentLength;


    public override int NewlineLength => _metrics.NewlineLength;


    public override double Start => _metrics.Start;


    public override double Width => _metrics.Width;


    public override double WidthIncludingTrailingWhitespace => _metrics.WidthIncludingTrailingWhitespace;


    public override double Height => _metrics.Height;


    public override double TextHeight => _metrics.TextHeight;


    public override double Baseline => _metrics.Baseline;


    public override double TextBaseline => _metrics.TextBaseline;


    public override double MarkerBaseline => _metrics.MarkerBaseline;


    public override double MarkerHeight => _metrics.MarkerHeight;


    internal static IList<TextBreakpoint> CreateMultiple(
        TextParagraphCache paragraphCache,
        int firstCharIndex,
        int maxLineWidth,
        TextLineBreak previousLineBreak,
        IntPtr penaltyRestriction,
        out int bestFitIndex
    )
    {
        Invariant.Assert(paragraphCache != null);

        // grab full text state from paragraph cache
        var fullText = paragraphCache.FullText;
        Invariant.Assert(fullText != null);

        var settings = fullText.TextStore.Settings;
        Invariant.Assert(settings != null);

        // update formatting parameters at line start
        settings.UpdateSettingsForCurrentLine(
            maxLineWidth,
            previousLineBreak,
            firstCharIndex == fullText.TextStore.CpFirst
        );

        Invariant.Assert(settings.Formatter != null);

        // acquiring LS context
        var context = settings.Formatter.AcquireContext(fullText, IntPtr.Zero);

        var previousBreakRecord = IntPtr.Zero;
        if (settings.PreviousLineBreak != null)
            previousBreakRecord = settings.PreviousLineBreak.BreakRecord;

        // need not consider marker as tab since marker does not affect line metrics and it wasnt drawn.
        fullText.SetTabs(context);

        LsBreaks lsbreaks = new();

        var lserr = context.CreateBreaks(
            fullText.GetBreakpointInternalCp(firstCharIndex),
            previousBreakRecord,
            paragraphCache.Ploparabreak, // para breaking session
            penaltyRestriction,
            ref lsbreaks,
            out bestFitIndex
        );

        // get the exception in context before it is released
        var callbackException = context.CallbackException;

        // release the context
        context.Release();

        if (lserr != LsErr.None)
        {
            if (callbackException != null)
                // rethrow exception thrown in callbacks
                throw callbackException;

            // throw with LS error codes
            TextFormatterContext.ThrowExceptionFromLsError(SR.Format(SR.CreateBreaksFailure, lserr), lserr);
        }

        // keep context alive at least till here
        GC.KeepAlive(context);

        var breakpoints = new TextBreakpoint[lsbreaks.cBreaks];

        for (var i = 0; i < lsbreaks.cBreaks; i++)
            breakpoints[i] = new FullTextBreakpoint(
                fullText,
                firstCharIndex,
                maxLineWidth,
                ref lsbreaks,
                i // the current break
            );

        return breakpoints;
    }


    ~FullTextBreakpoint()
    {
        Dispose(false);
    }


    protected override void Dispose(bool disposing)
    {
        if (_ploline != IntPtr.Zero)
        {
            UnsafeNativeMethods.LoDisposeLine(_ploline, !disposing);
            _ploline = IntPtr.Zero;
            _penaltyResource = IntPtr.Zero;
            _isDisposed = true;
            GC.KeepAlive(this);
        }
    }


    public override TextLineBreak GetTextLineBreak()
    {
        if (_isDisposed) throw new ObjectDisposedException(SR.TextBreakpointHasBeenDisposed);
        return _metrics.GetTextLineBreak(_ploline);
    }


    internal override IntPtr GetTextPenaltyResource()
    {
        if (_isDisposed) throw new ObjectDisposedException(SR.TextBreakpointHasBeenDisposed);

        var lserr = UnsafeNativeMethods.LoRelievePenaltyResource(_ploline);
        if (lserr != LsErr.None)
            TextFormatterContext.ThrowExceptionFromLsError(SR.Format(SR.RelievePenaltyResourceFailure, lserr), lserr);

        return _penaltyResource;
    }
}