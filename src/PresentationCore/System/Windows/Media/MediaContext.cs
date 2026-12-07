// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Threading;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using System.Windows.Media.Composition;
using System.Windows.Threading;
using MS.Internal;
using MS.Utility;

namespace System.Windows.Media;

internal partial class MediaContext : DispatcherObject, IDisposable, IClock
{
    private const long MaxTicksWithoutInput = TimeSpan.TicksPerSecond / 2;

    //
    // The ID associated with a render dispatch.  This is used to track
    // renders, and is used by the realization cache to determine
    // uniqueness of realizations, and across the UI and UCE threads
    // in ETW trace events.
    //
    private static int _contextRenderID;

    private static readonly long _perfCounterFreq;
    private readonly DispatcherOperationCallback _animRenderMessage;

    private readonly DispatcherTimer _estimatedNextVSyncTimer;
    private readonly DispatcherOperationCallback _inputMarkerMessage;

    private readonly bool _isDisconnecting = false;

    // The top-level hidden notification window that is used to receive
    // and forward broadcast messages
    private readonly MediaContextNotificationWindow _notificationWindow;
    private readonly DispatcherTimer _promoteRenderOpToInput;
    private readonly DispatcherTimer _promoteRenderOpToRender;
    private readonly DispatcherOperationCallback _renderMessage;
    private readonly DispatcherOperationCallback _renderModeMessage;

    // Time to wait for unthrottled renders
    private readonly TimeSpan _timeDelay = TimeSpan.FromMilliseconds(10);

    private int _adjustedRefreshRate;

    private int _animationRenderRate;

    private long _averagePresentationInterval;

    private BoundsDrawingContextWalker _cachedBoundsDrawingContextWalker = new();

    private ChannelManager _channelManager;

    // A flag to determine if RenderComplete event is raised. We only
    // raise the event if Render + Commit happens.
    //
    // Note: If the event is added every time in the middle of Render
    // and Commit, then RenderComplete will starve.
    private bool _commitPendingAfterRender;

    private Guid _contextGuid;

    private DispatcherOperation _currentRenderOp;

    private DUCE.ChannelSet? _currentRenderingChannel;

    private EventHandler _destroyHandler;

    private int _displayRefreshRate;

    private TimeSpan _estimatedNextPresentationTime;
    private DispatcherOperation _inputMarkerOp;

    private InterlockState _interlockState;

    private FrugalObjectList<InvokeOnRenderCallback> _invokeOnRenderCallbacks;

    private bool _isDisposed;

    private bool _isRendering;

    private long _lastCommitTime;

    private long _lastInputMarkerTime;

    private MIL_PRESENTATION_RESULTS _lastPresentationResults =
        MIL_PRESENTATION_RESULTS.MIL_PRESENTATION_VSYNC_UNSUPPORTED;

    private long _lastPresentationTime;

    // List of pending loaded event dispatcher operations
    private FrugalObjectList<LoadedOrUnloadedOperation> _loadedOrUnloadedPendingOperations;

    private bool _needToCommitChannel;

    private int _readOnlyAccessCounter;

    private HashSet<ICompositionTarget> _registeredICompositionTargets;

    // The render tier associated with this MediaContext. This is updated
    // when channels are created.

    private DUCE.Resource _uceEtwEvent;

