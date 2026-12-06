// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if DEBUG
#define TRACE
#endif // DEBUG

using System.ComponentModel;
using System.Windows.Threading;
using MS.Utility;

namespace System.Windows.Media.Animation;

internal sealed class TimeManager : DispatcherObject
{
    private readonly Queue<WeakReference> _eventQueue;

    private TimeIntervalCollection _currentTickInterval;


#if DEBUG

    private int _frameCount;

#endif // DEBUG

    private TimeState _lastTimeState;


    private bool _needClockCleanup;

    private bool _nextTickTimeQueried,
        _isInTick,
        _lockTickTime;

    private TimeSpan _pauseTime;
    private TimeSpan _startTime;

    private IClock _systemClock;


    private EventHandler _userNeedTickSooner;


    public TimeManager()
        : this(null)
    {
    }

    public TimeManager(IClock clock)
    {
        _eventQueue = new Queue<WeakReference>();
        Clock = clock;
        State = TimeState.Stopped;
        _lastTimeState = TimeState.Stopped;
        InternalCurrentGlobalTime = new TimeSpan(-1);
        LastTickTime = new TimeSpan(-1);
        _nextTickTimeQueried = false;
        _isInTick = false;
        ParallelTimeline timeManagerTimeline = new(new TimeSpan(0), Duration.Forever);
        timeManagerTimeline.Freeze();
        TimeManagerClock = new ClockGroup(timeManagerTimeline);
        TimeManagerClock.MakeRoot(this);
    }


    public IClock Clock
    {
        get =>
            //                 VerifyAccess();
            _systemClock;
        set
        {
            //                 VerifyAccess();
            if (value != null)
            {
                _systemClock = value;
            }
            else
            {
                if (MediaContext.IsClockSupported)
                    _systemClock = MediaContext.From(Dispatcher);
                else
                    _systemClock = new GTCClock();
            }
        }
    }

    public TimeSpan? CurrentTime
    {
        get
        {
            //                 VerifyAccess();

            if (State == TimeState.Stopped) return null;

            return InternalCurrentGlobalTime;
        }
    }

    public bool IsDirty { get; private set; }


    internal TimeSpan InternalCurrentGlobalTime { get; private set; }

    internal bool InternalIsStopped => State == TimeState.Stopped;

    internal TimeIntervalCollection InternalCurrentIntervals
    {
        get => _currentTickInterval;
        set => _currentTickInterval = value; // This allows temporarily setting custom interval values
    }

    internal TimeSpan LastTickDelta => InternalCurrentGlobalTime - LastTickTime;

    internal TimeSpan LastTickTime { get; private set; }

    internal ClockGroup TimeManagerClock { get; }

    internal TimeState State { get; private set; }


    public void Pause()
    {
        //             VerifyAccess();
        if (State == TimeState.Running)
        {
            // Record the pause time
            _pauseTime = _systemClock.CurrentTime;

            // Stop the tree from responding to ticks
            State = TimeState.Paused;
        }
    }

    public void Restart()
    {
        //             VerifyAccess();
        // Remember the current state
        var oldState = State;

        // Stop and start
        Stop();
        Start();

        // Go back to the old state
        State = oldState;

        // If we were paused, update the pause position to the start position
        if (State == TimeState.Paused) _pauseTime = _startTime;
    }

    public void Resume()
    {
        //             VerifyAccess();
        if (State == TimeState.Paused)
        {
            // Adjust the starting time
            _startTime = _startTime + _systemClock.CurrentTime - _pauseTime;

            // Restart the tree
            State = TimeState.Running;

            // See if we need to tick sooner now that we are running
            if (GetNextTickNeeded() >= TimeSpan.Zero) NotifyNewEarliestFutureActivity();
        }
    }

    public void Seek(int offset, TimeSeekOrigin origin)
    {
        if (State >= TimeState.Paused)
        {
            switch (origin)
            {
                case TimeSeekOrigin.BeginTime:
                    // Use the offset as the new time;
                    break;

                case TimeSeekOrigin.Duration:
                    // Undefined for the global clock
                    return;

                default:
                    // Invalid enum argument
                    throw new InvalidEnumArgumentException(SR.Format(SR.Enum_Invalid, "TimeSeekOrigin"));
            }

            // Truncate to the beginning
            if (offset < 0) offset = 0;

            var offsetTime = TimeSpan.FromMilliseconds((double)offset);

            // Only do the work if we actually moved
            if (offsetTime != InternalCurrentGlobalTime)
            {
                // Set the new global time
                InternalCurrentGlobalTime = offsetTime;

                // Adjust the starting time for future ticks
                _startTime = _systemClock.CurrentTime - InternalCurrentGlobalTime;

                // Update the timing tree accordingly
                TimeManagerClock.ComputeTreeState();
            }
        }
    }

