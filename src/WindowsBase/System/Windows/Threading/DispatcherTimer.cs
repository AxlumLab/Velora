// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Threading;

public class DispatcherTimer
{
    // This is the object we use to synchronize access.
    private readonly object _instanceLock = new();

    // Note: We cannot BE a dispatcher-affinity object because we can be
    // created by a worker thread.  We are still associated with a
    // dispatcher (where we post the item) but we can be accessed
    // by any thread.

    internal int _dueTimeInTicks; // used by Dispatcher
    private TimeSpan _interval;
    private bool _isEnabled;
    private DispatcherOperation _operation;

    private DispatcherPriority _priority; // NOTE: should be Priority

    public DispatcherTimer() :
        this(DispatcherPriority.Background) // NOTE: should be Priority Dispatcher.BackgroundPriority
    {
    }

    public DispatcherTimer(DispatcherPriority priority) // NOTE: should be Priority
    {
        Initialize(Dispatcher.CurrentDispatcher, priority, TimeSpan.FromMilliseconds(0));
    }

    public DispatcherTimer(DispatcherPriority priority, Dispatcher dispatcher) // NOTE: should be Priority
    {
        ArgumentNullException.ThrowIfNull(dispatcher);

        Initialize(dispatcher, priority, TimeSpan.FromMilliseconds(0));
    }

    public DispatcherTimer(TimeSpan interval, DispatcherPriority priority, EventHandler callback,
        Dispatcher dispatcher) // NOTE: should be Priority
    {
        ArgumentNullException.ThrowIfNull(callback);
        ArgumentNullException.ThrowIfNull(dispatcher);

        if (interval.TotalMilliseconds < 0)
            throw new ArgumentOutOfRangeException(nameof(interval), SR.TimeSpanPeriodOutOfRange_TooSmall);

        if (interval.TotalMilliseconds > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(interval), SR.TimeSpanPeriodOutOfRange_TooLarge);

        Initialize(dispatcher, priority, interval);

        Tick += callback;
        Start();
    }

    public Dispatcher Dispatcher { get; private set; }

    public bool IsEnabled
    {
        get => _isEnabled;

        set
        {
            lock (_instanceLock)
            {
                if (!value && _isEnabled)
                    Stop();
                else if (value && !_isEnabled) Start();
            }
        }
    }

    public TimeSpan Interval
    {
        get => _interval;

        set
        {
            var updateWin32Timer = false;

            if (value.TotalMilliseconds < 0)
                throw new ArgumentOutOfRangeException(nameof(value), SR.TimeSpanPeriodOutOfRange_TooSmall);

            if (value.TotalMilliseconds > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(value), SR.TimeSpanPeriodOutOfRange_TooLarge);

            lock (_instanceLock)
            {
                _interval = value;

                if (_isEnabled)
                {
                    _dueTimeInTicks = Environment.TickCount + (int)_interval.TotalMilliseconds;
                    updateWin32Timer = true;
                }
            }

            if (updateWin32Timer) Dispatcher.UpdateWin32Timer();
        }
    }

    public object Tag { get; set; }

    public void Start()
    {
        lock (_instanceLock)
        {
            if (!_isEnabled)
            {
                _isEnabled = true;

                Restart();
            }
        }
    }

    public void Stop()
    {
        var updateWin32Timer = false;

        lock (_instanceLock)
        {
            if (_isEnabled)
            {
                _isEnabled = false;
                updateWin32Timer = true;

                // If the operation is in the queue, abort it.
                _operation?.Abort();
                _operation = null;
            }
        }

        if (updateWin32Timer) Dispatcher.RemoveTimer(this);
    }

    public event EventHandler Tick;


    private void Initialize(Dispatcher dispatcher, DispatcherPriority priority, TimeSpan interval)
    {
        // Note: all callers of this have a "priority" parameter.
        Dispatcher.ValidatePriority(priority, "priority");
        if (priority == DispatcherPriority.Inactive) throw new ArgumentException(SR.InvalidPriority, nameof(priority));

        Dispatcher = dispatcher;
        _priority = priority;
        _interval = interval;
    }

    private void Restart()
    {
        lock (_instanceLock)
        {
            if (_operation != null)
                // Timer has already been restarted, e.g. Start was called form the Tick handler.
                return;

            // BeginInvoke a new operation.
            _operation = Dispatcher.BeginInvoke(
                DispatcherPriority.Inactive,
                (DispatcherOperationCallback)(state => ((DispatcherTimer)state).FireTick()),
                this);


            _dueTimeInTicks = Environment.TickCount + (int)_interval.TotalMilliseconds;

            if (_interval.TotalMilliseconds == 0 && Dispatcher.CheckAccess())
                // shortcut - just promote the item now
                Promote();
            else
                Dispatcher.AddTimer(this);
        }
    }

    internal void Promote() // called from Dispatcher
    {
        lock (_instanceLock)
        {
            // Simply promote the operation to it's desired priority.
            _operation?.Priority = _priority;
        }
    }

    private object FireTick()
    {
        // The operation has been invoked, so forget about it.
        _operation = null;

        // The dispatcher thread is calling us because item's priority
        // was changed from inactive to something else.
        if (Tick != null) Tick(this, EventArgs.Empty);

        // If we are still enabled, start the timer again.
        if (_isEnabled) Restart();

        return null;
    }
}