    static MediaContext()
    {
        long qpcCurrentTime;

#if WPF_XPLAT
        _perfCounterFreq = Stopwatch.Frequency;
        qpcCurrentTime = Stopwatch.GetTimestamp();
#else
        SafeNativeMethods.QueryPerformanceFrequency(out _perfCounterFreq);

        if (IsClockSupported)
        {
            SafeNativeMethods.QueryPerformanceCounter(out qpcCurrentTime);
        }
        else
        {
            qpcCurrentTime = 0;
        }
#endif

        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordGraphics, EventTrace.Event.WClientQPCFrequency,
            _perfCounterFreq, qpcCurrentTime);
    }


    internal MediaContext(Dispatcher dispatcher)
    {
        // We create exactly one MediaContext per thread. This is the one
        // for this thread
        Debug.Assert(dispatcher.Reserved0 == null);

        // Initialize frame time information
        if (IsClockSupported)
        {
#if WPF_XPLAT
            _lastPresentationTime = Stopwatch.GetTimestamp();
#else
            SafeNativeMethods.QueryPerformanceCounter(out _lastPresentationTime);
#endif
            _estimatedNextPresentationTime = TimeSpan.FromTicks(CountsToTicks(_lastPresentationTime));
        }

        // Generate a unique id for our context so that we can pass this along to
        // CreateHWNDRenderTarget
        _contextGuid = Guid.NewGuid();

        // Create a dictionary in which we manage the CompositionTargets.
        _registeredICompositionTargets = new HashSet<ICompositionTarget>();

        _renderModeMessage = InvalidateRenderMode;

        // Create a notification window to listen for broadcast window messages
        _notificationWindow = new MediaContextNotificationWindow(this);

        // Connect to the MediaSystem.
        if (MediaSystem.Startup(this)) IsConnected = MediaSystem.ConnectChannels(this);

        // Subscribe to the OnDestroyContext event so that we can cleanup our state.
        _destroyHandler = OnDestroyContext;
        Dispatcher.ShutdownFinished += _destroyHandler;

        _renderMessage = RenderMessageHandler;
        _animRenderMessage = AnimatedRenderMessageHandler;
        _inputMarkerMessage = InputMarkerMessageHandler;

        // We hold off connecting ourselves to the dispatcher until we are sure that
        // initialization will complete successfully.  In rare cases, function calls
        // earlier in this constructor throw exceptions, resulting in the MediaContext
        // being left in an uninitialized state; however, the Dispatcher could call methods
        // on the MediaContext, resulting in unpredictable behaviour.

        //
        // NOTE: We must attach to the Dispatcher before creating a TimeManager,
        // otherwise we will create a circular function loop where TimeManager attempts
        // to create a Clock, which attempts to locate a MediaContext, which attempts to
        // create a TimeManager, resulting in a stack overflow.


        dispatcher.Reserved0 = this;

        TimeManager = new TimeManager();
        TimeManager.Start();
        TimeManager.NeedTickSooner += OnNeedTickSooner;

        _promoteRenderOpToInput = new DispatcherTimer(DispatcherPriority.Render);
        _promoteRenderOpToInput.Tick += PromoteRenderOpToInput;
        _promoteRenderOpToRender = new DispatcherTimer(DispatcherPriority.Render);
        _promoteRenderOpToRender.Tick += PromoteRenderOpToRender;
        _estimatedNextVSyncTimer = new DispatcherTimer(DispatcherPriority.Render);
        _estimatedNextVSyncTimer.Tick += EstimatedNextVSyncTimeExpired;

        _commitPendingAfterRender = false;
    }

    internal static bool IsClockSupported => _perfCounterFreq != 0;


    internal static bool ShouldRenderEvenWhenNoDisplayDevicesAreAvailable { get; } =
        !Environment.UserInteractive
            ? // IF DisplayDevicesNotAvailable && IsNonInteractiveWindowStation/IsService...
            !CoreAppContextSwitches.ShouldNotRenderInNonInteractiveWindowStation
            : // THEN render by default, allow ShouldNotRender AppContext override
            CoreAppContextSwitches
                .ShouldRenderEvenWhenNoDisplayDevicesAreAvailable; // ELSE do not render by default, allow ShouldRender AppContext override

    internal int Tier { get; private set; }

    internal uint PixelShaderVersion { get; private set; }

    internal uint MaxPixelShader30InstructionSlots { get; private set; }

    internal bool HasSSE2Support { get; private set; }

    internal Size MaxTextureSize { get; private set; }


    private bool HasCommittedThisVBlankInterval
    {
        get
        {
            if (_animationRenderRate == 0)
                return false;

            // is our last commit within 1 refresh period of our current time?
            // Need to investigate if throttling will break this
            if (CurrentTicks - _lastCommitTime < RefreshPeriod)
                // if the last commit is later than the last presentation, then we
                // have committed a frame and haven't been notified of it yet.
                // in this case, we dont want to commit the channel again
                if (_lastCommitTime > CountsToTicks(_lastPresentationTime))
                    return true;

            return false;
        }
    }


    internal static long CurrentTicks
    {
        get
        {
#if WPF_XPLAT
            var counts = Stopwatch.GetTimestamp();
#else
            long counts;
            SafeNativeMethods.QueryPerformanceCounter(out counts);
#endif
            return CountsToTicks(counts);
        }
    }

    //
    //private long CurrentTimeInMs
    //{
    //    get
    //    {
    //        return CurrentTicks / TimeSpan.TicksPerMillisecond;
    //    }
    //}
    //

    private long RefreshPeriod => TimeSpan.TicksPerSecond / _animationRenderRate;

    internal static MediaContext CurrentMediaContext => From(Dispatcher.CurrentDispatcher);

    private int InvokeOnRenderCallbacksCount => _invokeOnRenderCallbacks != null ? _invokeOnRenderCallbacks.Count : 0;

    internal bool WriteAccessEnabled => _readOnlyAccessCounter <= 0;

    internal TimeManager TimeManager { get; private set; }


    internal DUCE.Channel Channel => _channelManager.Channel;

    internal DUCE.Channel OutOfBandChannel => _channelManager.OutOfBandChannel;


    internal bool IsConnected { get; }

    private bool InterlockIsWaiting =>
        _interlockState is InterlockState.WaitingForNextFrame or
            InterlockState.WaitingForResponse;

    private bool InterlockIsEnabled =>
        _interlockState is not InterlockState.Disabled
            and not InterlockState.RequestedStart;

    TimeSpan IClock.CurrentTime
    {
        get
        {
            Debug.Assert(IsClockSupported,
                "MediaContext.CurrentTime called when QueryPerformaceCounter is not supported");

#if WPF_XPLAT
            var counts = Stopwatch.GetTimestamp();
#else
            long counts;
            SafeNativeMethods.QueryPerformanceCounter(out counts);
#endif

            var countsTicks = CountsToTicks(counts);

            if (_interlockState != InterlockState.Disabled)
            {
                //
                // On the first frame we haven't yet received information about
                // the display refresh rate from the compositor. In that case
                // we can't snap to frame times, so we simply use the current
                // time.
                //

                if (_animationRenderRate != 0
                    && _lastPresentationResults != MIL_PRESENTATION_RESULTS.MIL_PRESENTATION_VSYNC_UNSUPPORTED)
                {
                    //
                    // Figure out where we are in the vsync period. The entire computation
                    // is done in TimeSpan Ticks (100ns intervals)
                    //

                    long nextVsyncTicks; // Absolute time in ticks at which the next vsync will occur
                    long vsyncAdvance; // We expect to present this many vsyncs in the future
                    long nextPresentationTicks; // Absolute time in ticks at which we expect to present


                    // Future: eventually we should actually keep track of how long it takes
                    // the UCE to present.  For now we assume it's one vsync
                    _averagePresentationInterval = RefreshPeriod;


                    //
                    // Compute how many frames in the future we expect to present to.
                    //

                    //
                    // We have to be very careful about the computation when we're on a frame boundary.
                    //
                    // If the time since last vsync is very small it means that we, by computation, think a vsync
                    // just happened.  In reality, it may have just happened, is happening, or will happen very soon
                    // Since the UCE is on a different thread, it's possible in all three cases that the UCE is about
                    // to notify us of the vsync.
                    //
                    // This can get us into a situation where, though the computed time since last vsync is small,
                    // the timeSinceLastPresent is one frame ago. Either the UCE is currently presenting and
                    // timeSinceLastPresent is stale (i.e. we just haven't been notified yet), or the UCE will be
                    // missing this particular vsync and will return from present on a subsequent vsync.
                    //
                    // This is a problem when we're in a wait state (we've previously committed a frame and are
                    // waiting for the UCE to return from presenting it). If the UCE is about to return, we
                    // can tick the current frame to the next vsync.  If the UCE is not about to return, we
                    // must tick the current frame in the future.
                    //
                    // The best way to disambiguate this is to look up the last time a frame was committed.
                    // This is how long the UCE has been working on it.  By comparing that with how long the UCE
                    // takes on average to present a frame we'll be able to determine if it is finishing it now.

                    vsyncAdvance = 0;

                    if (InterlockIsWaiting)
                        // If we're waiting for the UCE to finish presenting a frame then
                        // in most cases it'll come back at the next vsync and we'll set our
                        // render time to the one after.
                        // We once (v1 shipping code) attempted to limit vsyncAdvance to 0
                        // based on heuristics involving where in the frame we are.  This was
                        // removed after it was discovered that the logic was flawed and it made
                        // analyzing timing graphs more difficult.
                        vsyncAdvance = 1;

                    nextVsyncTicks = countsTicks + TicksUntilNextVsync(countsTicks);
                    nextPresentationTicks = nextVsyncTicks + vsyncAdvance * RefreshPeriod;

                    //
                    // If we had previously estimated the next presentation time
                    // and that estimate still seems reasonable then use the
                    // previous estimate rather than the newly computed value.
                    // This is a good performance win because it means we will
                    // tick animations and thus run layout to the same value as
                    // last time, which saves a lot of computation. For this
                    // purpose, we will consider the previous estimate "reasonable"
                    // if it falls within 1/2 frame of the new value.
                    //

                    if ((nextPresentationTicks - _estimatedNextPresentationTime.Ticks) * _animationRenderRate >
                        TimeSpan.FromMilliseconds(500).Ticks)
                        // Establish a new estimate
                        _estimatedNextPresentationTime = TimeSpan.FromTicks(nextPresentationTicks);
                }
                else
                {
                    _estimatedNextPresentationTime = TimeSpan.FromTicks(countsTicks);
                }
            }
            else
            {
                _estimatedNextPresentationTime = TimeSpan.FromTicks(countsTicks);
            }

            return _estimatedNextPresentationTime;
        }
    }

    public virtual void Dispose()
    {
        Debug.Assert(CheckAccess());

        if (!_isDisposed)
        {
            // If we crash in this destructor because of an OOM exception we
            // are not cleaning up everything correctly. Moving forward we need to see if we can handle this
            // in a better way.

            // Dispose all still registered ICompositionTargets ----------------
            // Note that disposing the CompositionTargets should be the first thing we do here.

            // First make a copy of the dictionarys contents, because ICompositionTarget.Dispose modifies this collection.
            var registeredVTs = new ICompositionTarget[_registeredICompositionTargets.Count];
            _registeredICompositionTargets.CopyTo(registeredVTs, 0);

            // Iterate through the ICompositionTargets and dispose them. Be careful, ICompositionTarget.Dispose
            // removes the ICompositionTargets from the Dictionary. This is why we don't iterate the Dictionary directly.
            foreach (var iv in registeredVTs) iv.Dispose();
            _registeredICompositionTargets = null;

            // Dispose the notification window
            _notificationWindow.Dispose();

            // Unhook the context destroy event handler -------------------
            Dispatcher.ShutdownFinished -= _destroyHandler;
            _destroyHandler = null;

            // Dispose the time manager ----------------------------------
            Debug.Assert(TimeManager != null);
            TimeManager.NeedTickSooner -= OnNeedTickSooner;
            TimeManager.Stop();

            // From now on we are disposed -------------------------------
            _isDisposed = true;

            RemoveChannels();

            // if we set the Dispatcher.Reserved0 field to null, we end
            // creating another media context on the shutdown pass when the
            // HwndSrc class sets its visual root to null. In a disconnected
            // state this attempts to re open the transport.

            // Disconnect from MediaSystem -------------------------------
            MediaSystem.Shutdown(this);
            TimeManager = null;

            GC.SuppressFinalize(this);
        }
    }

    private static long CountsToTicks(long counts)
    {
        // The following expression retains precision while avoiding overflow:
        return TimeSpan.TicksPerSecond * (counts / _perfCounterFreq) +
               TimeSpan.TicksPerSecond * (counts % _perfCounterFreq) / _perfCounterFreq;
    }

    private static long TicksToCounts(long ticks)
    {
        return _perfCounterFreq * (ticks / TimeSpan.TicksPerSecond) +
               _perfCounterFreq * (ticks % TimeSpan.TicksPerSecond) / TimeSpan.TicksPerSecond;
    }

    private static bool IsPrime(int number)
    {
        // If the number is even then it's not prime.
        // This is WRONG for 2 but we don't get called with 2.
        if ((number & 1) == 0)
            return false;

        var sqrt = (int)Math.Sqrt(number);

        for (var i = 3; i <= sqrt; i += 2)
            if (number % i == 0)
                return false;

        return true;
    }

    private static int FindNextPrime(int number)
    {
        while (!IsPrime(++number))
        {
            // Nothing to do
        }

        return number;
    }

    internal void NotifySyncChannelMessage(DUCE.Channel channel)
    {
        // empty the channel messages.
        while (channel.PeekNextMessage(out var message))
            switch (message.Type)
            {
                case DUCE.MilMessage.Type.Caps:
                case DUCE.MilMessage.Type.SyncModeStatus:
                case DUCE.MilMessage.Type.Presented:
                    break;
                case DUCE.MilMessage.Type.PartitionIsZombie:
                    // we remove the sync channels so that if the app handles the exception
                    // it will get a new partition on the next sync render request.
                    _channelManager.RemoveSyncChannels();
                    NotifyPartitionIsZombie(message.HRESULTFailure.HRESULTFailureCode);
                    break;

                default:
                    HandleInvalidPacketNotification();
                    break;
            }
    }

    internal void NotifyChannelMessage()
    {
        // Since a notification message may sit in the queue while we
        // disconnect, we need to check that we actually have a channel
        // when we receive this notification. If not, there's no harm;
        // just skip the operation
        if (Channel != null)
            while (Channel.PeekNextMessage(out var message))
                switch (message.Type)
                {
                    case DUCE.MilMessage.Type.Caps:
                        NotifySetCaps(message.Caps.Caps);
                        break;

                    case DUCE.MilMessage.Type.SyncModeStatus:
                        NotifySyncModeStatus(message.SyncModeStatus.Enabled);
                        break;

                    case DUCE.MilMessage.Type.Presented:
                        NotifyPresented(
                            message.Presented.PresentationResults,
                            message.Presented.PresentationTime,
                            message.Presented.RefreshRate
                        );
                        break;

                    case DUCE.MilMessage.Type.PartitionIsZombie:
                        NotifyPartitionIsZombie(message.HRESULTFailure.HRESULTFailureCode);
                        break;

                    case DUCE.MilMessage.Type.BadPixelShader:
                        NotifyBadPixelShader();
                        break;

                    default:
                        HandleInvalidPacketNotification();
                        break;
                }
    }

    // MediaSystem is per-AppDomain and so it uses this to ensure that InvalidateRenderMode()
    // is called by the right thread.
    internal void PostInvalidateRenderMode()
    {
        Dispatcher.BeginInvoke(DispatcherPriority.Normal, _renderModeMessage, null);
    }

    private object InvalidateRenderMode(object dontCare)
    {
        Debug.Assert(CheckAccess());

        foreach (var target in _registeredICompositionTargets)
        {
            var hwndTarget = target as HwndTarget;

            hwndTarget?.InvalidateRenderMode();
        }

        return null;
    }

    private void NotifySetCaps(MilGraphicsAccelerationCaps caps)
    {
        PixelShaderVersion = caps.PixelShaderVersion;
        MaxPixelShader30InstructionSlots = caps.MaxPixelShader30InstructionSlots;
        HasSSE2Support = Convert.ToBoolean(caps.HasSSE2Support);
        MaxTextureSize = new Size(caps.MaxTextureWidth, caps.MaxTextureHeight);

        var tier = caps.TierValue;
        if (Tier != tier)
        {
            Tier = tier;

            if (TierChanged != null) TierChanged(null, null);
        }
    }

    internal event EventHandler InvalidPixelShaderEncountered;

    private void NotifyBadPixelShader()
    {
        if (InvalidPixelShaderEncountered != null)
            InvalidPixelShaderEncountered(null, null);
        else
            // It's never correct to not have an event handler hooked up in
            // the case when an invalid shader is encountered.  Raise an
            // exception directing the app to hook up an event handler.
            throw new InvalidOperationException(SR.MediaContext_NoBadShaderHandler);
    }

    private void NotifyPartitionIsZombie(int failureCode)
    {
        //
        // We only get back these kinds of notification:-
        // For all OOM cases, we get E_OUTOFMEMORY.
        // For all OOVM cases, we get D3DERR_OUTOFVIDEOMEMORY and
        // for all other errors we get WGXERR_UCE_RENDERTHREADFAILURE.
        //

        throw failureCode switch
        {
            HRESULT.E_OUTOFMEMORY => new OutOfMemoryException(),
            HRESULT.D3DERR_OUTOFVIDEOMEMORY => new OutOfMemoryException(SR.MediaContext_OutOfVideoMemory),
            _ => new InvalidOperationException(SR.MediaContext_RenderThreadError)
        };
    }

    private void HandleInvalidPacketNotification()
    {
        //
        // -
        // For now we ignore the packet and continue processing
        // other packets. In future, we could also close this channel.
        //
    }

    internal event EventHandler TierChanged;

    private void RequestTier(DUCE.Channel channel)
    {
        unsafe
        {
            DUCE.MILCMD_CHANNEL_REQUESTTIER data;

            //
            // Ask for the hardware tier information for the primary display
            //

            data.Type = MILCMD.MilCmdChannelRequestTier;
            data.ReturnCommonMinimum = 0; // false

            channel.SendCommand(
                (byte*)&data,
                sizeof(DUCE.MILCMD_CHANNEL_REQUESTTIER)
            );
        }
    }

    private void ScheduleNextRenderOp(TimeSpan minimumDelay)
    {
        //
        // If _needToCommitChannel is true, then we are in a waiting state and we've
        // already rendered a new frame. We don't want to render again until we've
        // hit the next VSync at which point we'll commit the rendered frame.
        // Note that we will still render again if someone explicitely forces a
        // render (PostRender). When we do hit the next VSync and commit the channel
        // we will schedule the next render operation.
        //
        if (!_isDisconnecting && !_needToCommitChannel)
        {
            //
            // This is the time at which the next animation will be active
            // in ms. (a negative value represents no animations are active)
            //
            var nextTickNeeded = TimeSpan.Zero;

            //
            // If we have one or more active Rendering events it's the same
            // as having an active animation so we know that we'll need to
            // render another frame.
            //
            if (Rendering == null) nextTickNeeded = TimeManager.GetNextTickNeeded();

            //
            // If we have a tick in the future, make sure that it's not before
            // the minimum delay requested.
            //
            if (nextTickNeeded >= TimeSpan.Zero)
            {
                nextTickNeeded = TimeSpan.FromTicks(Math.Max(nextTickNeeded.Ticks, minimumDelay.Ticks));
                EnterInterlockedPresentation();
            }
            else
            {
                LeaveInterlockedPresentation();
            }

            // We need to tick in the distant future, schedule a far way message
            if (nextTickNeeded > TimeSpan.FromSeconds(1))
            {
                if (_currentRenderOp == null)
                {
                    _currentRenderOp = Dispatcher.BeginInvoke(DispatcherPriority.Inactive, _animRenderMessage, null);

                    _promoteRenderOpToRender.Interval = nextTickNeeded;
                    _promoteRenderOpToRender.Start();
                }
            }
            // We need to tick soon (< 1 second)
            else if (nextTickNeeded > TimeSpan.Zero)
            {
                // Only create a new render op if we don't have one
                // scheduled
                if (_currentRenderOp == null)
                {
                    _currentRenderOp = Dispatcher.BeginInvoke(DispatcherPriority.Inactive, _animRenderMessage, null);

                    _promoteRenderOpToInput.Interval = nextTickNeeded;
                    _promoteRenderOpToInput.Start();

                    _promoteRenderOpToRender.Interval = TimeSpan.FromSeconds(1);
                    _promoteRenderOpToRender.Start();
                }
            }
            else if (nextTickNeeded == TimeSpan.Zero)
            {
                Debug.Assert(InterlockIsEnabled,
                    "If we are not in Interlocked Mode, we should always have a delay");

                var priority = DispatcherPriority.Render;

                //
                // We normally want to schedule rendering at Render priority, however if something at
                // render priority takes more than a frame it will block input from ever being processed.
                // To prevent this we create an operation at input priority which lets us know how long
                // input has been blocked for.  If it's blocked for too long we should schedule our render
                // at Input priority so that input can flush before we start another render.
                //
                if (_inputMarkerOp == null)
                {
                    _inputMarkerOp = Dispatcher.BeginInvoke(DispatcherPriority.Input, _inputMarkerMessage, null);
                    _lastInputMarkerTime = CurrentTicks;
                }
                else if (CurrentTicks - _lastInputMarkerTime > MaxTicksWithoutInput)
                {
                    priority = DispatcherPriority.Input;
                }

                // Schedule an operation to happen immediately.
                if (_currentRenderOp == null)
                    _currentRenderOp = Dispatcher.BeginInvoke(priority, _animRenderMessage, null);
                else
                    _currentRenderOp.Priority = priority;

                _promoteRenderOpToInput.Stop();
                _promoteRenderOpToRender.Stop();
            }

            //
            // Trace the scheduling of the render
            //
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordGraphics, EventTrace.Event.WClientScheduleRender,
                nextTickNeeded.TotalMilliseconds);
        }
    }

    private void CommitChannelAfterNextVSync()
    {
        if (_animationRenderRate != 0)
        {
            //
            // estimate the next vblank interval and set our timer interval to wake up at this time.
            // we add 1ms to the estimated time because are estimated time make not be perfectly accurate
            // and its more important that wake up after the vblank than right on it.
            //

            var currentTicks = CurrentTicks;
            var earliestWakeupTicks = currentTicks + TicksUntilNextVsync(currentTicks) + TimeSpan.TicksPerMillisecond;
            _estimatedNextVSyncTimer.Interval = TimeSpan.FromTicks(earliestWakeupTicks - currentTicks);
            _estimatedNextVSyncTimer.Tag = earliestWakeupTicks;
        }
        else
        {
            // It's possible our first notification from the UCE didn't give us the
            // refresh rate.  We can't estimate when vsync will be - try again in about a vblank
            _estimatedNextVSyncTimer.Interval = TimeSpan.FromMilliseconds(17);
        }

        _estimatedNextVSyncTimer.Start();

        //
        // We are waiting for the next VBlank to occur
        //
        _interlockState = InterlockState.WaitingForNextFrame;
        _lastPresentationResults = MIL_PRESENTATION_RESULTS.MIL_PRESENTATION_NOPRESENT;
    }

    private void NotifyPresented(
        MIL_PRESENTATION_RESULTS presentationResults,
        long presentationTime,
        int displayRefreshRate
    )
    {
        if (InterlockIsEnabled)
        {
            Debug.Assert(_interlockState == InterlockState.WaitingForResponse,
                "We should not be getting a notification unless we asked for one");

            //
            // The composition engine has presented, so we are ready to start
            // another frame, if necessary. Also remember the presentation
            // time to use as the basis for estimating the time for the next
            // frame.
            //

            //
            // presentationDelay represents the time we want to wait until
            // we activate a new render operation.
            //
            var presentationDelay = TimeSpan.Zero;
            _lastPresentationResults = presentationResults;

            //
            // The UCE has processed our frame. So we are not waiting on it
            // anymore. Set our state to idle.
            //
            _interlockState = InterlockState.Idle;

            switch (presentationResults)
            {
                case MIL_PRESENTATION_RESULTS.MIL_PRESENTATION_VSYNC:
                {
                    // Adjust the refresh rate to prevent constant tearing
                    // on the screen. We've chosen NextPrime(RefreshRate+5)
                    // as a function that seems to look good at all
                    // popular refresh rates.
                    // Only update the adjusted refresh rate when the
                    // display refresh rate changes. If changing this
                    // make sure to look at the performance of the lookup
                    // of the adjusted refresh rate.
                    if (displayRefreshRate != _displayRefreshRate)
                    {
                        _displayRefreshRate = displayRefreshRate;
                        _adjustedRefreshRate = FindNextPrime(displayRefreshRate + 5);
                    }

                    // VSync means that the UCE has presented at the time we
                    // requested, but it can still tear, so if the user has
                    // requested a high framerate through DFR, override the
                    // monitor refresh rate with this DFR.
                    _animationRenderRate = Math.Max(_adjustedRefreshRate, TimeManager.GetMaxDesiredFrameRate());
                    _lastPresentationTime = presentationTime;
                }
                    break;

                case MIL_PRESENTATION_RESULTS.MIL_PRESENTATION_VSYNC_UNSUPPORTED:
                {
                    //
                    // If we don't support VSync then wait a small delay so that we don't
                    // just overrun the UCE
                    //
                    presentationDelay = _timeDelay;
                }
                    break;

                case MIL_PRESENTATION_RESULTS.MIL_PRESENTATION_NOPRESENT:
                {
                    //
                    // We didn't present because the scene didn't change.
                    // Since the UCE returned early, the vblank at which
                    // we were hoping to present the last frame has not
                    // occurred yet.  We will set a timer to trigger at
                    // the time at which we think that vblank will occur
                    // (with a fudge factor of 1 ms to ensure we don't
                    // wake up before)
                    //
                    // Until the timer expires we will not send any updates
                    // to the UCE because we don't know if we'll be able to
                    // hit the vblank. We will update the Visual tree and
                    // queue the UCE changes, but we will not commit yet.
                    //

                    Debug.Assert(!InterlockIsWaiting,
                        "We should not be waiting at this point");

                    CommitChannelAfterNextVSync();
                }
                    break;

                // This return code represents that we've presented with
                // the DWM, so there is no tearing, we don't need to
                // override the refresh rate in this case.
                case MIL_PRESENTATION_RESULTS.MIL_PRESENTATION_DWM:
                {
                    // In the DWM case these values are actually correct, so we update them here
                    _animationRenderRate = displayRefreshRate;
                    _lastPresentationTime = presentationTime;
                }
                    break;
            }

            // Cap our Animation RenderRate to 1000 fps.
            _animationRenderRate = Math.Min(_animationRenderRate, 1000);

            //
            // Trace the notification from the UCE
            //
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordGraphics | EventTrace.Keyword.KeywordPerf,
                EventTrace.Event.WClientUceNotifyPresent, _lastPresentationTime, (long)presentationResults);

            if (presentationResults == MIL_PRESENTATION_RESULTS.MIL_PRESENTATION_NOPRESENT)
                // dont commit or schedule because we've created a timer to do this.
                // the only reason we're waiting until here to do this is because we want the ETW event to fire
                return;

            // if we get any result other than a NOPRESENT then we should stop the _estimatedNextVSyncTimer timer
            // so we dont end up commiting twice in 1 vblank interval
            _estimatedNextVSyncTimer.Stop();

            //
            // We want to schedule the next render operation before commiting the
            // channel so that we can send the command right away.

            //
            // If we already had a render occur then we've ticked the
            // time manager and layout has been updated send this frame
            // to the UCE.
            //

            if (!InterlockIsWaiting && _needToCommitChannel)
            {
                //
                // if we've already commit during this vblank interval, dont do it again
                // until the following vblank
                //

                if (HasCommittedThisVBlankInterval)
                {
                    CommitChannelAfterNextVSync();
                    return;
                }

                CommitChannel();

                Debug.Assert(InterlockIsWaiting,
                    "We had something to commit, we should be waiting for that" +
                    "notification to come back");
            }

            ScheduleNextRenderOp(presentationDelay);
        }
    }


    private long TicksSinceLastPresent(long currentTime)
    {
        return currentTime - CountsToTicks(_lastPresentationTime);
    }


    private long TicksSinceLastVsync(long currentTime)
    {
        return TicksSinceLastPresent(currentTime) % RefreshPeriod;
    }


    private long TicksUntilNextVsync(long currentTime)
    {
        return RefreshPeriod - TicksSinceLastVsync(currentTime);
    }

    private void NotifySyncModeStatus(int enabledResult)
    {
        //
        // Only process the notification if we asked to start interlocked
        // presentation mode
        //
        if (_interlockState == InterlockState.RequestedStart)
        {
            if (enabledResult >= 0)
            {
                //
                // We succeded in entering the interlocked mode in the
                // composition engine.
                //

                _interlockState = InterlockState.Idle;

                if (Channel != null)
                {
                    // SyncFlush will Commit()

                    CommittingBatch?.Invoke(Channel, new EventArgs());


                    Channel.SyncFlush();
                }
            }
            else
            {
                _interlockState = InterlockState.Disabled;
            }
        }
    }

    internal void CreateChannels()
    {
        _channelManager.CreateChannels();

        // Notify renderer how it should behave when no valid displays are available,
        // or when this process is running in a non-interactive Window Station, or when
        // an application has opted into behavior that requests WPF to continue rendering
        // even when no valid displays are detected.
        //
        // Do this immediately after creating channels.
        DUCE.NotifyPolicyChangeForNonInteractiveMode(
            ShouldRenderEvenWhenNoDisplayDevicesAreAvailable,
            Channel);

        HookNotifications();

        // Create an ETW Event Resource for performance tracing
        // It might be good enough to put this in the current batch without
        // submitting it.
        _uceEtwEvent.CreateOrAddRefOnChannel(this, Channel, DUCE.ResourceType.TYPE_ETWEVENTRESOURCE);

        // Send a request for an updated render tier value
        RequestTier(Channel);

        Channel.CloseBatch();
        Channel.Commit();

        // We now call CompleteRender, which calls SyncFlush, to ensure that all commands have
        // been processed, including the tier request.
        CompleteRender();

        // Since all of the commands have now been processed, we can go ahead and manually call
        // NotifyChannelMessage to pick up any back channel messages which have been sent.
        NotifyChannelMessage();
    }

    private void RemoveChannels()
    {
        // This test is needed because this method is called by Dispose which is called
        // on shutdown which can happen in a disconnected state. We can replace this
        // test with an assert by moving
        // the management of transport connectedness state to the media system.
        if (Channel != null)
        {
            _uceEtwEvent.ReleaseOnChannel(Channel);

            //
            // With no channels left open, we cannot be in an interlocked
            // presentation mode because we don't have a connection to the
            // composition engine.
            //

            LeaveInterlockedPresentation();
        }

        _channelManager.RemoveChannels();
    }

    private void EnterInterlockedPresentation()
    {
        if (!InterlockIsEnabled)
            if (MediaSystem.AnimationSmoothing
                && Channel.MarshalType == ChannelMarshalType.ChannelMarshalTypeCrossThread
                && IsClockSupported)
                unsafe
                {
                    //
                    // Ask the UCE to get into VSync mode
                    //
                    DUCE.MILCMD_PARTITION_SETVBLANKSYNCMODE data;
                    data.Type = MILCMD.MilCmdPartitionSetVBlankSyncMode;
                    data.Enable = 1; /* true */

                    Channel.SendCommand(
                        (byte*)&data,
                        sizeof(DUCE.MILCMD_PARTITION_SETVBLANKSYNCMODE),
                        true);

                    _interlockState = InterlockState.RequestedStart;
                }
    }


    private void LeaveInterlockedPresentation()
    {
        var interlockDisabled = _interlockState == InterlockState.Disabled;

        if (_interlockState == InterlockState.WaitingForResponse)
            // Process messages until we get a response for the outstanding frame.
            // This is necessary because we are unsure whether the UCE has already
            // posted a notification in our message queue
            CompleteRender();

        // If we are waiting for the next frame stop the timer since we are
        // leaving interlocked presentation mode

        _estimatedNextVSyncTimer.Stop();

        //
        // If we are not disabled then request to stop the mode.
        // If we had already asked to start but haven't gotten the response
        // still request to stop
        //
        if (!interlockDisabled)
        {
            _interlockState = InterlockState.Disabled;

            unsafe
            {
                //
                // Tell the UCE that we are not in VSync mode anymore
                //

                DUCE.MILCMD_PARTITION_SETVBLANKSYNCMODE data;
                data.Type = MILCMD.MilCmdPartitionSetVBlankSyncMode;
                data.Enable = 0; /* false */

                Channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_PARTITION_SETVBLANKSYNCMODE),
                    true);

                // We need to send this notification now otherwise, we don't
                // know when we'll send the next packet. This will clear the
                // channel and render the last frame (if necessary).
                _needToCommitChannel = true;
                CommitChannel();
            }
        }

        Debug.Assert(_interlockState == InterlockState.Disabled,
            "LeaveInterlockedPresentationMode should set the InterlockedState to Disabled");
    }

    private void HookNotifications()
    {
        Debug.Assert(Channel != null);

        //
        // This associates this channel with the given notification
        // window so that we can receive a window message whenever
        // there is a new message posted.
        //
        _notificationWindow.SetAsChannelNotificationWindow();

        //
        // This actually populates the channel into the composition
        // engine so that it can receive notifications.
        //
        RegisterForNotifications(Channel);
    }

    internal static MediaContext From(Dispatcher dispatcher)
    {
        Debug.Assert(dispatcher != null, "Dispatcher required");
        var cm = (MediaContext)dispatcher.Reserved0;
        if (cm == null)
        {
            cm = new MediaContext(dispatcher);
            Debug.Assert(dispatcher.Reserved0 == cm);
        }

        return cm;
    }


    private void OnDestroyContext(object sender, EventArgs e)
    {
        Debug.Assert(CheckAccess());
        Dispose();
    }

    internal static void RegisterICompositionTarget(Dispatcher dispatcher, ICompositionTarget iv)
    {
        Debug.Assert(dispatcher != null);
        Debug.Assert(iv != null);

        var current = From(dispatcher);
        current.RegisterICompositionTargetInternal(iv);
    }

    private void RegisterICompositionTargetInternal(ICompositionTarget iv)
    {
        Debug.Assert(!_isDisposed);
        Debug.Assert(iv != null);

        // If channel is not available, we are in a disconnected state.
        // When connect handler is invoked for this media context, all
        // registered targets will be visited and AddRefChannel will be
        // called for them, so here we just skip the operation.
        if (Channel != null)
        {
            // if _currentRenderingChannel is nonempty, we're registering this ICompositionTarget
            // from within a render walk and it is thus a visualbrush, we need to add it to the
            // channel which we are currently rendering. If _currentRenderingChannel
            // is null, we just get the target channels for this ICompositionTarget and add
            // there.
            var channelSet = _currentRenderingChannel == null ? GetChannels() : _currentRenderingChannel.Value;
            iv.AddRefOnChannel(channelSet.Channel, channelSet.OutOfBandChannel);
        }

        _registeredICompositionTargets.Add(iv);
    }

    internal static void UnregisterICompositionTarget(Dispatcher dispatcher, ICompositionTarget iv)
    {
        Debug.Assert(dispatcher != null);
        Debug.Assert(iv != null);

        From(dispatcher).UnregisterICompositionTargetInternal(iv);
    }

    private void UnregisterICompositionTargetInternal(ICompositionTarget iv)
    {
        Debug.Assert(iv != null);

        // this test is needed because we always unregister the target when the ReleaseUCEResources
        // is called on the target and Dispose is called from both the media context and the
        // hwnd source, so when shutting down in a disconnected state we end up calling here
        // after a Dispose.
        if (_isDisposed) return;

        // If channel is not available, we are in a disconnected state, which means
        // that all resources have been released and we can just skip the operation.
        if (Channel != null)
        {
            // if _currentRenderingChannel is nonempty, we're unregistering this ICompositionTarget
            // from within a render walk and it is thus a visualbrush, we need to remove it from the
            // channel which we are currently rendering. If _currentRenderingChannel
            // is null, we just get the target channels for this ICompositionTarget and release
            // there.
            var channelSet = _currentRenderingChannel == null ? GetChannels() : _currentRenderingChannel.Value;
            iv.ReleaseOnChannel(channelSet.Channel, channelSet.OutOfBandChannel);
        }

        _registeredICompositionTargets.Remove(iv);
    }

    internal void BeginInvokeOnRender(
        DispatcherOperationCallback callback,
        object arg)
    {
        Debug.Assert(callback != null);

        // While technically it could be OK for the arg to be null, for now
        // I know that arg represents the this reference for the layout
        // process and should never be null.
        Debug.Assert(arg != null);

        _invokeOnRenderCallbacks ??= new FrugalObjectList<InvokeOnRenderCallback>();

        _invokeOnRenderCallbacks.Add(new InvokeOnRenderCallback(callback, arg));

        if (!_isRendering) PostRender();
    }

    internal LoadedOrUnloadedOperation AddLoadedOrUnloadedCallback(
        DispatcherOperationCallback callback,
        DependencyObject target)
    {
        LoadedOrUnloadedOperation op = new(callback, target);

        _loadedOrUnloadedPendingOperations ??= new FrugalObjectList<LoadedOrUnloadedOperation>(1);

        _loadedOrUnloadedPendingOperations.Add(op);

        return op;
    }

    internal void RemoveLoadedOrUnloadedCallback(LoadedOrUnloadedOperation op)
    {
        Debug.Assert(op != null);

        // cancel the operation - this prevents it from running even if it has
        // already been copied into the local array in FireLoadedPendingCallbacks
        op.Cancel();

        if (_loadedOrUnloadedPendingOperations != null)
            for (var i = 0; i < _loadedOrUnloadedPendingOperations.Count; i++)
            {
                var operation = _loadedOrUnloadedPendingOperations[i];
                if (operation == op)
                {
                    _loadedOrUnloadedPendingOperations.RemoveAt(i);
                    break;
                }
            }
    }

    internal void PostRender()
    {
        // this is now needed because we no longer set Dispatcher.Reserved0 to null
        // in the Dispose method. See comment in the Dispose method.
        if (_isDisposed) return;
        Debug.Assert(CheckAccess());


        if (!_isRendering)
        {
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordGraphics | EventTrace.Keyword.KeywordPerf,
                EventTrace.Event.WClientPostRender);

            if (_currentRenderOp != null)
                // If we already have a render operation in the queue, we should
                // change its priority to render priority so it happens sooner.
                _currentRenderOp.Priority = DispatcherPriority.Render;
            else
                // If we don't have a render operation in the queue, add one at
                // render priority.
                _currentRenderOp = Dispatcher.BeginInvoke(DispatcherPriority.Render, _renderMessage, null);

            // We don't need to keep our promotion timers around.
            _promoteRenderOpToInput.Stop();
            _promoteRenderOpToRender.Stop();
        }
    }

    internal void Resize(ICompositionTarget resizedCompositionTarget)
    {
        // Cancel pending render queue items so that we don't dispatch them later
        // causing a double render during Resize. (Note that RenderMessage will schedule a
        // new RenderQueueItem).
        _currentRenderOp?.Abort();
        _currentRenderOp = null;

        // We don't need to keep our promotion timers around.
        _promoteRenderOpToInput.Stop();
        _promoteRenderOpToRender.Stop();

        // Now render manually directly from the resize handler.
        // Alternatively we could pump the message queue here with a filter that only allows
        // RenderQueueItems to get dispatched.
        RenderMessageHandler(resizedCompositionTarget);
    }

    private object RenderMessageHandler(
        object resizedCompositionTarget /* can be null if we are not resizing*/
    )
    {
        if (EventTrace.IsEnabled(EventTrace.Keyword.KeywordGraphics | EventTrace.Keyword.KeywordPerf,
                EventTrace.Level.Info))
            EventTrace.EventProvider.TraceEvent(EventTrace.Event.WClientRenderHandlerBegin,
                EventTrace.Keyword.KeywordGraphics | EventTrace.Keyword.KeywordPerf, EventTrace.Level.Info,
                PerfService.GetPerfElementID(this));

        RenderMessageHandlerCore(resizedCompositionTarget);

        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordGraphics | EventTrace.Keyword.KeywordPerf,
            EventTrace.Event.WClientRenderHandlerEnd);

        return null;
    }


    private object AnimatedRenderMessageHandler(
        object resizedCompositionTarget /* can be null if we are not resizing*/
    )
    {
        if (EventTrace.IsEnabled(EventTrace.Keyword.KeywordGraphics | EventTrace.Keyword.KeywordPerf,
                EventTrace.Level.Info))
            EventTrace.EventProvider.TraceEvent(EventTrace.Event.WClientAnimRenderHandlerBegin,
                EventTrace.Keyword.KeywordGraphics | EventTrace.Keyword.KeywordPerf, EventTrace.Level.Info,
                PerfService.GetPerfElementID(this));

        RenderMessageHandlerCore(resizedCompositionTarget);

        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordGraphics | EventTrace.Keyword.KeywordPerf,
            EventTrace.Event.WClientAnimRenderHandlerEnd);

        return null;
    }

    private object InputMarkerMessageHandler(object arg)
    {
        //set the marker to null so we know that input priority has been processed
        _inputMarkerOp = null;
        return null;
    }

    //static int queueItemID;

    private void RenderMessageHandlerCore(
        object resizedCompositionTarget /* can be null if we are not resizing*/
    )
    {
        // if the media system is disconnected bail.
        if (Channel == null) return;

        Debug.Assert(CheckAccess());
        Debug.Assert(
            resizedCompositionTarget is null or
                ICompositionTarget);

        _isRendering = true;

        // We don't need our promotion timers anymore.
        _promoteRenderOpToInput.Stop();
        _promoteRenderOpToRender.Stop();

        var gotException = true;

        try
        {
            var tickLoopCount = 0;


            do
            {
                tickLoopCount++;
                if (tickLoopCount > 153) throw new InvalidOperationException(SR.MediaContext_InfiniteTickLoop);

                TimeManager.Tick();

                // Although the timing tree is now clean, during layout
                // more animations may be added, in which case we must tick
                // again to prevent "first frame" problems. If we do tick
                // again we want to do so at the same time as before, until
                // we are done. To that end, lock the tick time to the
                // first tick. Note that Lock/Unlock aren't counted, so we
                // can call Lock inside the loop and still safely call
                // Unlock just once after we are done.
                TimeManager.LockTickTime();

                // call all render callbacks
                FireInvokeOnRenderCallbacks();

                // signal that the frame has been updated and we are ready to render.
                // only fire on the first iteration
                if (Rendering != null && tickLoopCount == 1)
                {
                    // The RenderingEventArgs class stores the next estimated presentation time.
                    // Since the TimeManager has just ticked, LastTickTime is exactly this time.
                    // (TimeManager gets its tick time from MediaContext's IClock implementation).
                    // In the case where we can't query QPC or aren't doing interlocked presents,
                    // this will be equal to the current time, which is a good enough approximation.
                    Rendering?.Invoke(Dispatcher, new RenderingEventArgs(TimeManager.LastTickTime));

                    // call all render callbacks again in case the Rendering event affects layout
                    // this will enable layout effecting changes to get triggered this frame
                    FireInvokeOnRenderCallbacks();
                }
            } while (TimeManager.IsDirty);

            TimeManager.UnlockTickTime();

            MediaSystem.PropagateDirtyRectangleSettings();

            // Invalidate the input devices on the InputManager
            InputManager.UnsecureCurrent.InvalidateInputDevices();

            //
            // before we call Render we want to save the in Interlock state so we know
            // if we need to schedule another render or not.  This is because we want to render
            // while the UCE is working on rendering the previous frame. To do this we would like to get into
            // a NotifyPresent, CommitChannel, Render pattern.  If the interlock state is not
            // "Waiting" at this point, then we must be in a Render, CommitChannel pattern
            // and we will need to do something in order to get us back in parallel operation
            //

            var interlockWasNotWaiting = !InterlockIsWaiting;

            //
            // This is the big Render!
            //
            // We've now updated timing and layout and the updated scene will be sent
            // to the UCE.
            //

            Render((ICompositionTarget)resizedCompositionTarget);

            //
            // We've processed the currentRenderOp so clear it
            //

            _currentRenderOp?.Abort();
            _currentRenderOp = null;

            if (!InterlockIsEnabled)
                //
                // Schedule our next rendering operation. We want to introduce
                // a minimum delay, so that we don't overrun the composition
                // thread
                //
                ScheduleNextRenderOp(_timeDelay);
            else if (interlockWasNotWaiting)
                //
                // schedule another render because we were in the Render, CommitChannel
                // pattern, and this will get us back in the CommitChannel, Render pattern so
                // we will have the channel full when notification comes back from the UCE.
                //
                ScheduleNextRenderOp(TimeSpan.Zero);

            gotException = false;
        }
        finally
        {
            // Reset current operation so it can be re-queued by layout
            // This is needed when exception happens in the midst of layout/TemplateExpansion
            // and it unwinds from the stack. If we don't clean this field here, the subsequent
            // PostRender won't queue new render operation and the window gets stuck.
            if (gotException
                && _currentRenderOp != null)
            {
                _currentRenderOp.Abort();
                _currentRenderOp = null;
            }

            _isRendering = false;
        }
    }


    private void FireInvokeOnRenderCallbacks()
    {
        var callbackLoopCount = 0;
        var count = InvokeOnRenderCallbacksCount;

        // This outer loop is to re-run layout in case the app causes a layout to get enqueued in response
        // to a Loaded event. In this case we would like to re-run layout before we allow render.
        do
        {
            while (count > 0)
            {
                callbackLoopCount++;
                if (callbackLoopCount > 153) throw new InvalidOperationException(SR.MediaContext_InfiniteLayoutLoop);

                var callbacks = _invokeOnRenderCallbacks;
                _invokeOnRenderCallbacks = null;

                for (var i = 0; i < count; i++) callbacks[i].DoWork();

                count = InvokeOnRenderCallbacksCount;
            }

            // Fire all the pending Loaded events before Render happens
            // but after the layout storm has subsided
            FireLoadedPendingCallbacks();

            count = InvokeOnRenderCallbacksCount;
        } while (count > 0);
    }

    private void FireLoadedPendingCallbacks()
    {
        // Fire all the pending Loaded events before Render happens but after layout
        if (_loadedOrUnloadedPendingOperations != null)
        {
            var count = _loadedOrUnloadedPendingOperations.Count;
            if (count == 0) return;

            // Create a copy of the _loadedOrUnloadedPendingOperations
            var copyOfPendingCallbacks = _loadedOrUnloadedPendingOperations;

            // Clear up the _loadedOrUnloadedPendingOperations in case the broadcast of Loaded causes
            // more of the pending operations to get posted.
            _loadedOrUnloadedPendingOperations = null;

            // Iterate and fire all the pending loaded operations
            for (var i = 0; i < count; i++) copyOfPendingCallbacks[i].DoWork();
        }
    }

    private void Render(ICompositionTarget resizedCompositionTarget)
    {
        // resizedCompositionTarget is the HwndTarget that is currently being resized.

        //
        // Disable reentrancy during the Render pass.  This is because much work is done
        // during Render and we cannot survive reentrancy in these code paths.
        // Disabling processing will prevent the lock() statement from pumping messages,
        // so we don�t run the risk of having to process an unrelated message in the middle
        // of this code. Message pumping will resume sometime after we return.
        //
        // Note: The possible downside of DisableProcessing is
        //      1) Cross-Apartment COM calls may deadlock.
        //      2) We restrict what people can do in callbacks ie, they can�t display a message box.
        //
        using (Dispatcher.DisableProcessing())
        {
            Debug.Assert(CheckAccess());

            Debug.Assert(!_isDisposed);
            Debug.Assert(_registeredICompositionTargets != null);

            // ETW event tracing
            var etwTracingEnabled = false;
            var renderID = (uint)Interlocked.Increment(ref _contextRenderID);
            if (EventTrace.IsEnabled(EventTrace.Keyword.KeywordGraphics | EventTrace.Keyword.KeywordPerf,
                    EventTrace.Level.Info))
            {
                etwTracingEnabled = true;

                DUCE.ETWEvent.RaiseEvent(
                    _uceEtwEvent.Handle,
                    renderID,
                    Channel);

                EventTrace.EventProvider.TraceEvent(
                    EventTrace.Event.WClientMediaRenderBegin,
                    EventTrace.Keyword.KeywordGraphics | EventTrace.Keyword.KeywordPerf, EventTrace.Level.Info,
                    renderID,
                    TicksToCounts(_estimatedNextPresentationTime.Ticks)
                );
            }

            // 1) Render each registered ICompositionTarget to finish up the batch.

            foreach (var registeredTarget in _registeredICompositionTargets)
            {
                DUCE.ChannelSet channelSet;
                channelSet.Channel = _channelManager.Channel;
                channelSet.OutOfBandChannel = _channelManager.OutOfBandChannel;
                _currentRenderingChannel = channelSet;
                registeredTarget.Render(registeredTarget == resizedCompositionTarget, channelSet.Channel);
                _currentRenderingChannel = null;
            }


            // 2) Update any resources that need to be updated for this render.

            RaiseResourcesUpdated();


            //
            // 3) Commit the channel.
            //
            // if we are not already waiting for a present then commit the
            // channel at this time. If we are waiting for a present then we
            // will wait until we have presented before committing this channel
            //

            Channel?.CloseBatch();

            _needToCommitChannel = true;
            _commitPendingAfterRender = true;
            if (!InterlockIsWaiting)
            {
                //if we've already commit during this vblank interval, dont do it again
                // because it will cause the DWM to stall
                if (HasCommittedThisVBlankInterval)
                    CommitChannelAfterNextVSync();
                else
                    CommitChannel();
            }

            // 4) Raise RenderComplete event.

            if (etwTracingEnabled)
            {
                EventTrace.EventProvider.TraceEvent(
                    EventTrace.Event.WClientMediaRenderEnd,
                    EventTrace.Keyword.KeywordGraphics | EventTrace.Keyword.KeywordPerf, EventTrace.Level.Info);


                // trace the UI Response event
                EventTrace.EventProvider.TraceEvent(
                    EventTrace.Event.WClientUIResponse,
                    EventTrace.Keyword.KeywordGraphics, EventTrace.Level.Info,
                    GetHashCode(),
                    renderID);
            }
        }
    }


    private void CommitChannel()
    {
        // if we get render messages posted while we are disconnected we don't have a channel.
        if (Channel != null)
        {
            Debug.Assert(_needToCommitChannel, "CommitChannel called with nothing on the channel");

            if (InterlockIsEnabled)
            {
                Debug.Assert(!InterlockIsWaiting,
                    "We can't be committing the channel while waiting for a notification");

                var currentTicks = CurrentTicks;
                var presentationTime = _estimatedNextPresentationTime.Ticks;

                //
                // it is possible that presentationTime is in the past, if we request this time
                // we will get an immediate NotifyPresent instead of getting one after the next
                // vblank.  To prevent this we ensure the presentaitonTime is no earlier than the
                // next VBlank time.
                //
                if (_animationRenderRate > 0)
                {
                    var nextVBlank = currentTicks + TicksUntilNextVsync(currentTicks);
                    if (nextVBlank > presentationTime) presentationTime = nextVBlank;
                }

                RequestPresentedNotification(Channel, TicksToCounts(presentationTime));

                //
                // If we are in interlocked presentation mode then we enter
                // a wait state once we commit the channel.
                //
                _interlockState = InterlockState.WaitingForResponse;
                _lastCommitTime = currentTicks;
            }

            CommittingBatch?.Invoke(Channel, new EventArgs());

            Channel.Commit();

            if (_commitPendingAfterRender)
            {
                //
                // Raise Render Complete event since a Render happened and
                // the commit for that render happened.
                //
                if (_renderCompleteHandlers != null) _renderCompleteHandlers(this, null);

                _commitPendingAfterRender = false;
            }

            //
            // The channel has just been commited. There's nothing more in it.
            //

            // The payload data for this event is the render ID of the frame we're committing.
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordGraphics | EventTrace.Keyword.KeywordPerf,
                EventTrace.Event.WClientUICommitChannel, _contextRenderID);
        }

        _needToCommitChannel = false;
    }

    private void RequestPresentedNotification(DUCE.Channel channel, long estimatedFrameTime)
    {
        Debug.Assert(InterlockIsEnabled,
            "Cannot request presentation notification unless interlock mode is enabled");

        unsafe
        {
            DUCE.MILCMD_PARTITION_NOTIFYPRESENT data;
            data.Type = MILCMD.MilCmdPartitionNotifyPresent;
            data.FrameTime = (ulong)estimatedFrameTime;

            channel.SendCommand(
                (byte*)&data,
                sizeof(DUCE.MILCMD_PARTITION_NOTIFYPRESENT),
                true);
        }
    }

    internal void CompleteRender()
    {
        // for now just bail if we are not connected.
        if (Channel != null)
        {
            //
            // In intelocked mode in order to make sure that frames are
            // fully updated to the screen we need to do the folloing:
            // 1. If we are waiting for a response from the UCE, then wait
            //    until we get that response.
            // 2. If we had pending operations then flush the channel and
            //    wait for the notification that this new frame has been
            //    processed by the composition.
            //
            if (InterlockIsEnabled)
            {
                if (_interlockState == InterlockState.WaitingForResponse)
                    do
                    {
                        // WaitForNextMessage will Commit()
                        CommittingBatch?.Invoke(Channel, new EventArgs());


                        Channel.WaitForNextMessage();
                        NotifyChannelMessage();
                    } while (_interlockState == InterlockState.WaitingForResponse);

                //
                // We might have started a timer to wait for the next frame.
                // stop it now and go back to idle state
                //
                _estimatedNextVSyncTimer.Stop();
                _interlockState = InterlockState.Idle;

                if (_needToCommitChannel)
                {
                    CommitChannel();

                    if (_interlockState == InterlockState.WaitingForResponse)
                    {
                        do
                        {
                            // WaitForNextMessage will Commit(), but CommitChannel()
                            // was just called already and it handles CommittingBatch
                            Channel.WaitForNextMessage();
                            NotifyChannelMessage();
                        } while (_interlockState == InterlockState.WaitingForResponse);

                        //
                        // We might have started a timer to wait for the next frame.
                        // stop it now and go back to idle state
                        //
                        _estimatedNextVSyncTimer.Stop();
                        _interlockState = InterlockState.Idle;
                    }
                }
            }
            else
            {
                // SyncFlush() will Commit()
                CommittingBatch?.Invoke(Channel, new EventArgs());


                //
                // Issue a sync flush, which will only return after
                // the last frame is presented
                //

                Channel.SyncFlush();
            }
        }
    }

    private void OnNeedTickSooner(object sender, EventArgs e)
    {
        PostRender();
#if WPF_XPLAT
        VeloraAnimationInvalidated?.Invoke();
#endif
    }