    public void Start()
    {
        //             VerifyAccess();
        if (State == TimeState.Stopped)
        {
            // Reset the state of the timing tree
            LastTickTime = TimeSpan.Zero;

            // Start the tree
            _startTime = _systemClock.CurrentTime;
            InternalCurrentGlobalTime = TimeSpan.Zero;
            State = TimeState.Running;
            TimeManagerClock.RootActivate();
        }
    }

    public void Stop()
    {
        //             VerifyAccess();
        if (State >= TimeState.Paused)
        {
            TimeManagerClock.RootDisable();
            State = TimeState.Stopped;
        }
    }

    public void Tick()
    {
        try
        {
#if DEBUG
            // On a regular interval, clean up our tables of known
            // timelines and clocks
            if (++_frameCount >= 1000) // Should be about once every 10s
            {
                Timeline.CleanKnownTimelinesTable();
                Animation.Clock.CleanKnownClocksTable();
                _frameCount = 0;
            }
#endif // DEBUG
            // Don't need to worry about needing a tick sooner
            _nextTickTimeQueried = false;

            // Mark the tree as clean immediately. If any changes occur during
            // processing of the tick, the tree will be marked as dirty again.
            IsDirty = false;

            // No effect unless we are in the running state
            if (State == TimeState.Running)
            {
                // Figure out the current time
                InternalCurrentGlobalTime = GetCurrentGlobalTime();

                // Start the tick
                _isInTick = true;
            }

            // Trace the start of the tick and pass along the absolute time to which
            // we are ticking.
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnimation | EventTrace.Keyword.KeywordPerf,
                EventTrace.Event.WClientTimeManagerTickBegin,
                (_startTime + InternalCurrentGlobalTime).Ticks / TimeSpan.TicksPerMillisecond);

            // Run new property querying logic on the timing tree
            if (_lastTimeState == TimeState.Stopped && State == TimeState.Stopped) // We were stopped the whole time
            {
                _currentTickInterval = TimeIntervalCollection.CreateNullPoint();
            }
            else // We were not stopped at some time, so process the tick interval
            {
                _currentTickInterval =
                    TimeIntervalCollection.CreateOpenClosedInterval(LastTickTime, InternalCurrentGlobalTime);

                // If at either tick we were stopped, add the null point to represent that
                if (_lastTimeState == TimeState.Stopped || State == TimeState.Stopped)
                    _currentTickInterval.AddNullPoint();
            }

            // Compute the tree state, using _currentTickInterval to compute the events that occured
            TimeManagerClock.ComputeTreeState();

            // Cache TimeManager state at this time
            _lastTimeState = State;

            // When the tick is done, we raise timing events
            RaiseEnqueuedEvents();
        }
        finally
        {
            _isInTick = false;

            // Cache the tick time
            LastTickTime = InternalCurrentGlobalTime;

            //trace the end of the tick
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnimation | EventTrace.Keyword.KeywordPerf,
                EventTrace.Event.WClientTimeManagerTickEnd);
        }

        // At the end of every tick clean up GC'ed clocks, if necessary
        CleanupClocks();
    }

    // Get the maximumum desired framerate that has been set in one of our
    // top-level clock.
    internal int GetMaxDesiredFrameRate()
    {
        return TimeManagerClock.GetMaxDesiredFrameRate();
    }


    private void CleanupClocks()
    {
        // We only run the clean-up procedure if we previously detected
        // that some clocks were GC'ed. The detection occurs in the
        // finalizer thread, perhaps concurrently with the execution of
        // this method. See the comments in the ScheduleClockCleanup
        // method for why we don't need to lock to protect against that
        // concurrency.

        if (_needClockCleanup)
        {
            // We are about to clean up, so clear the bit first. That way
            // if another thread sets the bit again then at worst we
            // have to run through the process one more time, with no ill
            // consequences other than a small run-time hit. If we wait to
            // set the bit until after we actually cleaned up we may fail
            // to detect any clocks that are GC'ed while we are cleaning
            // up.
            _needClockCleanup = false;
            TimeManagerClock.RootCleanChildren();
        }
    }

    internal void AddToEventQueue(Clock sender)
    {
        _eventQueue.Enqueue(sender.WeakReference);
    }

    internal TimeSpan GetCurrentGlobalTime()
    {
        // The conversion depends on our current state
        switch (State)
        {
            case TimeState.Stopped:

                // If we are stopped, the current global time is always zero
                return TimeSpan.Zero;

            case TimeState.Paused:

                // If we are paused, the real-world clock appears to us as if it's
                // stopped at the pause time
                return _pauseTime - _startTime;

            case TimeState.Running:

                // If we are running, use the actual real-world clock.
                // However, keep time "frozen" while processing a tick or
                // by request.
                if (_isInTick || _lockTickTime) return InternalCurrentGlobalTime;

                return _systemClock.CurrentTime - _startTime;

            default:

                Debug.Fail("Unrecognized TimeState enumeration value");
                return TimeSpan.Zero;
        }
    }

    internal void LockTickTime()
    {
        _lockTickTime = true;
    }

    internal void NotifyNewEarliestFutureActivity()
    {
        if (_nextTickTimeQueried && _userNeedTickSooner != null)
        {
            _nextTickTimeQueried = false;
            _userNeedTickSooner(this, EventArgs.Empty);
        }
    }

    private void RaiseEnqueuedEvents()
    {
        while (_eventQueue.Count > 0)
        {
            var instance = _eventQueue.Dequeue();
            var clock = (Clock)instance.Target;

            clock?.RaiseAccumulatedEvents();
        }
    }

    internal void ScheduleClockCleanup()
    {
        // To clean up GC'ed clocks we set a bit when a finalizer runs (in
        // the finalizer thread). Later, in the UI thraed, we run the
        // CleanupClocks method which checks whether this bit is set and
        // executes the clean-up procedure if it is. This can be done
        // entirely without locks, even on multiprocessor machines,
        // because of the sequence in which the variable is accessed. In
        // particular, note that this method sets the bit unconditionally,
        // which means we can essentially treat it as atomic.
        //
        // Consider the possible sequences:
        //
        //  1.  The bit is already set when this method runs
        //      In that case we are definitely in a safe situation because
        //      we won't change the value of the bit, so this call is a
        //      no-op.
        //
        //  2.  The bit is not set when this method runs
        //      In that case we need to consider what the UI thread may do.
        //      Other threads running this method are irrelevant because
        //      the method is essentially atomic, and thanks to UI context
        //      affinity there can only be one UI thread running. If that
        //      thread is running CleanupClocks at the same time that this
        //      thread is running this method then there are three cases:
        //      a)  We set the bit before CleanupClocks checks the bit
        //          This is obviously safe -- the other method will run the
        //          clean-up procedure immediately.
        //      b)  We set the bit after CleanupClocks checks the bit but
        //          before it clears it. This is actually case 1, because
        //          CleanupClocks only does anything if the bit was already
        //          set. Case 1 is a no-op, so we are safe.
        //      c)  We set the bit after CleanupClocks checks and clears
        //          the bit. This may happen before, during or after the
        //          clean-up procedure, but all cases are safe because this
        //          bit won't be checked again by this invocation of
        //          CleanupClocks. All that will happen is that we will
        //          need to run CleanupClocks again at some point in the
        //          future. In the worst case this is nothing more than a
        //          small waste of time because the clock whose
        //          finalization we are detecting may be cleaned up already
        //          by the current invocation of CleanupClocks. However,
        //          the operation is still safe.
        //
        // We are trading off the cost of locking every time against the
        // cost of an occasional unnecessary clean-up procedure. The latter
        // seems a lot less likely, and therefore smaller in the long run.

        _needClockCleanup = true;
    }

    internal void SetDirty()
    {
        IsDirty = true;
    }

    internal void UnlockTickTime()
    {
        _lockTickTime = false;
    }

    internal TimeSpan GetNextTickNeeded()
    {
        //             VerifyAccess();
        _nextTickTimeQueried = true;

        if (State == TimeState.Running)
        {
            // We are running, see how soon the tree needs updating
            var nextTickNeededTime = TimeManagerClock.InternalNextTickNeededTime;

            if (nextTickNeededTime.HasValue)
            {
                // Get the time the time manager has been running as of this moment.
                var timeManagerCurrentTime = _systemClock.CurrentTime - _startTime;

                // Calculate how long from "now" we'll need another tick.
                var nextTickNeededTimeFromCurrentTime = nextTickNeededTime.Value - timeManagerCurrentTime;

                if (nextTickNeededTimeFromCurrentTime <= TimeSpan.Zero)
                    // We've already past the time at which we need another
                    // tick so tick again ASAP.
                    return TimeSpan.Zero;

                // Return the time until we need another tick
                return nextTickNeededTimeFromCurrentTime;
            }

            // The tree does not need any ticks in the future
            return TimeSpan.FromTicks(-1);
        }

        // Our state is not Running, so we don't have any ticks coming up
        return TimeSpan.FromTicks(-1);
    }


    internal event EventHandler NeedTickSooner
    {
        add =>
            //                 VerifyAccess();
            _userNeedTickSooner += value;
        remove =>
            //                 VerifyAccess();
            _userNeedTickSooner -= value;
    }


#if DEBUG

    internal void Dump()
    {
        TimeManagerClock.Dump();
    }

#endif // DEBUG


    internal class GTCClock : IClock
    {
        TimeSpan IClock.CurrentTime => TimeSpan.FromTicks(DateTime.Now.Ticks);
    }


    internal class TestTimingClock : IClock
    {
        public TimeSpan CurrentTime { get; set; }
    }
}