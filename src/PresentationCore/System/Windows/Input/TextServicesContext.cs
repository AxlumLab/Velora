// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Manages Text Services Framework state.
//
//

using System.Threading;
using MS.Win32;
using System.Windows.Threading;
using MS.Internal;

namespace System.Windows.Input;

internal class TextServicesContext
{
    // TSF ClientId from Activate call.
    private int _clientId;


    // Cached Dispatcher default text store.
    // We must cache the DefaultTextStore because we sometimes need it from
    // a worker thread if the AppDomain is torn down before the Dispatcher
    // is shutdown.
    private DefaultTextStore _defaultTextStore;

    // The empty dim for this thread. Created on demand.
    private UnsafeNativeMethods.ITfDocumentMgr _dimEmpty;

    // This is true if thread manager is activated.
    private bool _istimactivated;

    // The root TSF object, created on demand.
    private UnsafeNativeMethods.ITfThreadMgr _threadManager;


    private TextServicesContext()
    {
        Debug.Assert(Thread.CurrentThread.GetApartmentState() == ApartmentState.STA,
            "SetDispatcherThreaad on MTA thread");

        // We will clean up Cicero's resource when Dispatcher is terminated or
        // when AppDomain is unloaded.
        TextServicesContextShutDownListener listener = new(this,
            ShutDownEvents.DispatcherShutdown | ShutDownEvents.DomainUnload);
    }


    // Get TextServicesContext that is linked to the current Dispatcher.
    // return NULL if the default text store is not registered yet.
    internal static TextServicesContext DispatcherCurrent
    {
        get
        {
            // Create TextServicesContext on demand.
            if (InputMethod.Current.TextServicesContext == null)
                InputMethod.Current.TextServicesContext = new TextServicesContext();

            return InputMethod.Current.TextServicesContext;
        }
    }

    internal UnsafeNativeMethods.ITfThreadMgr ThreadManager => _threadManager ??= TextServicesLoader.Load();


    // Create an empty dim on demand.
    private UnsafeNativeMethods.ITfDocumentMgr EmptyDocumentManager
    {
        get
        {
            if (_dimEmpty == null)
            {
                UnsafeNativeMethods.ITfThreadMgr threadManager = ThreadManager;
                if (threadManager == null) return null;

                //creating temp variable to retrieve from call and store in security critical data

                // Create a TSF document.
                threadManager.CreateDocumentMgr(out UnsafeNativeMethods.ITfDocumentMgr dimEmptyTemp);
                _dimEmpty = dimEmptyTemp;
            }

            return _dimEmpty;
        }
    }


    internal void Uninitialize(bool appDomainShutdown)
    {
        // Unregister DefaultTextStore.
        if (_defaultTextStore != null)
        {
            StopTransitoryExtension();
            _defaultTextStore.DocumentManager?.Pop(UnsafeNativeMethods.PopFlags.TF_POPF_ALL);
#if !WPF_XPLAT
                Marshal.ReleaseComObject(_defaultTextStore.DocumentManager);
#endif
            _defaultTextStore.DocumentManager = null;

            // We can't use tls during AppDomainShutdown -- we're called on
            // a worker thread.  But we don't need to cleanup in that case
            // either.
            if (!appDomainShutdown) InputMethod.Current.DefaultTextStore = null;

            _defaultTextStore = null;
        }

        // Free up any remaining textstores.
        if (_istimactivated)
        {
            // Shut down the thread manager when the last TextStore goes away.
            // On XP, if we're called on a worker thread (during AppDomain shutdown)
            // we can't call call any methods on _threadManager.  The problem is
            // that there's no proxy registered for ITfThreadMgr on OS versions
            // previous to Vista.  Not calling Deactivate will leak the IMEs, but
            // in practice (1) they're singletons, so it's not unbounded; and (2)
            // most applications will share the thread with other AppDomains that
            // have a UI, in which case the IME won't be released until the process
            // shuts down in any case.  In theory we could also work around this
            // problem by creating our own XP proxy/stub implementation, which would
            // be added to WPF setup....
            if (!appDomainShutdown || Environment.OSVersion.Version.Major >= 6) _threadManager.Deactivate();
            _istimactivated = false;
        }

        // Release the empty dim.
        if (_dimEmpty is not null)
        {
#if !WPF_XPLAT
            Marshal.ReleaseComObject(_dimEmpty);
#endif
            _dimEmpty = null;
        }

        // Release the ThreadManager.
        // We don't do this in UnregisterTextStore because someone may have
        // called get_ThreadManager after the last TextStore was unregistered.
        if (_threadManager is not null)
        {
#if !WPF_XPLAT
            Marshal.ReleaseComObject(_threadManager);
#endif
            _threadManager = null;
        }
    }

