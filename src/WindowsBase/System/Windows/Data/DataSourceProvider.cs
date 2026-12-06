// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: common base class and contract for data source provider objects
//
// Specs:       http://avalon/connecteddata/Specs/Avalon%20DataProviders.mht

using System.ComponentModel;
using System.Windows.Threading;
using MS.Internal;
// Dispatcher*

// Invariant

namespace System.Windows.Data;

public abstract class DataSourceProvider : INotifyPropertyChanged, ISupportInitialize
{
    private static readonly DispatcherOperationCallback UpdateWithNewResultCallback = UpdateWithNewResult;
    private int _deferLevel;
    private Dispatcher _dispatcher;
    private bool _initialLoadCalled;


    private bool _isInitialLoadEnabled = true;

    protected DataSourceProvider()
    {
        _dispatcher = Dispatcher.CurrentDispatcher;
    }

    [DefaultValue(true)]
    public bool IsInitialLoadEnabled
    {
        get => _isInitialLoadEnabled;
        set
        {
            _isInitialLoadEnabled = value;
            OnPropertyChanged(new PropertyChangedEventArgs(nameof(IsInitialLoadEnabled)));
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object Data { get; private set; }

    public Exception Error { get; private set; }


    protected bool IsRefreshDeferred =>
        _deferLevel > 0
        || (!IsInitialLoadEnabled && !_initialLoadCalled);

    protected Dispatcher Dispatcher
    {
        get => _dispatcher;
        set
        {
            if (_dispatcher != value) _dispatcher = value;
        }
    }


    event PropertyChangedEventHandler INotifyPropertyChanged.PropertyChanged
    {
        add => PropertyChanged += value;
        remove => PropertyChanged -= value;
    }


    void ISupportInitialize.BeginInit()
    {
        BeginInit();
    }

    void ISupportInitialize.EndInit()
    {
        EndInit();
    }

    public void InitialLoad()
    {
        // ignore call if IsInitialLoadEnabled == false or already started initialization
        if (!IsInitialLoadEnabled || _initialLoadCalled)
            return;

        _initialLoadCalled = true;
        BeginQuery();
    }

    public void Refresh()
    {
        _initialLoadCalled = true;
        BeginQuery();
    }

    public event EventHandler DataChanged;


    public virtual IDisposable DeferRefresh()
    {
        ++_deferLevel;
        return new DeferHelper(this);
    }


    protected virtual void BeginQuery()
    {
    }

    protected void OnQueryFinished(object newData)
    {
        OnQueryFinished(newData, null, null, null);
    }

    protected virtual void OnQueryFinished(object newData, Exception error,
        DispatcherOperationCallback completionWork, object callbackArguments)
    {
        Invariant.Assert(Dispatcher != null);
        // check if we're already on the dispatcher thread
        if (Dispatcher.CheckAccess())
            // already on UI thread
            UpdateWithNewResult(error, newData, completionWork, callbackArguments);
        else
            // marshal the result back to the main thread
            Dispatcher.BeginInvoke(
                DispatcherPriority.Normal, UpdateWithNewResultCallback,
                new[] { this, error, newData, completionWork, callbackArguments });
    }

    protected virtual event PropertyChangedEventHandler PropertyChanged;

    protected virtual void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        if (PropertyChanged != null) PropertyChanged(this, e);
    }

    protected virtual void BeginInit()
    {
        ++_deferLevel;
    }

    protected virtual void EndInit()
    {
        EndDefer();
    }


    private void EndDefer()
    {
        --_deferLevel;

        if (_deferLevel == 0) Refresh();
    }

    private static object UpdateWithNewResult(object arg)
    {
        var args = (object[])arg;
        Invariant.Assert(args.Length == 5);
        var provider = (DataSourceProvider)args[0];
        var error = (Exception)args[1];
        var newData = args[2];
        var completionWork
            = (DispatcherOperationCallback)args[3];
        var callbackArgs = args[4];

        provider.UpdateWithNewResult(error, newData, completionWork, callbackArgs);
        return null;
    }

    private void UpdateWithNewResult(Exception error, object newData, DispatcherOperationCallback completionWork,
        object callbackArgs)
    {
        var errorChanged = Error != error;
        Error = error;
        if (error != null)
        {
            newData = null;
            _initialLoadCalled = false; // allow again InitialLoad after an error
        }

        Data = newData;

        if (completionWork != null)
            completionWork(callbackArgs);

        // notify any listeners
        OnPropertyChanged(new PropertyChangedEventArgs(nameof(Data)));
        if (DataChanged != null) DataChanged(this, EventArgs.Empty);
        if (errorChanged)
            OnPropertyChanged(new PropertyChangedEventArgs(nameof(Error)));
    }


    private class DeferHelper : IDisposable
    {
        private DataSourceProvider _provider;

        public DeferHelper(DataSourceProvider provider)
        {
            _provider = provider;
        }

        public void Dispose()
        {
            GC.SuppressFinalize(this);
            _provider?.EndDefer();
            _provider = null;
        }
    }
}