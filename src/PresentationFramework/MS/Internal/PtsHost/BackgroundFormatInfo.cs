// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
//
// Description: Background format information
//


using System.Windows.Threading;
using MS.Internal.Documents;
// FlowDocumentFormatter

// DispatcherTimer

namespace MS.Internal.PtsHost;

internal sealed class BackgroundFormatInfo
{
    private const uint _throttleBackgroundSeconds = 2;

    private const uint _stopTimeDelta = 200;

    private readonly StructuralCache _structuralCache;

    private IFlowDocumentFormatter _pendingBackgroundFormatter;

    private DispatcherTimer _throttleBackgroundTimer;

    private DateTime _throttleTimeout = DateTime.UtcNow;


    internal BackgroundFormatInfo(StructuralCache structuralCache)
    {
        _structuralCache = structuralCache;
    }


    internal int LastCPUninterruptible { get; private set; }

    internal DateTime BackgroundFormatStopTime { get; private set; }

    internal int CchAllText { get; private set; }

    internal static bool IsBackgroundFormatEnabled { get; } = true;

    internal bool DoesFinalDTRCoverRestOfText { get; private set; }

    internal int CPInterrupted { get; set; }

    internal double ViewportHeight { get; set; }


    internal void UpdateBackgroundFormatInfo()
    {
        CPInterrupted = -1;
        LastCPUninterruptible = 0;
        DoesFinalDTRCoverRestOfText = false;

        CchAllText = _structuralCache.TextContainer.SymbolCount;

        if (_structuralCache.DtrList != null)
        {
            var positionsAdded = 0;

            // Sum for all dtrs but the last
            for (var dtrIndex = 0; dtrIndex < _structuralCache.DtrList.Length - 1; dtrIndex++)
                positionsAdded += _structuralCache.DtrList[dtrIndex].PositionsAdded -
                                  _structuralCache.DtrList[dtrIndex].PositionsRemoved;

            var dtrLast = _structuralCache.DtrList[_structuralCache.DtrList.Length - 1];

            if (dtrLast.StartIndex + positionsAdded + dtrLast.PositionsAdded >= CchAllText)
            {
                DoesFinalDTRCoverRestOfText = true;
                LastCPUninterruptible = dtrLast.StartIndex + positionsAdded;
            }
        }
        else
        {
            DoesFinalDTRCoverRestOfText = true;
        }

        // And set a good stop time for formatting
        BackgroundFormatStopTime = DateTime.UtcNow.AddMilliseconds(_stopTimeDelta);
    }

    internal void ThrottleBackgroundFormatting()
    {
        if (_throttleBackgroundTimer == null)
        {
            // Start up a timer.  Until the timer fires, we'll disable
            // all background layout.  This leaves the control responsive
            // to user input.
            _throttleBackgroundTimer = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = new TimeSpan(0, 0, (int)_throttleBackgroundSeconds)
            };
            _throttleBackgroundTimer.Tick += OnThrottleBackgroundTimeout;
        }
        else
        {
            // Reset the timer.
            _throttleBackgroundTimer.Stop();
        }

        _throttleBackgroundTimer.Start();
    }

    internal void BackgroundFormat(IFlowDocumentFormatter formatter, bool ignoreThrottle)
    {
        if (_throttleBackgroundTimer == null)
            formatter.OnContentInvalidated(true);
        else if (ignoreThrottle)
            OnThrottleBackgroundTimeout(null, EventArgs.Empty);
        else
            // If we had recent user input, wait until the timeout passes
            // to invalidate.
            _pendingBackgroundFormatter = formatter;
    }


    // Callback for the background layout throttle timer.
    // Resumes backgound layout.
    private void OnThrottleBackgroundTimeout(object sender, EventArgs e)
    {
        _throttleBackgroundTimer.Stop();
        _throttleBackgroundTimer = null;

        if (_pendingBackgroundFormatter != null)
        {
            BackgroundFormat(_pendingBackgroundFormatter, true /* ignoreThrottle */);
            _pendingBackgroundFormatter = null;
        }
    }
}