    internal bool Keystroke(int wParam, int lParam, KeyOp op)
    {
        bool fConsume;
        UnsafeNativeMethods.ITfKeystrokeMgr keystrokeMgr;

        // We delay load cicero until someone creates an ITextStore.
        // Or this thread may not have a ThreadMgr.
        if (_threadManager is null) return false;

        keystrokeMgr = _threadManager as UnsafeNativeMethods.ITfKeystrokeMgr;

        switch (op)
        {
            case KeyOp.TestUp:
                keystrokeMgr.TestKeyUp(wParam, lParam, out fConsume);
                break;
            case KeyOp.TestDown:
                keystrokeMgr.TestKeyDown(wParam, lParam, out fConsume);
                break;
            case KeyOp.Up:
                keystrokeMgr.KeyUp(wParam, lParam, out fConsume);
                break;
            case KeyOp.Down:
                keystrokeMgr.KeyDown(wParam, lParam, out fConsume);
                break;
            default:
                fConsume = false;
                break;
        }

        return fConsume;
    }

    // Called by framework's TextStore class.  This method registers a
    // document with TSF.  The TextServicesContext must maintain this list
    // to ensure all native resources are released after gc or uninitialization.
    internal void RegisterTextStore(DefaultTextStore defaultTextStore)
    {
        // We must cache the DefaultTextStore because we'll need it from
        // a worker thread if the AppDomain is torn down before the Dispatcher
        // is shutdown.
        _defaultTextStore = defaultTextStore;

        UnsafeNativeMethods.ITfThreadMgr threadManager = ThreadManager;

        if (threadManager != null)
        {
            int editCookie = UnsafeNativeMethods.TF_INVALID_COOKIE;

            // Activate TSF on this thread if this is the first TextStore.
            if (!_istimactivated)
            {
                //temp variable created to retrieve the value
                // which is then stored in the critical data.
                threadManager.Activate(out int clientIdTemp);
                _clientId = clientIdTemp;
                _istimactivated = true;
            }

            // Create a TSF document.
            threadManager.CreateDocumentMgr(out UnsafeNativeMethods.ITfDocumentMgr doc);
            doc.CreateContext(_clientId, 0, _defaultTextStore, out UnsafeNativeMethods.ITfContext context,
                out editCookie);
            doc.Push(context);

#if !WPF_XPLAT
            // Release any native resources we're done with.
            Marshal.ReleaseComObject(context);
#endif

            // Same DocumentManager and EditCookie in _defaultTextStore.
            _defaultTextStore.DocumentManager = doc;
            _defaultTextStore.EditCookie = editCookie;

            // Start the transitory extenstion so we can have Level 1 composition window from Cicero.
            StartTransitoryExtension();
        }
    }


    // Cal ITfThreadMgr.SetFocus() with the dim for the default text store
    internal void SetFocusOnDefaultTextStore()
    {
        SetFocusOnDim(DefaultTextStore.Current.DocumentManager);
    }

