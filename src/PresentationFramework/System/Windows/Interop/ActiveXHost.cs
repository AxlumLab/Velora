// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      An ActiveXHost is a System.Windows.FrameworkElement which can
//      host a windowed ActiveX control.  This class provides a technology
//      bridge between ActiveX controls and Avalon by wrapping ActiveX controls
//      and exposing them as fully featured avalon elements. It implements both the
//      container interfaces (via aggregation) required to host the ActiveXControl
//      and also derives from HwndHost to support hosting an HWND in the avalon tree.
//
//      Currently the activex hosting support is limited to windowed controls.
//
//      Inheritors of this class simply need to concentrate on defining and implementing the
//      properties/methods/events of the specific ActiveX control they are wrapping, the
//      default properties etc and the code to implement the activation etc. are
//      encapsulated in the class below.
//
//      The classid of the ActiveX control is specified in the constructor.
//

using System.Collections;
using System.Collections.Specialized;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Controls;
using System.Windows.Input;
using MS.Internal;
using MS.Internal.Controls;
using MS.Win32;

namespace System.Windows.Interop;

public class ActiveXHost : HwndHost
{
    internal static readonly DependencyProperty TabIndexProperty
        = Control.TabIndexProperty.AddOwner(typeof(ActiveXHost));


    private static readonly Hashtable invalidatorMap = new();


    private readonly Guid _clsid;

    private ActiveXContainer _axContainer;
    private BitVector32 _axHostState;

    private UnsafeNativeMethods.IOleInPlaceActiveObject _axOleInPlaceActiveObject;

    private UnsafeNativeMethods.IOleInPlaceObject _axOleInPlaceObject;

    // Pointers to the ActiveX object: Interface pointers are cached for perf.
    private UnsafeNativeMethods.IOleObject _axOleObject;

    private ActiveXSite _axSite;

    private HandleRef _axWindow;

    private Size _cachedSize = Size.Empty;


