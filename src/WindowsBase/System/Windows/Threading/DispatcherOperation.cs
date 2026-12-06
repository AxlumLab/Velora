// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using MS.Internal;

namespace System.Windows.Threading;

public class DispatcherOperation
{
    private static readonly ContextCallback _invokeInSecurityContext;
    private readonly object _args;

    internal readonly Delegate _method;
    private readonly int _numArgs;

    internal readonly DispatcherOperationTaskSource _taskSource; // also used from Dispatcher
    private readonly bool _useAsyncSemantics;

    private EventHandler _aborted;
    private EventHandler _completed;
    private Exception _exception;

    private CulturePreservingExecutionContext _executionContext;

    internal PriorityItem<DispatcherOperation> _item; // The Dispatcher sets this when it enques/deques the item.
    private DispatcherPriority _priority;
    private object _result;

    internal DispatcherOperationStatus _status; // set from Dispatcher

    static DispatcherOperation()
    {
        _invokeInSecurityContext = InvokeInSecurityContext;
    }

    internal DispatcherOperation(
        Dispatcher dispatcher,
        Delegate method,
        DispatcherPriority priority,
        object args,
        int numArgs,
        DispatcherOperationTaskSource taskSource,
        bool useAsyncSemantics)
    {
        Dispatcher = dispatcher;
        _method = method;
        _priority = priority;
        _numArgs = numArgs;
        _args = args;

        _executionContext = CulturePreservingExecutionContext.Capture();

        _taskSource = taskSource;
        _taskSource.Initialize(this);

        _useAsyncSemantics = useAsyncSemantics;
    }

    internal DispatcherOperation(
        Dispatcher dispatcher,
        Delegate method,
        DispatcherPriority priority,
        object args,
        int numArgs) : this(
        dispatcher,
        method,
        priority,
        args,
        numArgs,
        new DispatcherOperationTaskSource<object>(),
        false)
    {
    }

    internal DispatcherOperation(
        Dispatcher dispatcher,
        DispatcherPriority priority,
        Action action) : this(
        dispatcher,
        action,
        priority,
        null,
        0,
        new DispatcherOperationTaskSource<object>(),
        true)
    {
    }

    internal DispatcherOperation(
        Dispatcher dispatcher,
        DispatcherPriority priority,
        Delegate method,
        object[] args) : this(
        dispatcher,
        method,
        priority,
        args,
        -1,
        new DispatcherOperationTaskSource<object>(),
        true)
    {
    }

    public Dispatcher Dispatcher { get; }

    public DispatcherPriority Priority // NOTE: should be Priority
    {
        get => _priority;

        set
        {
            Dispatcher.ValidatePriority(value, "value");

            if (value != _priority && Dispatcher.SetPriority(this, value)) _priority = value;
        }
    }

    public DispatcherOperationStatus Status => _status;

    public Task Task => _taskSource.GetTask();

    internal string Name => _method.Method.DeclaringType + "." + _method.Method.Name;

    internal long Id
    {
        get
        {
            long addr;
            unsafe
            {
                // we need a non-readonly field of a pointer-compatible type (using _priority)
                fixed (DispatcherPriority* pb = &_priority)
                {
                    addr = (long)pb;
                }
            }

            return addr;
        }
    }

    public object Result
    {
        get
        {
            if (_useAsyncSemantics)
            {
                // New semantics require waiting for the operation to
                // complete.
                //
                // Use DispatcherOperation.Wait instead of Task.Wait to handle
                // waiting on the same thread.
                Wait();

                if (_status is DispatcherOperationStatus.Completed or
                    DispatcherOperationStatus.Aborted)
                    // We know the operation has completed, and the
                    // _taskSource has been completed,  so it safe to ask
                    // the task for the Awaiter, and the awaiter for the result.
                    // We don't actually care about the result, but this gives the
                    // Task the chance to throw any captured exceptions.
                    Task.GetAwaiter().GetResult();
            }

            return _result;
        }
    }