    // Cal ITfThreadMgr.SetFocus() with the empty dim.
    internal void SetFocusOnEmptyDim()
    {
        SetFocusOnDim(EmptyDocumentManager);
    }


    // Cal ITfThreadMgr.SetFocus() with dim
    private void SetFocusOnDim(UnsafeNativeMethods.ITfDocumentMgr dim)
    {
        UnsafeNativeMethods.ITfThreadMgr threadmgr = ThreadManager;

        threadmgr?.SetFocus(dim);
    }

    // Start the transitory extestion for Cicero Level1/Level2 composition window support.
    private void StartTransitoryExtension()
    {
        Guid guid;
        object var;
        UnsafeNativeMethods.ITfCompartmentMgr compmgr;
        UnsafeNativeMethods.ITfSource source;

        // Start TransitryExtension
        compmgr = _defaultTextStore.DocumentManager as UnsafeNativeMethods.ITfCompartmentMgr;

        // Set GUID_COMPARTMENT_TRANSITORYEXTENSION
        guid = UnsafeNativeMethods.GUID_COMPARTMENT_TRANSITORYEXTENSION;
        compmgr.GetCompartment(ref guid, out UnsafeNativeMethods.ITfCompartment comp);
        var = 1;
        comp.SetValue(0, ref var);

        // Advise TransitoryExtension Sink and store the cookie.
        guid = UnsafeNativeMethods.IID_ITfTransitoryExtensionSink;
        source = _defaultTextStore.DocumentManager as UnsafeNativeMethods.ITfSource;
        if (source != null)
        {
            // DocumentManager only supports ITfSource on Longhorn, XP does not support it
            source.AdviseSink(ref guid, _defaultTextStore, out int transitoryExtensionSinkCookie);
            _defaultTextStore.TransitoryExtensionSinkCookie = transitoryExtensionSinkCookie;
        }

#if !WPF_XPLAT
        Marshal.ReleaseComObject(comp);
#endif
    }

    // Stop TransitoryExtesion
    private void StopTransitoryExtension()
    {
        // Unadvice the transitory extension sink.
        if (_defaultTextStore.TransitoryExtensionSinkCookie != UnsafeNativeMethods.TF_INVALID_COOKIE)
        {
            UnsafeNativeMethods.ITfSource source;
            source = _defaultTextStore.DocumentManager as UnsafeNativeMethods.ITfSource;
            // DocumentManager only supports ITfSource on Longhorn, XP does not support it
            source?.UnadviseSink(_defaultTextStore.TransitoryExtensionSinkCookie);
            _defaultTextStore.TransitoryExtensionSinkCookie = UnsafeNativeMethods.TF_INVALID_COOKIE;
        }

        // Reset GUID_COMPARTMENT_TRANSITORYEXTENSION
        UnsafeNativeMethods.ITfCompartmentMgr compmgr;
        compmgr = _defaultTextStore.DocumentManager as UnsafeNativeMethods.ITfCompartmentMgr;

        if (compmgr != null)
        {
            Guid guid;
            object var;
            guid = UnsafeNativeMethods.GUID_COMPARTMENT_TRANSITORYEXTENSION;
            compmgr.GetCompartment(ref guid, out UnsafeNativeMethods.ITfCompartment comp);

            if (comp != null)
            {
                var = 0;
                comp.SetValue(0, ref var);
#if !WPF_XPLAT
                Marshal.ReleaseComObject(comp);
#endif
            }
        }
    }


    internal enum KeyOp
    {
        TestUp,

        TestDown,

        Up,

        Down
    }


    private sealed class TextServicesContextShutDownListener : ShutDownListener
    {
        public TextServicesContextShutDownListener(TextServicesContext target, ShutDownEvents events) : base(target,
            events)
        {
        }

        internal override void OnShutDown(object target, object sender, EventArgs e)
        {
            var textServicesContext = (TextServicesContext)target;
            textServicesContext.Uninitialize(sender is not Dispatcher);
        }
    }
}