#if WPF_XPLAT
    internal static event Action? VeloraAnimationInvalidated;

    private bool _xplatTicking;

    /// <summary>
    /// Advances WPF TimeManager animations and VisualStateManager storyboards on WPF_XPLAT
    /// (where MIL/UCE Channel is null so RenderMessageHandlerCore does not run).
    /// Returns the delay in milliseconds until the next animation tick, or null if idle.
    /// </summary>
    internal int? VeloraTickAnimations()
    {
        if (_isDisposed || _xplatTicking || TimeManager == null) return null;

        _xplatTicking = true;
        try
        {
            var tickLoopCount = 0;
            do
            {
                tickLoopCount++;
                if (tickLoopCount > 16) break;

                TimeManager.Tick();
                TimeManager.LockTickTime();
                FireInvokeOnRenderCallbacks();

                if (Rendering != null && tickLoopCount == 1)
                {
                    Rendering?.Invoke(Dispatcher, new RenderingEventArgs(TimeManager.LastTickTime));
                    FireInvokeOnRenderCallbacks();
                }
            } while (TimeManager.IsDirty);

            TimeManager.UnlockTickTime();

            var nextTick = TimeManager.GetNextTickNeeded();
            if (Rendering != null) return 16;
            if (nextTick < TimeSpan.Zero) return null;

            var ms = (int)Math.Ceiling(nextTick.TotalMilliseconds);
            return Math.Clamp(ms, 16, 1000);
        }
        finally
        {
            _xplatTicking = false;
        }
    }