    static ActiveXHost()
    {
        // We use this map to lookup which invalidator method to call
        // when the Avalon parent's properties change.
        invalidatorMap[VisibilityProperty] = new PropertyInvalidator(OnVisibilityInvalidated);
        invalidatorMap[IsEnabledProperty] = new PropertyInvalidator(OnIsEnabledInvalidated);

        // register for access keys
        EventManager.RegisterClassHandler(typeof(ActiveXHost), AccessKeyManager.AccessKeyPressedEvent,
            new AccessKeyPressedEventHandler(OnAccessKeyPressed));

        Control.IsTabStopProperty.OverrideMetadata(typeof(ActiveXHost), new FrameworkPropertyMetadata(true));

        FocusableProperty.OverrideMetadata(typeof(ActiveXHost), new FrameworkPropertyMetadata(true));

        EventManager.RegisterClassHandler(typeof(ActiveXHost), Keyboard.GotKeyboardFocusEvent,
            new KeyboardFocusChangedEventHandler(OnGotFocus));
        EventManager.RegisterClassHandler(typeof(ActiveXHost), Keyboard.LostKeyboardFocusEvent,
            new KeyboardFocusChangedEventHandler(OnLostFocus));
        KeyboardNavigation.TabNavigationProperty.OverrideMetadata(typeof(ActiveXHost),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Once));
    }


    internal ActiveXHost(Guid clsid, bool fTrusted) : base(fTrusted)
    {
        // What if the control is marked as free-threaded?
        if (Thread.CurrentThread.GetApartmentState() is not ApartmentState.STA)
            throw new ThreadStateException(SR.Format(SR.AxRequiresApartmentThread, clsid.ToString()));

        _clsid = clsid;

        // hookup so we are notified when loading is finished.
        Initialized += OnInitialized;
    }


    protected bool IsDisposed { get; private set; }

    internal ActiveXSite ActiveXSite
    {
        get
        {
            _axSite ??= CreateActiveXSite();
            return _axSite;
        }
    }

    internal ActiveXContainer Container
    {
        get
        {
            _axContainer ??= new ActiveXContainer(this);
            return _axContainer;
        }
    }

    internal ActiveXHelper.ActiveXState ActiveXState { get; set; } = ActiveXHelper.ActiveXState.Passive;

    internal int TabIndex
    {
        get => (int)GetValue(TabIndexProperty);
        set => SetValue(TabIndexProperty, value);
    }

    internal HandleRef ParentHandle { get; set; }

    // This returns a COMRECT.
    internal NativeMethods.COMRECT Bounds
    {
        get;
        //How do we notify Avalon tree/layout that the control needs a new size?
        set;
    } = new(0, 0, 0, 0);

    // This returns a Rect.
    internal Rect BoundRect { get; private set; } = new(0, 0, 0, 0);


    internal HandleRef ControlHandle => _axWindow;

    internal object ActiveXInstance { get; private set; }


    internal UnsafeNativeMethods.IOleInPlaceObject ActiveXInPlaceObject => _axOleInPlaceObject;

    internal UnsafeNativeMethods.IOleInPlaceActiveObject ActiveXInPlaceActiveObject => _axOleInPlaceActiveObject;


    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        if (e.IsAValueChange || e.IsASubPropertyChange)
        {
            var dp = e.Property;

            // We lookup the property in our invalidatorMap
            // and call the appropriate method to push
            // down the changed value to the hosted ActiveX control.
            if (dp != null && invalidatorMap.ContainsKey(dp))
            {
                var invalidator = (PropertyInvalidator)invalidatorMap[dp];
                invalidator(this);
            }
        }
    }

    protected override HandleRef BuildWindowCore(HandleRef hwndParent)
    {
        ParentHandle = hwndParent;

        //BuildWindowCore should only be called if visible. Bug 1236445 tracks this.
        TransitionUpTo(ActiveXHelper.ActiveXState.InPlaceActive);

        //The above call should have set this interface
        Invariant.Assert(_axOleInPlaceActiveObject != null, "InPlace activation of ActiveX control failed");

        if (ControlHandle.Handle == IntPtr.Zero)
        {
            var inplaceWindow = IntPtr.Zero;
            _axOleInPlaceActiveObject.GetWindow(out inplaceWindow);
            AttachWindow(inplaceWindow);
        }

        return _axWindow;
    }

    protected override void OnWindowPositionChanged(Rect bounds)
    {
        //Its okay to process this if we the control is not yet created

        BoundRect = bounds;

        //These are already transformed to client co-ordinate/device units for high dpi also
        Bounds.left = (int)bounds.X;
        Bounds.top = (int)bounds.Y;
        Bounds.right = (int)(bounds.Width + bounds.X);
        Bounds.bottom = (int)(bounds.Height + bounds.Y);

        //SetExtent only sets height and width, can call it for perf if X, Y haven't changed
        //We need to call SetObjectRects instead, which updates X, Y, width and height
        //OnActiveXRectChange calls SetObjectRects
        ActiveXSite.OnActiveXRectChange(Bounds);
    }

    protected override void DestroyWindowCore(HandleRef hwnd)
    {
    }

    protected override Size MeasureOverride(Size swConstraint)
    {
        base.MeasureOverride(swConstraint);

        double newWidth, newHeight;

        if (double.IsPositiveInfinity(swConstraint.Width))
            newWidth = 150;
        else
            newWidth = swConstraint.Width;

        if (double.IsPositiveInfinity(swConstraint.Height))
            newHeight = 150;
        else
            newHeight = swConstraint.Height;

        return new Size(newWidth, newHeight);
    }


    protected override void OnAccessKey(AccessKeyEventArgs args)
    {
        Debug.Assert(args.Key.Length > 0, "got an empty access key");
        //Consider adding: HostedControl.ProcessKey(args.Key[0]);  //used in winformshost
        // How do we pass this to the activex control - IOleControl.OnMnemonic?
    }


    protected override void Dispose(bool disposing)
    {
        try
        {
            if (disposing && !IsDisposed)
            {
                TransitionDownTo(ActiveXHelper.ActiveXState.Passive);
                IsDisposed = true;
            }
        }
        finally
        {
            //This destroys the parent window, so call base after we have done our processing.
            base.Dispose(disposing);
        }
    }

    // The native ActiveX control QI's for interfaces on it's site to see if
    // it needs to change it's behaviour. Since the AxSite class is generic,
    // it only implements site interfaces that are generic to all sites. QI's
    // for any more specific interfaces will fail. This is a problem if anyone
    // wants to support any other interfaces on the site. In order to overcome
    // this, one needs to extend AxSite and implement any additional interfaces
    // needed.
    //
    // ActiveX wrapper controls that derive from this class should override the
    // below method and return their own AxSite derived object.
    //
    // This method is protected by an InheritanceDemand (from HwndSource) and
    // a LinkDemand because extending a site is strictly an advanced feature for
    // which one needs UnmanagedCode permissions.
    //

    internal virtual ActiveXSite CreateActiveXSite()
    {
        return new ActiveXSite(this);
    }

    internal virtual object CreateActiveXObject(Guid clsid)
    {
#if WPF_XPLAT
        throw new PlatformNotSupportedException();
#else
        return Activator.CreateInstance(Type.GetTypeFromCLSID(clsid));
#endif
    }

    internal virtual void AttachInterfaces(object nativeActiveXObject)
    {
    }

    internal virtual void DetachInterfaces()
    {
    }

    internal virtual void CreateSink()
    {
    }

    internal virtual void DetachSink()
    {
    }

    internal virtual void OnActiveXStateChange(int oldState, int newState)
    {
    }


    internal void RegisterAccessKey(char key)
    {
        AccessKeyManager.Register(key.ToString(), this);
    }

    internal bool GetAxHostState(int mask)
    {
        return _axHostState[mask];
    }

    internal void SetAxHostState(int mask, bool value)
    {
        _axHostState[mask] = value;
    }

    internal void TransitionUpTo(ActiveXHelper.ActiveXState state)
    {
        if (!GetAxHostState(ActiveXHelper.inTransition))
        {
            SetAxHostState(ActiveXHelper.inTransition, true);

            try
            {
                ActiveXHelper.ActiveXState oldState;

                while (state > ActiveXState)
                {
                    oldState = ActiveXState;

                    switch (ActiveXState)
                    {
                        case ActiveXHelper.ActiveXState.Passive:
                            TransitionFromPassiveToLoaded();
                            Debug.Assert(ActiveXState == ActiveXHelper.ActiveXState.Loaded, "Failed transition");
                            ActiveXState = ActiveXHelper.ActiveXState.Loaded;
                            break;
                        case ActiveXHelper.ActiveXState.Loaded:
                            TransitionFromLoadedToRunning();
                            Debug.Assert(ActiveXState == ActiveXHelper.ActiveXState.Running, "Failed transition");
                            ActiveXState = ActiveXHelper.ActiveXState.Running;
                            break;
                        case ActiveXHelper.ActiveXState.Running:
                            TransitionFromRunningToInPlaceActive();
                            Debug.Assert(ActiveXState == ActiveXHelper.ActiveXState.InPlaceActive, "Failed transition");
                            ActiveXState = ActiveXHelper.ActiveXState.InPlaceActive;
                            break;
                        case ActiveXHelper.ActiveXState.InPlaceActive:
                            TransitionFromInPlaceActiveToUIActive();
                            Debug.Assert(ActiveXState == ActiveXHelper.ActiveXState.UIActive, "Failed transition");
                            ActiveXState = ActiveXHelper.ActiveXState.UIActive;
                            break;
                        default:
                            Debug.Fail("bad state");
                            ActiveXState += 1; // To exit the loop
                            break;
                    }

                    OnActiveXStateChange((int)oldState, (int)ActiveXState);
                }
            }
            finally
            {
                SetAxHostState(ActiveXHelper.inTransition, false);
            }
        }
    }

    internal void TransitionDownTo(ActiveXHelper.ActiveXState state)
    {
        if (!GetAxHostState(ActiveXHelper.inTransition))
        {
            SetAxHostState(ActiveXHelper.inTransition, true);

            try
            {
                ActiveXHelper.ActiveXState oldState;

                while (state < ActiveXState)
                {
                    oldState = ActiveXState;

                    switch (ActiveXState)
                    {
                        case ActiveXHelper.ActiveXState.Open:
                            Debug.Fail("how did we ever get into the open state?");
                            ActiveXState = ActiveXHelper.ActiveXState.UIActive;
                            break;
                        case ActiveXHelper.ActiveXState.UIActive:
                            TransitionFromUIActiveToInPlaceActive();
                            Debug.Assert(ActiveXState == ActiveXHelper.ActiveXState.InPlaceActive, "Failed transition");
                            ActiveXState = ActiveXHelper.ActiveXState.InPlaceActive;
                            break;
                        case ActiveXHelper.ActiveXState.InPlaceActive:
                            TransitionFromInPlaceActiveToRunning();
                            Debug.Assert(ActiveXState == ActiveXHelper.ActiveXState.Running, "Failed transition");
                            ActiveXState = ActiveXHelper.ActiveXState.Running;
                            break;
                        case ActiveXHelper.ActiveXState.Running:
                            TransitionFromRunningToLoaded();
                            Debug.Assert(ActiveXState == ActiveXHelper.ActiveXState.Loaded, "Failed transition");
                            ActiveXState = ActiveXHelper.ActiveXState.Loaded;
                            break;
                        case ActiveXHelper.ActiveXState.Loaded:
                            TransitionFromLoadedToPassive();
                            Debug.Assert(ActiveXState == ActiveXHelper.ActiveXState.Passive, "Failed transition");
                            ActiveXState = ActiveXHelper.ActiveXState.Passive;
                            break;
                        default:
                            Debug.Fail("bad state");
                            ActiveXState -= 1; // To exit the loop
                            break;
                    }

                    OnActiveXStateChange((int)oldState, (int)ActiveXState);
                }
            }
            finally
            {
                SetAxHostState(ActiveXHelper.inTransition, false);
            }
        }
    }

    internal bool DoVerb(int verb)
    {
        int hr = _axOleObject.DoVerb(verb,
            IntPtr.Zero,
            ActiveXSite,
            0,
            ParentHandle.Handle,
            Bounds);

        Debug.Assert(hr == NativeMethods.S_OK, $"DoVerb call failed for verb 0x{verb:X}");
        return hr == NativeMethods.S_OK;
    }

    internal void AttachWindow(IntPtr hwnd)
    {
        if (_axWindow.Handle == hwnd)
            return;

        //Ideally it shouldn't happen, but what if we already have a _axWindow?
        //should we call ReleaseHandle even though we don't own it?
        //should we also call UnsafeNativeMethods.SetParent(_axWindow, null); first?

        _axWindow = new HandleRef(this, hwnd);

        if (ParentHandle.Handle != IntPtr.Zero) UnsafeNativeMethods.SetParent(_axWindow, ParentHandle);
    }

    private void StartEvents()
    {
        if (!GetAxHostState(ActiveXHelper.sinkAttached))
        {
            SetAxHostState(ActiveXHelper.sinkAttached, true);
            CreateSink();
        }

        ActiveXSite.StartEvents();
    }

    private void StopEvents()
    {
        if (GetAxHostState(ActiveXHelper.sinkAttached))
        {
            SetAxHostState(ActiveXHelper.sinkAttached, false);
            DetachSink();
        }

        ActiveXSite.StopEvents();
    }

    private void TransitionFromPassiveToLoaded()
    {
        Debug.Assert(ActiveXState == ActiveXHelper.ActiveXState.Passive, "Wrong start state to transition from");
        if (ActiveXState == ActiveXHelper.ActiveXState.Passive)
        {
            //
            // First, create the ActiveX control
            Debug.Assert(ActiveXInstance == null, "_axInstance must be null");

            ActiveXInstance = CreateActiveXObject(_clsid);
            Debug.Assert(ActiveXInstance != null, "w/o an exception being thrown we must have an object...");

            //
            // We are now Loaded!
            ActiveXState = ActiveXHelper.ActiveXState.Loaded;

            //
            // Lets give them a chance to cast the ActiveX object
            // to the appropriate interfaces.
            AttachInterfacesInternal();
        }
    }

    private void TransitionFromLoadedToPassive()
    {
        Debug.Assert(ActiveXState == ActiveXHelper.ActiveXState.Loaded, "Wrong start state to transition from");
        if (ActiveXState == ActiveXHelper.ActiveXState.Loaded)
        {
            //
            // Need to make sure that we don't handle any PropertyChanged
            // notifications at this point.
            //this.NoComponentChangeEvents++;
            //
            // Release the _axInstance
            if (ActiveXInstance != null)
            {
                //
                // Lets first get the cached interface pointers of _axInstance released.
                DetachInterfacesInternal();

#if !WPF_XPLAT
                    Marshal.FinalReleaseComObject(_axInstance);
#endif
                ActiveXInstance = null;
            }

            //
            // We are now Passive!
            ActiveXState = ActiveXHelper.ActiveXState.Passive;
        }
    }

    private void TransitionFromLoadedToRunning()
    {
        Debug.Assert(ActiveXState == ActiveXHelper.ActiveXState.Loaded, "Wrong start state to transition from");
        if (ActiveXState == ActiveXHelper.ActiveXState.Loaded)
        {
            //
            // See if the ActiveX control returns OLEMISC_SETCLIENTSITEFIRST
            int hr = _axOleObject.GetMiscStatus(NativeMethods.DVASPECT_CONTENT, out int bits);
            if (NativeMethods.Succeeded(hr) && (bits & NativeMethods.OLEMISC_SETCLIENTSITEFIRST) != 0)
                //
                // Simply setting the site to the ActiveX control should activate it.
                // And this will take us to the Running state.
                _axOleObject.SetClientSite(ActiveXSite);

            StartEvents();

            //
            // We are now Running!
            ActiveXState = ActiveXHelper.ActiveXState.Running;
        }
    }

    private void TransitionFromRunningToLoaded()
    {
        Debug.Assert(ActiveXState == ActiveXHelper.ActiveXState.Running, "Wrong start state to transition from");
        if (ActiveXState == ActiveXHelper.ActiveXState.Running)
        {
            StopEvents();

            //
            // Inform the ActiveX control that it's been un-sited.
            _axOleObject.SetClientSite(null);

            //
            // We are now Loaded!
            ActiveXState = ActiveXHelper.ActiveXState.Loaded;
        }
    }

    private void TransitionFromRunningToInPlaceActive()
    {
        Debug.Assert(ActiveXState == ActiveXHelper.ActiveXState.Running, "Wrong start state to transition from");
        if (ActiveXState == ActiveXHelper.ActiveXState.Running)
        {
            try
            {
                DoVerb(NativeMethods.OLEIVERB_INPLACEACTIVATE);
            }
            catch (Exception e)
            {
                if (CriticalExceptions.IsCriticalException(e)) throw;

                throw new TargetInvocationException(SR.Format(SR.AXNohWnd, GetType().Name), e);
            }

            //
            // We are now InPlaceActive!
            ActiveXState = ActiveXHelper.ActiveXState.InPlaceActive;
        }
    }

    private void TransitionFromInPlaceActiveToRunning()
    {
        Debug.Assert(ActiveXState == ActiveXHelper.ActiveXState.InPlaceActive, "Wrong start state to transition from");
        if (ActiveXState == ActiveXHelper.ActiveXState.InPlaceActive)
        {
            //
            // InPlaceDeactivate.
            _axOleInPlaceObject.InPlaceDeactivate();

            //
            // We are now Running!
            ActiveXState = ActiveXHelper.ActiveXState.Running;
        }
    }

    private void TransitionFromInPlaceActiveToUIActive()
    {
        Debug.Assert(ActiveXState == ActiveXHelper.ActiveXState.InPlaceActive, "Wrong start state to transition from");
        if (ActiveXState == ActiveXHelper.ActiveXState.InPlaceActive)
        {
            DoVerb(NativeMethods.OLEIVERB_UIACTIVATE);

            //
            // We are now UIActive!
            ActiveXState = ActiveXHelper.ActiveXState.UIActive;
        }
    }

    private void TransitionFromUIActiveToInPlaceActive()
    {
        Debug.Assert(ActiveXState == ActiveXHelper.ActiveXState.UIActive, "Wrong start state to transition from");
        if (ActiveXState == ActiveXHelper.ActiveXState.UIActive)
        {
            int hr = _axOleInPlaceObject.UIDeactivate();
            Debug.Assert(NativeMethods.Succeeded(hr), "Failed in IOleInPlaceObject.UiDeactivate");

            //
            // We are now InPlaceActive!
            ActiveXState = ActiveXHelper.ActiveXState.InPlaceActive;
        }
    }


    private void OnInitialized(object sender, EventArgs e)
    {
        // Do the needful for getting this info from the ActiveX control
        //ArrayList keys = new ArrayList();
        //GetMnemonicList(HostedControl, keys);
        //foreach(char k in keys)
        //{
        //    AccessKeyManager.Register(k.ToString(), this);
        //}

        Initialized -= OnInitialized;

        //Cannot inplace activate yet, since BuildWindowCore is not called yet
        //and we need that for getting the parent handle to pass on to the control.
    }

    private static void OnIsEnabledInvalidated(ActiveXHost axHost)
    {
        //Consider: ActiveX equivalent?
        //if (axHost != null)
        //{
        //    axHost.HostedControl.Enabled = axHost.IsEnabled;
        //}
    }

    private static void OnVisibilityInvalidated(ActiveXHost axHost)
    {
        if (axHost != null)
            switch (axHost.Visibility)
            {
                case Visibility.Visible:
                    //Consider: axHost.HostedControl.Visible = true;
                    break;
                case Visibility.Collapsed:
                    //Consider: axHost.HostedControl.Visible = false;
                    break;
                case Visibility.Hidden:
                    //Consider:
                    //axHost._cachedSize = axHost.HostedControl.PreferredSize;
                    //axHost._hidden = true;
                    //axHost.HostedControl.Visible = false;
                    break;
            }
    }

    private static void OnGotFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is ActiveXHost axhost)
        {
            Invariant.Assert(axhost.ActiveXState >= ActiveXHelper.ActiveXState.InPlaceActive,
                "Should at least be InPlaceActive when getting focus");

            if (axhost.ActiveXState < ActiveXHelper.ActiveXState.UIActive)
                axhost.TransitionUpTo(ActiveXHelper.ActiveXState.UIActive);
        }
    }

    private static void OnLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is ActiveXHost axhost)
        {
            // If the focus goes from our control window to one of the child windows,
            // we should not deactivate.
            //

            Invariant.Assert(axhost.ActiveXState >= ActiveXHelper.ActiveXState.UIActive,
                "Should at least be UIActive when losing focus");

            var uiDeactivate = !axhost.IsKeyboardFocusWithin;

            if (uiDeactivate) axhost.TransitionDownTo(ActiveXHelper.ActiveXState.InPlaceActive);
        }
    }

    private static void OnAccessKeyPressed(object sender, AccessKeyPressedEventArgs args)
    {
        if (!args.Handled && args.Scope == null && args.Target == null) args.Target = (UIElement)sender;
    }

    /*
            private void GetMnemonicList(SWF.Control control, ArrayList mnemonicList) {

                // Get the mnemonic for our control
                //
                char mnemonic = HostUtils.GetMnemonic(control.Text, true);
                if (mnemonic != 0)
                {
                    mnemonicList.Add(mnemonic);
                }

                // And recurse for our children, currently we only support one activex control
                //
                if (HostedControl != null) GetMnemonicList(HostedControl, mnemonicList);
            }
    */


    private void AttachInterfacesInternal()
    {
        Debug.Assert(ActiveXInstance != null, "The native control is null");
        _axOleObject = (UnsafeNativeMethods.IOleObject)ActiveXInstance;
        _axOleInPlaceObject = (UnsafeNativeMethods.IOleInPlaceObject)ActiveXInstance;
        _axOleInPlaceActiveObject = (UnsafeNativeMethods.IOleInPlaceActiveObject)ActiveXInstance;
        //
        // Lets give the inheriting classes a chance to cast
        // the ActiveX object to the appropriate interfaces.
        AttachInterfaces(ActiveXInstance);
    }

    private void DetachInterfacesInternal()
    {
        _axOleObject = null;
        _axOleInPlaceObject = null;
        _axOleInPlaceActiveObject = null;
        //
        // Lets give the inheriting classes a chance to release
        // their cached interfaces of the ActiveX object.
        DetachInterfaces();
    }

    private NativeMethods.SIZE SetExtent(int width, int height)
    {
        NativeMethods.SIZE sz = new()
        {
            cx = width,
            cy = height
        };

        var resetExtents = false;
        try
        {
            _axOleObject.SetExtent(NativeMethods.DVASPECT_CONTENT, sz);
        }
        catch (COMException)
        {
            resetExtents = true;
        }

        if (resetExtents)
        {
            _axOleObject.GetExtent(NativeMethods.DVASPECT_CONTENT, sz);
            try
            {
                _axOleObject.SetExtent(NativeMethods.DVASPECT_CONTENT, sz);
            }
            catch (COMException e)
            {
                Debug.Fail(e.ToString());
            }
        }

        return GetExtent();
    }

    private NativeMethods.SIZE GetExtent()
    {
        NativeMethods.SIZE sz = new();
        _axOleObject.GetExtent(NativeMethods.DVASPECT_CONTENT, sz);
        return sz;
    }

    private delegate void PropertyInvalidator(ActiveXHost axhost);
}