    private object DispatcherLock => Dispatcher._instanceLock;

    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public TaskAwaiter GetAwaiter()
    {
        return Task.GetAwaiter();
    }

    public DispatcherOperationStatus Wait()
    {
        return Wait(TimeSpan.FromMilliseconds(-1));
    }

    public DispatcherOperationStatus Wait(TimeSpan timeout)
    {
        if ((_status == DispatcherOperationStatus.Pending || _status == DispatcherOperationStatus.Executing) &&
            timeout.TotalMilliseconds != 0)
        {
            if (Dispatcher.Thread == Thread.CurrentThread)
            {
                if (_status == DispatcherOperationStatus.Executing)
                    // We are the dispatching thread, and the current operation state is
                    // executing, which means that the operation is in the middle of
                    // executing (on this thread) and is trying to wait for the execution
                    // to complete.  Unfortunately, the thread will now deadlock, so
                    // we throw an exception instead.
                    throw new InvalidOperationException(SR.ThreadMayNotWaitOnOperationsAlreadyExecutingOnTheSameThread);

                // We are the dispatching thread for this operation, so
                // we can't block.  We will push a frame instead.
                DispatcherOperationFrame frame = new(this, timeout);
                Dispatcher.PushFrame(frame);
            }
            else
            {
                // We are some external thread, so we can just block.  Of
                // course this means that the Dispatcher (queue)for this
                // thread (if any) is now blocked.  The COM STA model 
                // suggests that we should pump certain messages so that
                // back-communication can happen.  Underneath us, the CLR
                // will pump the STA apartment for us, and we will allow 
                // the UI thread for a context to call
                // Invoke(Priority.Max, ...) without going through the
                // blocked queue.
                DispatcherOperationEvent wait = new(this, timeout);
                wait.WaitOne();
            }
        }

        if (_useAsyncSemantics)
            if (_status is DispatcherOperationStatus.Completed or
                DispatcherOperationStatus.Aborted)
                // We know the operation has completed, so it safe to ask
                // the task for the Awaiter, and the awaiter for the result.
                // We don't actually care about the result, but this gives the
                // Task the chance to throw any captured exceptions.
                Task.GetAwaiter().GetResult();

        return _status;
    }

    public bool Abort()
    {
        var removed = false;

        if (Dispatcher != null)
        {
            removed = Dispatcher.Abort(this);

            if (removed)
            {
                // Mark the task as canceled so that continuations will be invoked.
                _taskSource.SetCanceled();

                // Raise the aborted event.
                var aborted = _aborted;
                if (aborted != null) aborted(this, EventArgs.Empty);
            }
        }

        return removed;
    }

    public event EventHandler Aborted
    {
        add
        {
            lock (DispatcherLock)
            {
                _aborted = (EventHandler)Delegate.Combine(_aborted, value);
            }
        }

        remove
        {
            lock (DispatcherLock)
            {
                _aborted = (EventHandler)Delegate.Remove(_aborted, value);
            }
        }
    }

    public event EventHandler Completed
    {
        add
        {
            lock (DispatcherLock)
            {
                _completed = (EventHandler)Delegate.Combine(_completed, value);
            }
        }

        remove
        {
            lock (DispatcherLock)
            {
                _completed = (EventHandler)Delegate.Remove(_completed, value);
            }
        }
    }