#endif

    internal void VerifyWriteAccess()
    {
        if (!WriteAccessEnabled) throw new InvalidOperationException(SR.MediaContext_APINotAllowed);
    }

    internal void PushReadOnlyAccess()
    {
        _readOnlyAccessCounter++;
    }

    internal void PopReadOnlyAccess()
    {
        _readOnlyAccessCounter--;
    }


    internal event EventHandler RenderComplete
    {
        add
        {
            //
            // If the Render happened (i.e. flag is true) and corresponding Commit
            // has not happened, then set the flag to false, since the next
            // Commit will not have the changes after Render and before +RenderComplete.
            // In other words, consider this event sequence:-
            //  1. Render
            //  2. Some resource property changes (eg. visual.Clip = null)
            //  3. +RenderComplete
            //  4. Commit
            // Then the 4th Commit will not have 2's changes(as it requires a
            // new Render pass) and so raising the event is wrong.
            //
            // Note: If the event is added every time in the middle of Render
            // and Commit, then RenderComplete will starve.
            //
            if (_commitPendingAfterRender) _commitPendingAfterRender = false;
            _renderCompleteHandlers += value;
        }
        remove => _renderCompleteHandlers -= value;
    }

    internal event ResourcesUpdatedHandler ResourcesUpdated
    {
        add => _resourcesUpdatedHandlers += value;
        remove => _resourcesUpdatedHandlers -= value;
    }

    private void RaiseResourcesUpdated()
    {
        if (_resourcesUpdatedHandlers != null)
        {
            var channelSet = GetChannels();
            _resourcesUpdatedHandlers(channelSet.Channel, false);
            _resourcesUpdatedHandlers = null;
        }
    }

    internal DUCE.Channel AllocateSyncChannel()
    {
        return _channelManager.AllocateSyncChannel();
    }

    internal void ReleaseSyncChannel(DUCE.Channel channel)
    {
        _channelManager.ReleaseSyncChannel(channel);
    }

    internal BoundsDrawingContextWalker AcquireBoundsDrawingContextWalker()
    {
        if (_cachedBoundsDrawingContextWalker == null) return new BoundsDrawingContextWalker();

        var ctx = _cachedBoundsDrawingContextWalker;
        _cachedBoundsDrawingContextWalker = null;
        ctx.ClearState();

        return ctx;
    }

    internal void ReleaseBoundsDrawingContextWalker(BoundsDrawingContextWalker ctx)
    {
        _cachedBoundsDrawingContextWalker = ctx;
    }

    private void PromoteRenderOpToInput(object sender, EventArgs e)
    {
        _currentRenderOp?.Priority = DispatcherPriority.Input;
        ((DispatcherTimer)sender).Stop();
    }

    private void PromoteRenderOpToRender(object sender, EventArgs e)
    {
        _currentRenderOp?.Priority = DispatcherPriority.Render;
        ((DispatcherTimer)sender).Stop();
    }


    private void EstimatedNextVSyncTimeExpired(object sender, EventArgs e)
    {
        Debug.Assert(_interlockState == InterlockState.WaitingForNextFrame
                     && _lastPresentationResults == MIL_PRESENTATION_RESULTS.MIL_PRESENTATION_NOPRESENT,
            "CommitRenderChannel timer should only be trigger while waiting for the frame to expire");

        //
        // if we wake up before our earliest wakup time, we run the risk of commiting twice in one
        // vblank interval.  This is mitigated by detecting the early wakup and creating a new timer
        // for the remaining time.  This could cause us to skip a vblank if our new timer wakes up too
        // late, but this is seens as a better alternative to commiting twice in one vblank interval.
        // A better solution would be to have some form of high resolution timer.
        //
        var currentTicks = CurrentTicks;
        var timer = (DispatcherTimer)sender;
        long earliestWakeupTicks = 0;
        if (timer.Tag != null)
            earliestWakeupTicks = (long)timer.Tag;
        if (earliestWakeupTicks > currentTicks)
        {
            timer.Stop();
            timer.Interval = TimeSpan.FromTicks(earliestWakeupTicks - currentTicks);
            timer.Start();
            return;
        }

        _interlockState = InterlockState.Idle;

        if (_needToCommitChannel)
        {
            CommitChannel();

            //schedule the next render so we're back on the np-commit-render pattern
            ScheduleNextRenderOp(TimeSpan.Zero);
        }

        timer.Stop();
    }

    //+---------------------------------------------------------------------
    //
    //  Private Methods
    //


    private void RegisterForNotifications(DUCE.Channel channel)
    {
        DUCE.MILCMD_PARTITION_REGISTERFORNOTIFICATIONS registerCmd;

        registerCmd.Type = MILCMD.MilCmdPartitionRegisterForNotifications;
        registerCmd.Enable = 1; // Enable notifications.

        unsafe
        {
            channel.SendCommand(
                (byte*)&registerCmd,
                sizeof(DUCE.MILCMD_PARTITION_REGISTERFORNOTIFICATIONS)
            );
        }
    }


    //+---------------------------------------------------------------------
    //
    //  Private Fields
    //

    internal DUCE.ChannelSet GetChannels()
    {
        DUCE.ChannelSet channelSet;
        channelSet.Channel = _channelManager.Channel;
        channelSet.OutOfBandChannel = _channelManager.OutOfBandChannel;
        return channelSet;
    }

    private event EventHandler _renderCompleteHandlers;

    private event ResourcesUpdatedHandler _resourcesUpdatedHandlers;

    internal event EventHandler Rendering;

    internal event EventHandler CommittingBatch;

    private class InvokeOnRenderCallback
    {
        private readonly object _arg;
        private readonly DispatcherOperationCallback _callback;

        public InvokeOnRenderCallback(
            DispatcherOperationCallback callback,
            object arg)
        {
            _callback = callback;
            _arg = arg;
        }

        public void DoWork()
        {
            _callback(_arg);
        }
    }

    internal delegate void ResourcesUpdatedHandler(DUCE.Channel channel, bool skipOnChannelCheck);


    //+---------------------------------------------------------------------
    //
    //  Animation Smoothing
    //


    private enum InterlockState
    {
        Disabled = 0,

        RequestedStart,

        Idle,

        WaitingForResponse,

        WaitingForNextFrame
    }
}