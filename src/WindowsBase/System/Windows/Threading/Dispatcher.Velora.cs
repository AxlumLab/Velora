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

    private static IDispatcherBackend? GetVeloraDispatcherBackend()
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

    private void VeloraWakeUp()
    {
        _xplatWakeEvent.Set();
        GetVeloraDispatcherBackend()?.WakeUp();
    }

    private void VeloraNotifyShutdownStarted()
    {
        _xplatWakeEvent.Set();
        if (_frameDepth == 1) GetVeloraDispatcherBackend()?.RequestExit();
    }

    private void PushFrameVeloraImpl(DispatcherFrame frame)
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
                var backend = _frameDepth == 1 ? GetVeloraDispatcherBackend() : null;
                if (backend is not null)
                {
                    _xplatTopFrame = frame;
                    try
                    {
                        DrainVeloraQueue(frame);

                        if (frame.Continue && !_hasShutdownStarted)
                            backend.RunEventLoop(() => OnVeloraEventLoopTick(frame, backend));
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
                        DrainVeloraQueue(frame);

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

    private void OnVeloraEventLoopTick(DispatcherFrame frame, IDispatcherBackend backend)
    {
        if (_disableProcessingCount > 0)
            throw new InvalidOperationException(SR.DispatcherProcessingDisabledButStillPumping);

        DrainVeloraQueue(frame);

        if (!frame.Continue || _hasShutdownStarted) backend.RequestExit();
    }

    private void DrainVeloraQueue(DispatcherFrame? frame)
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

    private void SetVeloraTimer(int dueTimeInTicks)
    {
        if (IsWindowNull()) return;

        KillWin32Timer();

        var delta = dueTimeInTicks - Environment.TickCount;
        if (delta < 1) delta = 1;

        if (GetVeloraDispatcherBackend() is { } backend)
        {
            _xplatTimerId = backend.ScheduleTimer((ulong)delta, OnVeloraTimerFired);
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
                                ((Dispatcher)d).OnVeloraTimerFired();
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

    private void KillVeloraTimer()
    {
        if (_xplatTimerId != 0)
        {
            var id = _xplatTimerId;
            _xplatTimerId = 0;
            try
            {
                GetVeloraDispatcherBackend()?.CancelTimer(id);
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

    private void OnVeloraTimerFired()
    {
        if (HasShutdownFinished) return;

        _xplatTimerId = 0;
        _xplatFallbackTimer?.Dispose();
        _xplatFallbackTimer = null;
        _isWin32TimerSet = false;

        PromoteTimers(Environment.TickCount);

        var topFrame = _xplatTopFrame;
        DrainVeloraQueue(topFrame);

        if (topFrame is not null && (!topFrame.Continue || _hasShutdownStarted))
            GetVeloraDispatcherBackend()?.RequestExit();
    }
}
#endif