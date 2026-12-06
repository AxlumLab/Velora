// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Defines a request to the async data system.
//
// Specs:       Asynchronous Data Model.mht
//

namespace MS.Internal.Data;

internal delegate object AsyncRequestCallback(AsyncDataRequest request);

internal enum AsyncRequestStatus
{
    Waiting,
    Working,
    Completed,
    Cancelled,
    Failed
}

internal class AsyncDataRequest
{
    private readonly object SyncRoot = new(); // for synchronization
    private readonly AsyncRequestCallback _completedCallback;
    private readonly AsyncRequestCallback _workCallback;
    private object _bindingState;


    internal AsyncDataRequest(object bindingState,
        AsyncRequestCallback workCallback,
        AsyncRequestCallback completedCallback,
        params object[] args
    )
    {
        _bindingState = bindingState;
        _workCallback = workCallback;
        _completedCallback = completedCallback;
        Args = args;
    }


    /* unused by default scheduler.  Restore for custom schedulers.
    public object BindingState { get { return _bindingState; } }
    */

    public object Result { get; private set; }

    public AsyncRequestStatus Status { get; private set; }

    public Exception Exception { get; private set; }


    internal object[] Args { get; }


    public object DoWork()
    {
        if (DoBeginWork() && _workCallback != null)
            return _workCallback(this);
        return null;
    }


    public bool DoBeginWork()
    {
        return ChangeStatus(AsyncRequestStatus.Working);
    }


    public void Complete(object result)
    {
        if (ChangeStatus(AsyncRequestStatus.Completed))
        {
            Result = result;
            if (_completedCallback != null)
                _completedCallback(this);
        }
    }


    public void Cancel()
    {
        ChangeStatus(AsyncRequestStatus.Cancelled);
    }


    public void Fail(Exception exception)
    {
        if (ChangeStatus(AsyncRequestStatus.Failed))
        {
            Exception = exception;
            if (_completedCallback != null)
                _completedCallback(this);
        }
    }


    // Change the status to the new status.  Return true if this is allowed.
    // Do it all atomically.
    private bool ChangeStatus(AsyncRequestStatus newStatus)
    {
        var allowChange = false;

        lock (SyncRoot)
        {
            switch (newStatus)
            {
                case AsyncRequestStatus.Working:
                    allowChange = Status == AsyncRequestStatus.Waiting;
                    break;
                case AsyncRequestStatus.Completed:
                    allowChange = Status == AsyncRequestStatus.Working;
                    break;
                case AsyncRequestStatus.Cancelled:
                    allowChange = Status is AsyncRequestStatus.Waiting or
                        AsyncRequestStatus.Working;
                    break;
                case AsyncRequestStatus.Failed:
                    allowChange = Status == AsyncRequestStatus.Working;
                    break;
            }

            if (allowChange)
                Status = newStatus;
        }

        return allowChange;
    }
}

internal class AsyncGetValueRequest : AsyncDataRequest
{
    /* unused by default scheduler.  Restore for custom schedulers.
    public string PropertyName { get { return _propertyName; } }
    */


    private string _propertyName;

    internal AsyncGetValueRequest(object item,
        string propertyName,
        object bindingState,
        AsyncRequestCallback workCallback,
        AsyncRequestCallback completedCallback,
        params object[] args
    )
        : base(bindingState, workCallback, completedCallback, args)
    {
        SourceItem = item;
        _propertyName = propertyName;
    }


    public object SourceItem { get; }
}

internal class AsyncSetValueRequest : AsyncDataRequest
{
    private string _propertyName;

    internal AsyncSetValueRequest(object item,
        string propertyName,
        object value,
        object bindingState,
        AsyncRequestCallback workCallback,
        AsyncRequestCallback completedCallback,
        params object[] args
    )
        : base(bindingState, workCallback, completedCallback, args)
    {
        TargetItem = item;
        _propertyName = propertyName;
        Value = value;
    }


    public object TargetItem { get; }

    /* unused by default scheduler.  Restore for custom schedulers.
    public string PropertyName { get { return _propertyName; } }
    */

    public object Value { get; }
}