    // Note: this is called by the Dispatcher to actually invoke the operation.
    // Invoke --> InvokeInSecurityContext --> InvokeImpl
    internal void Invoke()
    {
        // Mark this operation as executing.
        _status = DispatcherOperationStatus.Executing;

        // Invoke the operation under the execution context that was
        // current when the operation was created.
        if (_executionContext != null)
        {
            CulturePreservingExecutionContext.Run(_executionContext, _invokeInSecurityContext, this);

            // Release any resources held by the execution context.
            _executionContext.Dispose();
            _executionContext = null;
        }
        else
        {
            // _executionContext can be null if someone called
            // ExecutionContext.SupressFlow before calling BeginInvoke/Invoke.
            // In this case we'll just call the invokation directly.
            // SupressFlow is a privileged operation, so this is not a
            // security hole.
            _invokeInSecurityContext(this);
        }

        EventHandler handler; // either completed or aborted
        lock (DispatcherLock)
        {
            if (_exception is OperationCanceledException)
            {
                // A new way to abort/cancel an operation is to raise an
                // OperationCanceledException exception.  This only works
                // from the new APIs; the old APIs would flow the exception
                // up through the Dispatcher.UnhandledException handling.
                // 
                // Note that programmatically calling
                // DispatcherOperation.Abort sets the status and raises the
                // Aborted event itself.
                handler = _aborted;
                _status = DispatcherOperationStatus.Aborted;
            }
            else
            {
                // The operation either completed, or a new version threw an
                // exception and we caught it.  There is no seperate event
                // for this, so we raise the same Completed event for both.
                handler = _completed;
                _status = DispatcherOperationStatus.Completed;
            }
        }

        if (handler != null) handler(this, EventArgs.Empty);
    }

    // Note: this is called by the Dispatcher to actually invoke the completions for the operation.
    internal void InvokeCompletions()
    {
        switch (_status)
        {
            case DispatcherOperationStatus.Aborted:
                _taskSource.SetCanceled();
                break;

            case DispatcherOperationStatus.Completed:
                if (_exception != null)
                    _taskSource.SetException(_exception);
                else
                    _taskSource.SetResult(_result);
                break;

            default:
                Invariant.Assert(false, "Operation should be either Aborted or Completed!");
                break;
        }
    }


    // Invoke --> InvokeInSecurityContext --> InvokeImpl
    private static void InvokeInSecurityContext(object state)
    {
        var operation = (DispatcherOperation)state;
        operation.InvokeImpl();
    }

    // Invoke --> InvokeInSecurityContext --> InvokeImpl
    private void InvokeImpl()
    {
        var oldSynchronizationContext = SynchronizationContext.Current;

        try
        {
            // We are executing under the "foreign" execution context, but the
            // SynchronizationContext must be for the correct dispatcher and
            // priority.
            DispatcherSynchronizationContext newSynchronizationContext;
            if (BaseCompatibilityPreferences.GetReuseDispatcherSynchronizationContextInstance())
            {
                newSynchronizationContext = Dispatcher._defaultDispatcherSynchronizationContext;
            }
            else
            {
                if (BaseCompatibilityPreferences.GetFlowDispatcherSynchronizationContextPriority())
                    newSynchronizationContext = new DispatcherSynchronizationContext(Dispatcher, _priority);
                else
                    newSynchronizationContext =
                        new DispatcherSynchronizationContext(Dispatcher, DispatcherPriority.Normal);
            }

            SynchronizationContext.SetSynchronizationContext(newSynchronizationContext);


            // Win32 considers timers to be low priority.  Avalon does not, since different timers
            // are associated with different priorities.  So we promote the timers before we
            // invoke any work items.
            Dispatcher.PromoteTimers(Environment.TickCount);

            if (_useAsyncSemantics)
                try
                {
                    _result = InvokeDelegateCore();
                }
                catch (Exception e)
                {
                    // Remember this for the later call to InvokeCompletions.
                    _exception = e;
                }
            else
                // Invoke the delegate and route exceptions through the dispatcher events.
                _result = Dispatcher.WrappedInvoke(_method, _args, _numArgs, null);
            // Note: we do not catch exceptions, they flow out the the Dispatcher.UnhandledException handling.
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(oldSynchronizationContext);
        }
    }

    protected virtual object InvokeDelegateCore()
    {
        var action = (Action)_method;
        action();
        return null;
    }

    private class DispatcherOperationFrame : DispatcherFrame
    {
        private readonly DispatcherOperation _operation;

        private readonly Timer _waitTimer;

