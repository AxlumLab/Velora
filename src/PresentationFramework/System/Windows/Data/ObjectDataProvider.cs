// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Implementation of ObjectDataProvider object.
//
// Specs:       Avalon DataProviders.mht
//

using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using MS.Internal;
using MS.Internal.Data;

// ParameterCollection

// Design notes:
//
// ObjectDataProvider uses Activator.CreateInstance() to instantiate a new
// ObjectInstance and Type.InvokeMember() to call a member on the object.
//
// Another way to write this class is through using ConstructorInfo and
// MethodInfo, it would allow some nice things like caching the MemberInfo
// and changing it only when the MethodParameters was changed in a
// significant way.
// However, it was discovered that Type.GetConstructorInfo() and
// Type.GetMethodInfo() need to know all the types of the parameters for
// member matching.  This means that any null parameter may foil the match.
//
// By using Activator.CreateInstance() and Type.InvokeMember(), we get to
// take advantage of more of the "magic" that finds the best matched
// constructor/method with the given parameters.
//
// Security info:
//
// ObjectDataProvider will fail (as it should) when it does not have
// permissions to perform reflection on the given Type or Member.

namespace System.Windows.Data;

[Localizability(LocalizationCategory.NeverLocalize)] // Not localizable
public class ObjectDataProvider : DataSourceProvider
{
    private const string s_instance = "ObjectInstance";
    private const string s_type = "ObjectType";
    private const string s_method = "MethodName";
    private const string s_async = "IsAsynchronous";

    private const BindingFlags s_invokeMethodFlags =
        BindingFlags.Public |
        BindingFlags.Instance |
        BindingFlags.Static |
        BindingFlags.InvokeMethod |
        BindingFlags.FlattenHierarchy |
        BindingFlags.OptionalParamBinding;

    private readonly ParameterCollection _constructorParameters;
    private readonly ParameterCollection _methodParameters;

    private readonly EventHandler _sourceDataChangedHandler;
    private DataSourceProvider _instanceProvider;
    private bool _isAsynchronous;
    private string _methodName;

    private SourceMode _mode = SourceMode.NoSource;
    private bool _needNewInstance = true; // set to true when ObjectType or ConstructorParameters change
    private object _objectInstance;


    private Type _objectType;


    public ObjectDataProvider()
    {
        _constructorParameters = new ParameterCollection(OnParametersChanged);
        _methodParameters = new ParameterCollection(OnParametersChanged);

        _sourceDataChangedHandler = OnSourceDataChanged;
    }


    public Type ObjectType
    {
        get => _objectType;
        set
        {
            // User is only allowed to set one of ObjectType or ObjectInstance.
            // To change "mode", the user must null the other property first.
            if (_mode == SourceMode.FromInstance)
                throw new InvalidOperationException(SR.ObjectDataProviderCanHaveOnlyOneSource);
            _mode = value == null ? SourceMode.NoSource : SourceMode.FromType;

            _constructorParameters.SetReadOnly(false);

            if (_needNewInstance = SetObjectType(value)) // raises property changed event
                // Note: ObjectInstance and Data are not updated until Refresh() happens!
                if (!IsRefreshDeferred)
                    Refresh();
        }
    }

    public object ObjectInstance
    {
        get => _instanceProvider ?? _objectInstance;
        set
        {
            // User is only allowed to set one of ObjectType or ObjectInstance.
            // To change mode, the user must null the property first.
            if (_mode == SourceMode.FromType)
                throw new InvalidOperationException(SR.ObjectDataProviderCanHaveOnlyOneSource);
            _mode = value == null ? SourceMode.NoSource : SourceMode.FromInstance;

            if (ObjectInstance == value) // instance or provider has not changed, do nothing
            {
                // debug-only sanity check, since GetType() isn't that cheap;
                // using _objectInstance because we're not trying to check the type of the provider!
                Debug.Assert(_objectInstance == null ? _objectType == null : _objectType == _objectInstance.GetType());
                return;
            }

            if (value != null)
            {
                _constructorParameters.SetReadOnly(true);
                _constructorParameters.ClearInternal();
            }
            else
            {
                _constructorParameters.SetReadOnly(false);
            }

            value = TryInstanceProvider(value); // returns the real instance

            // this also updates ObjectType if necessary:
            if (SetObjectInstance(value)) // raises property changed event
                // Note: Data is not updated until Refresh() happens!
                if (!IsRefreshDeferred)
                    Refresh();
        }
    }

    [DefaultValue(null)]
    public string MethodName
    {
        get => _methodName;
        set
        {
            _methodName = value;
            OnPropertyChanged(s_method);

            if (!IsRefreshDeferred)
                Refresh();
        }
    }

    public IList ConstructorParameters => _constructorParameters;

    public IList MethodParameters => _methodParameters;

