// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//  Contents:  Cache object of paragraph content used to improve performance
//             of optimal paragraph formatting
//
//  Spec:      Text Formatting API.doc

using MS.Internal;
using MS.Internal.TextFormatting;

namespace System.Windows.Media.TextFormatting;

#if OPTIMALBREAK_API
public sealed class TextParagraphCache : IDisposable
#else
internal sealed class TextParagraphCache : IDisposable
#endif
{
    private readonly int _finiteFormatWidth; // finite formatting ideal width

    private readonly bool
        _penalizedAsJustified; // flag indicating whether the paragraph should be penalized as fully-justified one


    internal TextParagraphCache(
        FormatSettings settings,
        int firstCharIndex,
        int paragraphWidth
    )
    {
        Invariant.Assert(settings != null);

        // create full text
        _finiteFormatWidth = settings.GetFiniteFormatWidth(paragraphWidth);
        FullText = FullTextState.Create(settings, firstCharIndex, _finiteFormatWidth);

        // acquiring LS context
        var context = settings.Formatter.AcquireContext(FullText, IntPtr.Zero);

        FullText.SetTabs(context);

        var ploparabreakValue = IntPtr.Zero;

        var lserr = context.CreateParaBreakingSession(
            firstCharIndex,
            _finiteFormatWidth,
            // breakrec is not needed before the first cp of para cache
            // since we handle Bidi break ourselves.
            IntPtr.Zero,
            ref ploparabreakValue,
            ref _penalizedAsJustified
        );

        // get the exception in context before it is released
        var callbackException = context.CallbackException;

        // release the context
        context.Release();

        if (lserr != LsErr.None)
        {
            GC.SuppressFinalize(this);
            if (callbackException != null)
                // rethrow exception thrown in callbacks
                throw new InvalidOperationException(SR.Format(SR.CreateParaBreakingSessionFailure, lserr),
                    callbackException);

            // throw with LS error codes
            TextFormatterContext.ThrowExceptionFromLsError(SR.Format(SR.CreateParaBreakingSessionFailure, lserr),
                lserr);
        }

        Ploparabreak = ploparabreakValue;

        // keep context alive till here
        GC.KeepAlive(context);
    }

    internal FullTextState FullText { get; }

    internal IntPtr Ploparabreak { get; private set; }


    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }


    ~TextParagraphCache()
    {
        Dispose(false);
    }


    internal IList<TextBreakpoint> FormatBreakpoints(
        int firstCharIndex,
        TextLineBreak previousLineBreak,
        IntPtr breakpointRestrictionHandle,
        double maxLineWidth,
        out int bestFitIndex
    )
    {
        // format all potential breakpoints starting from the specified firstCharIndex.
        // The number of breakpoints returned is restricted by penaltyRestriction.
        return FullTextBreakpoint.CreateMultiple(
            this,
            firstCharIndex,
            VerifyMaxLineWidth(maxLineWidth),
            previousLineBreak,
            breakpointRestrictionHandle,
            out bestFitIndex
        );
    }


    private void Dispose(bool disposing)
    {
        if (Ploparabreak != IntPtr.Zero)
        {
            UnsafeNativeMethods.LoDisposeParaBreakingSession(Ploparabreak, !disposing);

            Ploparabreak = IntPtr.Zero;
            GC.KeepAlive(this);
        }
    }

    private int VerifyMaxLineWidth(double maxLineWidth)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(maxLineWidth, double.NaN);

        if (maxLineWidth == 0 || double.IsPositiveInfinity(maxLineWidth))
            // consider 0 or positive infinity as maximum ideal width
            return Constants.IdealInfiniteWidth;

        ArgumentOutOfRangeException.ThrowIfNegative(maxLineWidth);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maxLineWidth, Constants.RealInfiniteWidth);

        // convert real value to ideal value
        return TextFormatterImp.RealToIdeal(maxLineWidth);
    }
}