        // Note: we pass "exitWhenRequested=false" to the base
        // DispatcherFrame construsctor because we do not want to exit
        // this frame if the dispatcher is shutting down. This is
        // because we may need to invoke operations during the shutdown process.
        public DispatcherOperationFrame(DispatcherOperation op, TimeSpan timeout) : base(false)
        {
            _operation = op;

            // We will exit this frame once the operation is completed or aborted.
            _operation.Aborted += OnCompletedOrAborted;
            _operation.Completed += OnCompletedOrAborted;

            // We will exit the frame if the operation is not completed within
            // the requested timeout.
            if (timeout.TotalMilliseconds > 0)
                _waitTimer = new Timer(OnTimeout,
                    null,
                    timeout,
                    TimeSpan.FromMilliseconds(-1));

            // Some other thread could have aborted the operation while we were
            // setting up the handlers.  We check the state again and mark the
            // frame as "should not continue" if this happened.
            if (_operation._status != DispatcherOperationStatus.Pending) Exit();
        }

        private void OnCompletedOrAborted(object sender, EventArgs e)
        {
            Exit();
        }

        private void OnTimeout(object arg)
        {
            Exit();
        }

        private void Exit()
        {
            Continue = false;

            _waitTimer?.Dispose();

            _operation.Aborted -= OnCompletedOrAborted;
            _operation.Completed -= OnCompletedOrAborted;
        }
    }

    private class DispatcherOperationEvent
    {
        private readonly ManualResetEvent _event;

        private readonly DispatcherOperation _operation;
        private readonly TimeSpan _timeout;
        private bool _eventClosed;

        public DispatcherOperationEvent(DispatcherOperation op, TimeSpan timeout)
        {
            _operation = op;
            _timeout = timeout;
            _event = new ManualResetEvent(false);
            _eventClosed = false;

            lock (DispatcherLock)
            {
                // We will set our event once the operation is completed or aborted.
                _operation.Aborted += OnCompletedOrAborted;
                _operation.Completed += OnCompletedOrAborted;

                // Since some other thread is dispatching this operation, it could
                // have been dispatched while we were setting up the handlers.
                // We check the state again and set the event ourselves if this
                // happened.
                if (_operation._status is not DispatcherOperationStatus.Pending
                    and not DispatcherOperationStatus.Executing) _event.Set();
            }
        }

        private object DispatcherLock => _operation.DispatcherLock;

        private void OnCompletedOrAborted(object sender, EventArgs e)
        {
            lock (DispatcherLock)
            {
                if (!_eventClosed) _event.Set();
            }
        }

        public void WaitOne()
        {
            _event.WaitOne(_timeout, false);

            lock (DispatcherLock)
            {
                if (!_eventClosed)
                {
                    // Cleanup the events.
                    _operation.Aborted -= OnCompletedOrAborted;
                    _operation.Completed -= OnCompletedOrAborted;

                    // Close the event immediately instead of waiting for a GC
                    // because the Dispatcher is a a high-activity component and
                    // we could run out of events.
                    _event.Close();

                    _eventClosed = true;
                }
            }
        }
    }
}

public class DispatcherOperation<TResult> : DispatcherOperation
{
    internal DispatcherOperation(
        Dispatcher dispatcher,
        DispatcherPriority priority,
        Func<TResult> func) : base(
        dispatcher,
        func,
        priority,
        null,
        0,
        new DispatcherOperationTaskSource<TResult>(),
        true)
    {
    }

    public new Task<TResult> Task =>
        // Just upcast the base Task to what it really is.
        (Task<TResult>)((DispatcherOperation)this).Task;

    public new TResult Result => (TResult)((DispatcherOperation)this).Result;

    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public new TaskAwaiter<TResult> GetAwaiter()
    {
        return Task.GetAwaiter();
    }

    protected override object InvokeDelegateCore()
    {
        var func = (Func<TResult>)_method;
        return func();
    }
}

public delegate object DispatcherOperationCallback(object arg);