    [DefaultValue(false)]
    public bool IsAsynchronous
    {
        get => _isAsynchronous;
        set
        {
            _isAsynchronous = value;
            OnPropertyChanged(s_async);
        }
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeObjectType()
    {
        return _mode == SourceMode.FromType && ObjectType != null;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeObjectInstance()
    {
        return _mode == SourceMode.FromInstance && ObjectInstance != null;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeConstructorParameters()
    {
        return _mode == SourceMode.FromType && _constructorParameters.Count > 0;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeMethodParameters()
    {
        return _methodParameters.Count > 0;
    }


    protected override void BeginQuery()
    {
        if (TraceData.IsExtendedTraceEnabled(this, TraceDataLevel.ProviderQuery))
            TraceData.TraceAndNotify(TraceEventType.Warning,
                TraceData.BeginQuery(
                    TraceData.Identify(this),
                    IsAsynchronous ? "asynchronous" : "synchronous"));

        if (IsAsynchronous)
            ThreadPool.QueueUserWorkItem(QueryWorker, null);
        else
            QueryWorker(null);
    }


    // if the passed in value was a DataSourceProvider,
    // start listening to the (new) provider, and returns the instance value;
    // else just return the value.
    private object TryInstanceProvider(object value)
    {
        // stop listening to old provider
        _instanceProvider?.DataChanged -= _sourceDataChangedHandler;

        _instanceProvider = value as DataSourceProvider;

        if (_instanceProvider != null)
        {
            // start listening to new provider
            _instanceProvider.DataChanged += _sourceDataChangedHandler;
            value = _instanceProvider.Data;
        }

        return value;
    }

    // called from ObjectInstance setter or from source provider data change event handler;
    // raises property changed event;
    // return true iff ObjectInstance is changed
    private bool SetObjectInstance(object value)
    {
        // In FromType mode, _objectInstance is set in CreateObjectInstance()
        Debug.Assert(_mode != SourceMode.FromType);

        if (_objectInstance == value)
            return false;

        _objectInstance = value;

        // set the objectType by looking at the new value
        SetObjectType(value?.GetType());

        // raise this change event AFTER both oType and oInstance are updated
        OnPropertyChanged(s_instance);

        return true;
    }

    // raises property changed event;
    // return true iff ObjectType is changed
    private bool SetObjectType(Type newType)
    {
        if (_objectType != newType)
        {
            _objectType = newType;
            OnPropertyChanged(s_type);
            return true;
        }

        return false;
    }

    private void QueryWorker(object obj)
    {
        object data = null;
        Exception e = null; // exception to pass back to main thread

        if (_mode == SourceMode.NoSource || _objectType == null)
        {
            if (TraceData.IsEnabled)
                TraceData.TraceAndNotify(TraceEventType.Error, TraceData.ObjectDataProviderHasNoSource);
            e = new InvalidOperationException(SR.ObjectDataProviderHasNoSource);
        }
        else
        {
            Exception exInstantiation = null;
            if (_needNewInstance && _mode == SourceMode.FromType)
            {
                // check if there are public constructors before trying to instantiate;
                // this isn't cheap (and is redundant), but it should be better than throwing an exception.
                var ciAry = _objectType.GetConstructors();
                if (ciAry.Length != 0) _objectInstance = CreateObjectInstance(out exInstantiation);
                // don't try to instantiate again until type/parameters change
                _needNewInstance = false;
            }

            // keep going even if there's no ObjectInstance; method might be static.

            if (string.IsNullOrEmpty(MethodName))
            {
                data = _objectInstance;
            }
            else
            {
                data = InvokeMethodOnInstance(out e);

                if (e != null && exInstantiation != null)
                    // if InvokeMethod failed, we prefer to surface the instantiation error, if any.
                    // (although this can be confusing if the user wanted to call a static method)
                    e = exInstantiation;
            }
        }

        if (TraceData.IsExtendedTraceEnabled(this, TraceDataLevel.ProviderQuery))
            TraceData.TraceAndNotify(TraceEventType.Warning,
                TraceData.QueryFinished(
                    TraceData.Identify(this),
                    Dispatcher.CheckAccess() ? "synchronous" : "asynchronous",
                    TraceData.Identify(data),
                    TraceData.IdentifyException(e)));
        OnQueryFinished(data, e, null, null);
    }

    private object CreateObjectInstance(out Exception e)
    {
        object instance = null;
        string error = null; // string that describes known error
        e = null;

        Debug.Assert(_objectType != null);

        try
        {
            var parameters = new object[_constructorParameters.Count];
            _constructorParameters.CopyTo(parameters, 0);
            instance = Activator.CreateInstance(_objectType, 0, null, parameters,
                CultureInfo.InvariantCulture);
            OnPropertyChanged(s_instance);
        }
        catch (ArgumentException ae)
        {
            // this may fire when trying to create Context Affinity objects
            error = "Cannot create Context Affinity object.";
            e = ae;
        }
        catch (COMException ce)
        {
            // this may fire due to marshalling issues
            error = "Marshaling issue detected.";
            e = ce;
        }
        catch (MissingMethodException mme)
        {
            // this may be due to setting parameters to a non parameter
            // only class contructor
            error = "Wrong parameters for constructor.";
            e = mme;
        }
        // Catch all exceptions.  When there is no app code on the stack,
        // the exception isn't actionable by the app.
        // Yet we don't want to crash the app.
        catch (Exception ex)
        {
            if (CriticalExceptions.IsCriticalApplicationException(ex))
                throw;
            error = null; // indicate unknown error
            e = ex;
        }
        catch // non CLS compliant exception
        {
            error = null; // indicate unknown error
            e = new InvalidOperationException(SR.Format(SR.ObjectDataProviderNonCLSException, _objectType.Name));
        }

        if (e != null || error != null)
        {
            // report known errors through TraceData (instead of throwing exceptions)
            if (TraceData.IsEnabled)
                TraceData.TraceAndNotify(TraceEventType.Error, TraceData.ObjDPCreateFailed, null,
                    [_objectType.Name, error, e],
                    [e]);

            // in async mode we pass all exceptions to main thread;
            // in sync mode we don't handle unknown exceptions.
            if (!IsAsynchronous && error == null)
                throw e;
        }

        return instance;
    }

    private object InvokeMethodOnInstance(out Exception e)
    {
        object data = null;
        string error = null; // string that describes known error
        e = null;

        Debug.Assert(_objectType != null);

        var parameters = new object[_methodParameters.Count];
        _methodParameters.CopyTo(parameters, 0);

        try
        {
            data = _objectType.InvokeMember(MethodName,
                s_invokeMethodFlags, null, _objectInstance, parameters,
                CultureInfo.InvariantCulture);
        }
        catch (ArgumentException ae)
        {
            error = "Parameter array contains a string that is a null reference.";
            e = ae;
        }
        catch (MethodAccessException mae)
        {
            error = "The specified member is a class initializer.";
            e = mae;
        }
        catch (MissingMethodException mme)
        {
            error = "No method was found with matching parameter signature.";
            e = mme;
        }
        catch (TargetException te)
        {
            error = "The specified member cannot be invoked on target.";
            e = te;
        }
        catch (AmbiguousMatchException ame)
        {
            error = "More than one method matches the binding criteria.";
            e = ame;
        }
        // Catch all exceptions.  When there is no app code on the stack,
        // the exception isn't actionable by the app.
        // Yet we don't want to crash the app.
        catch (Exception ex)
        {
            if (CriticalExceptions.IsCriticalApplicationException(ex)) throw;
            error = null; // indicate unknown error
            e = ex;
        }
        catch //FXCop Fix: CatchNonClsCompliantExceptionsInGeneralHandlers
        {
            error = null; // indicate unknown error
            e = new InvalidOperationException(SR.Format(SR.ObjectDataProviderNonCLSExceptionInvoke, MethodName,
                _objectType.Name));
        }

        if (e != null || error != null)
        {
            // report known errors through TraceData (instead of throwing exceptions)
            if (TraceData.IsEnabled)
                TraceData.TraceAndNotify(TraceEventType.Error, TraceData.ObjDPInvokeFailed, null,
                    [MethodName, _objectType.Name, error, e],
                    [e]);

            // in async mode we pass all exceptions to main thread;
            // in sync mode we don't handle unknown exceptions.
            if (!IsAsynchronous && error == null)
                throw e;
        }

        return data;
    }

    // call-back function for the ParameterCollections
    private void OnParametersChanged(ParameterCollection sender)
    {
        // if the ConstructorParameters change, remember to instantiate a new object
        if (sender == _constructorParameters)
        {
            // sanity check: we shouldn't have ctor param changes in FromInstance mode
            Invariant.Assert(_mode != SourceMode.FromInstance);

            _needNewInstance = true;
        }

        // Note: ObjectInstance and Data are not updated until Refresh() happens!

        if (!IsRefreshDeferred)
            Refresh();
    }

    // handler for DataChanged event of the instance's DataSourceProvider
    private void OnSourceDataChanged(object sender, EventArgs args)
    {
        Invariant.Assert(sender == _instanceProvider);

        if (SetObjectInstance(_instanceProvider.Data))
            // Note: Data is not updated until Refresh() happens!
            if (!IsRefreshDeferred)
                Refresh();
    }

    private void OnPropertyChanged(string propertyName)
    {
        OnPropertyChanged(new PropertyChangedEventArgs(propertyName));
    }


    private enum SourceMode
    {
        NoSource, // can accept assignment to ObjectType or ObjectSource
        FromType, // can accept assignment only to ObjectType
        FromInstance // can accept assignment only to ObjectInstance
    }
}