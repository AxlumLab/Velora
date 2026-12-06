// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if WPF_XPLAT
#nullable enable

using System.Threading;
using System.Windows.Interop;
using Wpf.Platform;
using Wpf.Platform.Dispatching;

namespace System.Windows.Threading;

public sealed partial class Dispatcher
{
    private readonly ManualResetEventSlim _xplatWakeEvent = new(false);
    private bool _xplatAlive;
    private Timer? _xplatFallbackTimer;
    private ulong _xplatTimerId;
    private DispatcherFrame? _xplatTopFrame;

    private static IDispatcherBackend? GetXplatDispatcherBackend()
    {
        return WpfPlatform.IsInitialized ? WpfPlatform.Current.Dispatcher : null;
    }

    private void InitXplat()
    {
        _xplatAlive = true;
    }

    private void ShutdownXplat()
    {
        lock (_instanceLock)
        {
            _xplatAlive = false;
        }

        KillWin32Timer();
        _xplatWakeEvent.Set();
    }

    private void XplatWakeUp()
    {
        _xplatWakeEvent.Set();
        GetXplatDispatcherBackend()?.WakeUp();
    }

    private void XplatNotifyShutdownStarted()
    {
        _xplatWakeEvent.Set();
        if (_frameDepth == 1) GetXplatDispatcherBackend()?.RequestExit();
    }

    private void PushFrameXplatImpl(DispatcherFrame frame)
    {
        SynchronizationContext? oldSyncContext = null;

        _frameDepth++;
        try
        {
            oldSyncContext = SynchronizationContext.Current;
            var newSyncContext = new DispatcherSynchronizationContext(this);
            SynchronizationContext.SetSynchronizationContext(newSyncContext);

            try
            {
                var backend = _frameDepth == 1 ? GetXplatDispatcherBackend() : null;
                if (backend is not null)
                {
                    _xplatTopFrame = frame;
                    try
                    {
                        DrainXplatQueue(frame);

                        if (frame.Continue && !_hasShutdownStarted)
                            backend.RunEventLoop(() => OnXplatEventLoopTick(frame, backend));
                    }
                    finally
                    {
                        _xplatTopFrame = null;
                    }
                }
                else
                {
                    while (frame.Continue && !_hasShutdownStarted)
                    {
                        _xplatWakeEvent.Reset();
                        DrainXplatQueue(frame);

                        if (!frame.Continue || _hasShutdownStarted) break;

                        _xplatWakeEvent.Wait(50);
                    }
                }

                if (_frameDepth == 1 && _hasShutdownStarted) ShutdownImpl();
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(oldSyncContext);
            }
        }
        finally
        {
            _frameDepth--;
            if (_frameDepth == 0) _exitAllFrames = false;
        }
    }

    private void OnXplatEventLoopTick(DispatcherFrame frame, IDispatcherBackend backend)
    {
        if (_disableProcessingCount > 0)
            throw new InvalidOperationException(SR.DispatcherProcessingDisabledButStillPumping);

        DrainXplatQueue(frame);

        if (!frame.Continue || _hasShutdownStarted) backend.RequestExit();
    }

    private void DrainXplatQueue(DispatcherFrame? frame)
    {
        while ((frame?.Continue ?? true) && !_hasShutdownStarted)
        {
            bool hasWork;
            lock (_instanceLock)
            {
                if (_queue is null)
                {
                    hasWork = false;
                }
                else
                {
                    var max = _queue.MaxPriority;
                    hasWork = max is not DispatcherPriority.Invalid and not DispatcherPriority.Inactive;
                }
            }

            if (!hasWork) break;

            ProcessQueue();
        }

        DispatcherHooks? hooks = null;
        var idle = false;
        lock (_instanceLock)
        {
            idle = _postedProcessingType < PROCESS_BACKGROUND;
            if (idle) hooks = _hooks;
        }

        if (idle && !_hasShutdownStarted)
        {
            hooks?.RaiseDispatcherInactive(this);
            ComponentDispatcher.RaiseIdle();
        }
    }

    private void SetXplatTimer(int dueTimeInTicks)
    {
        if (IsWindowNull()) return;

        KillWin32Timer();

        var delta = dueTimeInTicks - Environment.TickCount;
        if (delta < 1) delta = 1;

        if (GetXplatDispatcherBackend() is { } backend)
        {
            _xplatTimerId = backend.ScheduleTimer((ulong)delta, OnXplatTimerFired);
            _isWin32TimerSet = true;
        }
        else
        {
            _xplatFallbackTimer = new Timer(
                static state =>
                {
                    var dispatcher = (Dispatcher)state!;
                    if (!dispatcher.HasShutdownFinished)
                        dispatcher.BeginInvoke(
                            DispatcherPriority.Send,
                            (DispatcherOperationCallback)(static d =>
                            {
                                ((Dispatcher)d).OnXplatTimerFired();
                                return null;
                            }),
                            dispatcher);
                },
                this,
                delta,
                Timeout.Infinite);
            _isWin32TimerSet = true;
        }
    }

    private void KillXplatTimer()
    {
        if (_xplatTimerId != 0)
        {
            var id = _xplatTimerId;
            _xplatTimerId = 0;
            try
            {
                GetXplatDispatcherBackend()?.CancelTimer(id);
            }
            catch (ObjectDisposedException)
            {
                // Timer already fired or backend disposed.
            }
        }

        _xplatFallbackTimer?.Dispose();
        _xplatFallbackTimer = null;
        _isWin32TimerSet = false;
    }

    private void OnXplatTimerFired()
    {
        if (HasShutdownFinished) return;

        _xplatTimerId = 0;
        _xplatFallbackTimer?.Dispose();
        _xplatFallbackTimer = null;
        _isWin32TimerSet = false;

        PromoteTimers(Environment.TickCount);

        var topFrame = _xplatTopFrame;
        DrainXplatQueue(topFrame);

        if (topFrame is not null && (!topFrame.Continue || _hasShutdownStarted))
            GetXplatDispatcherBackend()?.RequestExit();
    }
}
#endif