using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using Wpf.Backend.Impeller.Interop;
using Wpf.Platform.Dispatching;

namespace Wpf.Backend.Impeller;

internal sealed class ImpellerDispatcherBackend : IDispatcherBackend, IDisposable
{
    private readonly ImpellerPlatformHost _host;
    private readonly Lock _timerLock = new();
    private readonly Dictionary<ulong, TimerState> _timers = [];
    private bool _disposed;

    public ImpellerDispatcherBackend(ImpellerPlatformHost host)
    {
        _host = host;
    }

    public unsafe void RunEventLoop(Action onTick)
    {
        ArgumentNullException.ThrowIfNull(onTick);
        ObjectDisposedException.ThrowIf(_disposed, this);

        var runState = new RunLoopState(_host, onTick);
        var handle = GCHandle.Alloc(runState);
        try
        {
            NativeMethods.DispatcherRun(
                _host.HostHandle,
                &OnTickCallback,
                GCHandle.ToIntPtr(handle)).ThrowIfFailed(nameof(RunEventLoop));

            runState.Exception?.Throw();
        }
        finally
        {
            handle.Free();
        }
    }

    public void WakeUp()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        NativeMethods.DispatcherWake(_host.HostHandle).ThrowIfFailed(nameof(WakeUp));
    }

    public void RequestExit()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        NativeMethods.DispatcherRequestExit(_host.HostHandle).ThrowIfFailed(nameof(RequestExit));
    }

    public unsafe ulong ScheduleTimer(ulong delayMs, Action callback)
    {
        ArgumentNullException.ThrowIfNull(callback);
        ObjectDisposedException.ThrowIf(_disposed, this);

        var state = new TimerState(this, callback);
        var gcHandle = GCHandle.Alloc(state);
        state.SelfHandle = gcHandle;

        ulong timerId;
        WpfResult result;
        try
        {
            result = NativeMethods.DispatcherScheduleTimer(
                _host.HostHandle,
                delayMs,
                &OnTimerCallback,
                GCHandle.ToIntPtr(gcHandle),
                out timerId);
        }
        catch
        {
            if (state.TryClaimDisposal()) gcHandle.Free();
            throw;
        }

        if (result != WpfResult.Ok)
        {
            if (state.TryClaimDisposal()) gcHandle.Free();
            result.ThrowIfFailed(nameof(ScheduleTimer));
        }

        lock (_timerLock)
        {
            if (!state.IsDisposed) _timers[timerId] = state;
        }

        return timerId;
    }

    public void CancelTimer(ulong timerId)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        NativeMethods.DispatcherCancelTimer(_host.HostHandle, timerId).ThrowIfFailed(nameof(CancelTimer));

        lock (_timerLock)
        {
            if (_timers.Remove(timerId, out var state) && state.TryClaimDisposal()) state.SelfHandle.Free();
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        lock (_timerLock)
        {
            foreach (var state in _timers.Values)
                if (state.TryClaimDisposal() && state.SelfHandle.IsAllocated)
                    state.SelfHandle.Free();

            _timers.Clear();
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnTickCallback(nint userData)
    {
        if (userData == nint.Zero) return;

        var handle = GCHandle.FromIntPtr(userData);
        if (handle.Target is not RunLoopState state) return;

        try
        {
            state.OnTick();
        }
        catch (Exception ex)
        {
            state.Exception = ExceptionDispatchInfo.Capture(ex);
            _ = NativeMethods.DispatcherRequestExit(state.Host.HostHandle);
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnTimerCallback(nint userData, ulong timerId)
    {
        if (userData == nint.Zero) return;

        var gcHandle = GCHandle.FromIntPtr(userData);
        if (gcHandle.Target is not TimerState state) return;

        if (!state.TryClaimDisposal()) return;

        lock (state.Owner._timerLock)
        {
            state.Owner._timers.Remove(timerId);
        }

        gcHandle.Free();

        try
        {
            state.Callback();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Unhandled exception in dispatcher timer callback {timerId}: {ex}");
        }
    }

    private sealed class RunLoopState(ImpellerPlatformHost host, Action onTick)
    {
        public ImpellerPlatformHost Host { get; } = host;
        public Action OnTick { get; } = onTick;
        public ExceptionDispatchInfo? Exception { get; set; }
    }

    private sealed class TimerState(ImpellerDispatcherBackend owner, Action callback)
    {
        private int _disposed;

        public ImpellerDispatcherBackend Owner { get; } = owner;
        public Action Callback { get; } = callback;
        public GCHandle SelfHandle { get; set; }
        public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

        public bool TryClaimDisposal()
        {
            return Interlocked.Exchange(ref _disposed, 1) == 0;
        }
    }
}