// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Media;
using System.Windows.Media.Composition;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.Automation;
using MS.Internal.Interop;
using MS.Internal.PresentationCore;
using MS.Utility;
using MS.Win32;
using HRESULT = MS.Internal.HRESULT;
using PROCESS_DPI_AWARENESS = MS.Win32.NativeMethods.PROCESS_DPI_AWARENESS;

namespace System.Windows.Interop;

// This is the internal, more expressive, enum used by the InvalidateRenderMode method.
// See the RenderMode enum and the RenderMode property for the public version.
internal enum RenderingMode
{
    Default = MILRTInitializationFlags.MIL_RT_INITIALIZE_DEFAULT,
    Software = MILRTInitializationFlags.MIL_RT_SOFTWARE_ONLY,
    Hardware = MILRTInitializationFlags.MIL_RT_HARDWARE_ONLY,
    HardwareReference = MILRTInitializationFlags.MIL_RT_HARDWARE_ONLY | MILRTInitializationFlags.MIL_RT_USE_REF_RAST,
    DisableMultimonDisplayClipping = MILRTInitializationFlags.MIL_RT_DISABLE_MULTIMON_DISPLAY_CLIPPING,
    IsDisableMultimonDisplayClippingValid = MILRTInitializationFlags.MIL_RT_IS_DISABLE_MULTIMON_DISPLAY_CLIPPING_VALID,
    DisableDirtyRectangles = MILRTInitializationFlags.MIL_RT_DISABLE_DIRTY_RECTANGLES
}

// This is the public, more limited, enum exposed for use with the RenderMode property.
// See the RenderingMode enum and InvalidateRenderMode method for the internal version.
public enum RenderMode
{
    Default,

    SoftwareOnly
}

public class HwndTarget : CompositionTarget
{
    private static readonly object s_lockObject = new();

    private static readonly WindowMessage s_updateWindowSettings = 0;

    private static readonly WindowMessage s_needsRePresentOnWake = 0;

    private static readonly WindowMessage s_DisplayDevicesAvailabilityChanged = 0;

    private static readonly IntPtr Handled = new(0x1);

    private static readonly IntPtr Unhandled = IntPtr.Zero;

    private MatrixTransform _worldTransform;

    private RenderMode _renderModePreference = RenderMode.Default;

    private NativeMethods.HWND _hWnd;

    private NativeMethods.RECT _hwndClientRectInScreenCoords;
    private NativeMethods.RECT _hwndWindowRectInScreenCoords;

    private Color _backgroundColor = Color.FromRgb(0, 0, 0);

    private DUCE.MultiChannelResource _compositionTarget;

    private bool _isRenderTargetEnabled = true;

    // private Nullable<Color> _colorKey = null;
    // private double _opacity = 1.0;
    private bool _usesPerPixelOpacity;

    // It is important that this start at zero to allow an initial
    // UpdateWindowSettings(enable) command to enable the render target
    // without a preceeding UpdateWindowSettings(disable) command.
    private int _disableCookie;

    // Used to deal with layered window problems. See comments where they are used.
    private bool _isMinimized;
    private bool _isSessionDisconnected;
    private bool _isSuspended;

    // True when user input is causing a resize. We use this to determine whether or
    // not we want to sync during resize to provide a better looking resize.
    private bool _userInputResize;

    // This bool is set by a private window message sent to us from the render thread,
    // indicating that the present has failed with S_PRESENT_OCCLUDED (usually due to the
    // monitor being asleep or locked) and that we need to invalidate the entire window for
    // presenting when the monitor turns back on.
    private bool _needsRePresentOnWake;

    // See comment above for _needsRePresentOnWake. If the present has failed because of a
    // reason other than the monitor being asleep (usually because a D3D full screen exclusive
    // app is occluding the WPF app), we need to be able to recognize this situation and avoid
    // continually invalidating the window and causing presents that will fail and continue the
    // cycle (the so called "WM_PAINT storm"). We set this member to true the first time we
    // invalidate due to the private window message indicating failure if we are *not* asleep, once
    // the timeout period specified by _allowedPresentFailureDelay has passed
    // Any failure after that until another sleep state event occurs will not trigger an invalidate.
    private bool _hasRePresentedSinceWake;

    private bool _displayDevicesAvailable = MediaContext.ShouldRenderEvenWhenNoDisplayDevicesAreAvailable;

    private bool _wasWmPaintProcessingDeferred;

    private readonly int? _sessionId;

    // The time of the last wake or unlock message we received. When we receive a lock/sleep message,
    // we set this value to DateTime.MinValue
    private DateTime _lastWakeOrUnlockEvent;

    // This is the amount of time we continue to propagate Invalidate() calls when we receive notifications
    // from the render thread that present has failed, as measured from the value of _lastWakeOrUnlockEvent.
    // This allows for a window of time during which we have received the, for eg, session unlock message,
    // but the D3D device is still returning S_PRESENT_OCCLUDED. Time is in seconds.
    private const double _allowedPresentFailureDelay = 10.0;

    private readonly DispatcherTimer _restoreDT;

    static HwndTarget()
    {
#if !WPF_XPLAT
        s_updateWindowSettings = UnsafeNativeMethods.RegisterWindowMessage("UpdateWindowSettings");
        s_needsRePresentOnWake = UnsafeNativeMethods.RegisterWindowMessage("NeedsRePresentOnWake");
        s_DisplayDevicesAvailabilityChanged =
            UnsafeNativeMethods.RegisterWindowMessage("DisplayDevicesAvailabilityChanged");
#endif
    }

    public HwndTarget(IntPtr hwnd)
    {
        var exceptionThrown = true;

        _sessionId = SafeNativeMethods.GetCurrentSessionId();
        _isSessionDisconnected = !SafeNativeMethods.IsCurrentSessionConnectStateWTSActive(_sessionId);
        if (_isSessionDisconnected) _needsRePresentOnWake = true;

        AttachToHwnd(hwnd);

        try
        {
            if (EventTrace.IsEnabled(EventTrace.Keyword.KeywordGeneral, EventTrace.Level.Info))
                EventTrace.EventProvider.TraceEvent(EventTrace.Event.WClientCreateVisual,
                    EventTrace.Keyword.KeywordGeneral, EventTrace.Level.Info, Dispatcher.GetHashCode(), hwnd.ToInt64());

            _hWnd = NativeMethods.HWND.Cast(hwnd);

            // Get the client rectangle...
            UpdateWindowAndClientCoordinates();

            _lastWakeOrUnlockEvent = DateTime.MinValue;

            // Get the Process and window DPI awareness, and System
            // and Window DPI scale factors
            //
            // Initialize statics (done exactly once per process)
            //      PROCESS_DPI_AWARENESS values
            //          ProcessDpiAwareness property
            //          ActualProcessDpiAwareness property
            //      system DPI scale
            //  Initialize per-HwndTarget values (done once per HwndTarget instance)
            //      DPI_AWARENESS_CONTEXT (DpiAwarenessContext property)
            //      Window DPI scale (CurrentDpiScale field)
            InitializeDpiAwarenessAndDpiScales();
            CheckAndDisableSpecialCharacterLigature();

            _worldTransform = new MatrixTransform(
                new Matrix(
                    CurrentDpiScale.DpiScaleX, 0,
                    0, CurrentDpiScale.DpiScaleY,
                    0, 0));

            //
            // Register CompositionTarget with MediaContext.
            //
            MediaContext.RegisterICompositionTarget(Dispatcher, this);

            // Initialize dispatcher timer to work-around a restore issue.
            _restoreDT = new DispatcherTimer();
            _restoreDT.Tick += InvalidateSelf;
            _restoreDT.Interval = TimeSpan.FromMilliseconds(100);

            exceptionThrown = false;
        }
        finally
        {
            //
            // If exception has occurred after we attached this target to
            // the window, we need to detach from this window. Otherwise, window
            // will be left in a state when no other HwndTarget can be created
            // for it.
            //
            if (exceptionThrown)
                // Return value ignored on purpose.
                VisualTarget_DetachFromHwnd(hwnd);
        }
    }

    private void CheckAndDisableSpecialCharacterLigature()
    {
        MS.Internal.WindowsBase.NativeMethodsSetLastError.LsDisableSpecialCharacterLigature(CoreAppContextSwitches
            .DisableSpecialCharacterLigature);
    }

    private void InitializeDpiAwarenessAndDpiScales()
    {
        // Only do this once to get:
        // 1. Process DPI Awareness
        // 2. System/Primary monitor's DPI, store it in the first entry of the static array UIElement::MonitorDPIScaleX/Y.
        // Primary Monitor's DPI is needed in two cases :
        //  i) When process is System DPI Aware, then we draw it as per system DPI.
        //  ii) As a fallback value in case of failure.
        lock (s_lockObject)
        {
            if (!AppManifestProcessDpiAwareness.HasValue)
            {
                GetProcessDpiAwareness(_hWnd, out var appManifestProcessDpiAwareness, out var processDpiAwareness);

                AppManifestProcessDpiAwareness = appManifestProcessDpiAwareness;
                ProcessDpiAwareness = processDpiAwareness;

                DpiUtil.UpdateUIElementCacheForSystemDpi(DpiUtil.GetSystemDpi());
            }
        }

        // Initialize DpiAwarenessContext (DPI_AWARENESS_CONTEXT) every
        // time the HwndTarget constructor runs- this can change for each HWND
        DpiAwarenessContext = (DpiAwarenessContextValue)DpiUtil.GetDpiAwarenessContext(_hWnd);
        CurrentDpiScale = GetDpiScaleForWindow(_hWnd);
    }

    private static void GetProcessDpiAwareness(
        IntPtr hWnd,
        out PROCESS_DPI_AWARENESS appManifestProcessDpiAwareness,
        out PROCESS_DPI_AWARENESS processDpiAwareness)
    {
        // 1. Initialize (static) AppManifestProcessDpiAwareness
        // 2. Initalize (static) ProcessDpiAwareness
        appManifestProcessDpiAwareness = DpiUtil.GetProcessDpiAwareness(hWnd);

        // Don't check for AppContext flag here. We just want to
        // inventory process characteristics here
        if (IsPerMonitorDpiScalingEnabled)
            processDpiAwareness = appManifestProcessDpiAwareness;
        else
            // 'legacy' values can either be 'system aware' or 'unaware'
            processDpiAwareness = DpiUtil.GetLegacyProcessDpiAwareness();
    }

    private static DpiScale2 GetDpiScaleForWindow(IntPtr hWnd)
    {
        DpiScale2 dpiScale = null;
        if (IsPerMonitorDpiScalingEnabled)
        {
            // When IsPerMonitorDpiScalignEnabled==true, it just means that we are
            // running on OS >= Windows 10 RS2, and the application has not requested
            // (via an AppContext switch) turning off of WPF's High DPI logic, if relevant
            // Under these circumstances, we can simply rely upon the DPI information
            // reported by the HWND itself, irrespective of whether the HWND is Per-Monitor aware,
            // System-Aware, or Unaware.
            dpiScale = DpiUtil.GetWindowDpi(hWnd, false);
        }
        else if (ProcessDpiAwareness.HasValue)
        {
            if (IsProcessSystemAware == true)
                dpiScale = DpiUtil.GetSystemDpiFromUIElementCache();
            else if (IsProcessUnaware == true)
                dpiScale = DpiScale2.FromPixelsPerInch(DpiUtil.DefaultPixelsPerInch, DpiUtil.DefaultPixelsPerInch);
        }

        if (dpiScale == null)
        {
            // The Window DPI could not be found likely because HwndTarget statics have not
            // been initialized yet. Fall back to legacy logic.
            var dpiAwareness = DpiUtil.GetLegacyProcessDpiAwareness();
            dpiScale = dpiAwareness switch
            {
                PROCESS_DPI_AWARENESS.PROCESS_SYSTEM_DPI_AWARE => DpiUtil.GetSystemDpi(),
                PROCESS_DPI_AWARENESS.PROCESS_PER_MONITOR_DPI_AWARE => IsPerMonitorDpiScalingEnabled
                    ? DpiUtil.GetWindowDpi(hWnd, false)
                    : DpiUtil.GetSystemDpi(),
                _ => DpiScale2.FromPixelsPerInch(
                    DpiUtil.DefaultPixelsPerInch,
                    DpiUtil.DefaultPixelsPerInch)
            };
        }

        return dpiScale;
    }

    private static HandleRef NormalizeWindow(HandleRef hWnd, bool normalizeChildWindows, bool normalizePopups)
    {
        var normalizedHwnd = hWnd;
        Debug.Assert(normalizedHwnd.Handle != IntPtr.Zero);

        var wrapperObject = hWnd.Wrapper;

        var dwMask =
            (normalizeChildWindows ? NativeMethods.WS_CHILD : 0) |
            (normalizePopups ? NativeMethods.WS_POPUP : 0);

        var style = NativeMethods.IntPtrToInt32(SafeNativeMethods.GetWindowStyle(hWnd, false));
        if ((style & dwMask) != 0)
        {
            var hwndParent = IntPtr.Zero;
            do
            {
                try
                {
                    hwndParent = UnsafeNativeMethods.GetParent(normalizedHwnd);
                }
                // Call to GetParent can throw an exception in the following scenarios:
                // 1) The window is a top - level window that is unowned or does not have the WS_POPUP style.
                // 2) The owner window has WS_POPUP style.
                // In either of the situations, the right thing to do is obtain the owner and let the loop continue.
                catch (Win32Exception)
                {
                    hwndParent = UnsafeNativeMethods.GetWindow(normalizedHwnd, NativeMethods.GW_OWNER);
                }

                if (hwndParent != IntPtr.Zero) normalizedHwnd = new HandleRef(wrapperObject, hwndParent);
            } while (hwndParent != IntPtr.Zero);
        }

        Debug.Assert(normalizedHwnd.Handle != IntPtr.Zero);
        return normalizedHwnd;
    }

    private void AttachToHwnd(IntPtr hwnd)
    {
        int threadId = UnsafeNativeMethods.GetWindowThreadProcessId(
            new HandleRef(this, hwnd),
            out int processId
        );

        if (!UnsafeNativeMethods.IsWindow(new HandleRef(this, hwnd)))
            throw new ArgumentException(
                SR.HwndTarget_InvalidWindowHandle,
                nameof(hwnd)
            );

        if (processId != Environment.ProcessId)
            throw new ArgumentException(
                SR.HwndTarget_InvalidWindowProcess,
                nameof(hwnd)
            );

        if (threadId != SafeNativeMethods.GetCurrentThreadId())
            throw new ArgumentException(
                SR.HwndTarget_InvalidWindowThread,
                nameof(hwnd)
            );

        var hr = VisualTarget_AttachToHwnd(hwnd);

        if (HRESULT.Failed(hr))
        {
            if (hr == unchecked((int)0x80070005)) // E_ACCESSDENIED
                throw new InvalidOperationException(
                    SR.HwndTarget_WindowAlreadyHasContent
                );

            HRESULT.Check(hr);
        }

        EnsureNotificationWindow();
        _notificationWindowHelper.AttachHwndTarget(this);
        UnsafeNativeMethods.WTSRegisterSessionNotification(hwnd, NativeMethods.NOTIFY_FOR_THIS_SESSION);
    }

#if WPF_XPLAT
    internal static int VisualTarget_AttachToHwnd(IntPtr hwnd)
    {
        VeloraWin32Trace.LogUnimplemented("milcore!VisualTarget_AttachToHwnd");
        return default;
    }
#else
    [DllImport(DllImport.MilCore, EntryPoint = "MilVisualTarget_AttachToHwnd")]
    internal static extern int VisualTarget_AttachToHwnd(
        IntPtr hwnd
        );
#endif


#if WPF_XPLAT
    internal static int VisualTarget_DetachFromHwnd(IntPtr hwnd)
    {
        VeloraWin32Trace.LogUnimplemented("milcore!VisualTarget_DetachFromHwnd");
        return default;
    }
#else
    [DllImport(DllImport.MilCore, EntryPoint = "MilVisualTarget_DetachFromHwnd")]
    internal static extern int VisualTarget_DetachFromHwnd(
        IntPtr hwnd
        );
#endif

    internal void InvalidateRenderMode()
    {
        var mode =
            RenderMode == RenderMode.SoftwareOnly ? RenderingMode.Software : RenderingMode.Default;

        //
        // If ForceSoftwareRendering is set then the transport is connected to a client (magnifier) that cannot
        // handle our transport protocol version. Therefore we force software rendering so that the rendered
        // content is available through NTUser redirection. If software is not allowed an exception is thrown.
        //
        if (MediaSystem.ForceSoftwareRendering)
        {
            if (mode is RenderingMode.Hardware or
                RenderingMode.HardwareReference)
                throw new InvalidOperationException(SR.HwndTarget_HardwareNotSupportDueToProtocolMismatch);

            Debug.Assert(mode is RenderingMode.Software or RenderingMode.Default);
            // If the mode is default we can chose what works. When we have a mismatched transport protocol version
            // we need to fallback to software rendering.
            mode = RenderingMode.Software;
        }

        //Obtain compatibility flags set in the application
        var enableMultiMonitorDisplayClipping =
            CoreCompatibilityPreferences.EnableMultiMonitorDisplayClipping;

        if (enableMultiMonitorDisplayClipping != null)
        {
            // The flag is explicitly set by the user in application manifest
            mode |= RenderingMode.IsDisableMultimonDisplayClippingValid;

            if (!enableMultiMonitorDisplayClipping.Value) mode |= RenderingMode.DisableMultimonDisplayClipping;
        }

        if (MediaSystem.DisableDirtyRectangles) mode |= RenderingMode.DisableDirtyRectangles;

        // Select the render target initialization flags based on the requested
        // rendering mode.

        var channelSet = MediaContext.From(Dispatcher).GetChannels();
        var channel = channelSet.Channel;

        DUCE.CompositionTarget.SetRenderingMode(
            _compositionTarget.GetHandle(channel),
            (MILRTInitializationFlags)mode,
            channel);
    }

    public RenderMode RenderMode
    {
        get => _renderModePreference;

        // Note: We think it is safe to expose this in partial trust, but doing so would suggest
        // we should also expose HwndSource (the only way to get to the HwndTarget instance).
        // We don't want to bite off that much exposure at this point in the product, so we enforce
        // that this is not accessible from partial trust for now.
        set
        {
            if (value is not RenderMode.Default and not RenderMode.SoftwareOnly)
                throw new InvalidEnumArgumentException("value", (int)value, typeof(RenderMode));

            _renderModePreference = value;

            InvalidateRenderMode();
        }
    }

    public override void Dispose()
    {
        // Its outside the try finally block because we want the exception to be
        // thrown if we are on a different thread and we don't want to call Dispose
        // on base class in that case.
        VerifyAccess();

        try
        {
            // According to spec: Dispose should not raise exception if called multiple times.
            // This test is needed because the HwndTarget is Disposed from both the media contex and
            // the hwndsrc.
            if (!IsDisposed)
            {
                RootVisual = null;

                HRESULT.Check(VisualTarget_DetachFromHwnd(_hWnd));

                //
                // Unregister this CompositionTarget from the MediaSystem.
                //
                MediaContext.UnregisterICompositionTarget(Dispatcher, this);

                if (_notificationWindowHelper != null &&
                    _notificationWindowHelper.DetachHwndTarget(this))
                {
                    _notificationWindowHelper.Dispose();
                    _notificationWindowHelper = null;
                }

                // Unregister for Fast User Switching messages
                UnsafeNativeMethods.WTSUnRegisterSessionNotification(_hWnd);
            }
        }
        finally
        {
            base.Dispose();
            GC.SuppressFinalize(this);
        }
    }

    internal override void CreateUCEResources(DUCE.Channel channel, DUCE.Channel outOfBandChannel)
    {
        // create visual target resources
        // this forces the creation of the media context if we don't already have one.

        base.CreateUCEResources(channel, outOfBandChannel);

        Debug.Assert(!_compositionTarget.IsOnChannel(channel));
        Debug.Assert(!_compositionTarget.IsOnChannel(outOfBandChannel));

        //
        // For each HwndTarget we are building some structures in the UCE.
        // This includes spinning up a UCE render target. We need to commit the
        // batch for those changes right away, since we need to be able to process
        // the invalidate packages that we send down on WM_PAINTs. If we don't commit
        // right away a WM_PAINT can get fired before we get a chance to commit
        // the batch.
        //

        //
        // First we create the composition target, composition context, and the composition root node.
        // Note, that composition target will be created out of band because invalidate
        // command is also sent out of band and that can occur before current channel is committed.
        // We would like to avoid commiting channel here to prevent visual artifacts.
        //

        bool resourceCreated =
            _compositionTarget.CreateOrAddRefOnChannel(this, outOfBandChannel, DUCE.ResourceType.TYPE_HWNDRENDERTARGET);
        Debug.Assert(resourceCreated);
        _compositionTarget.DuplicateHandle(outOfBandChannel, channel);
        outOfBandChannel.CloseBatch();
        outOfBandChannel.Commit();

        DUCE.CompositionTarget.HwndInitialize(
            _compositionTarget.GetHandle(channel),
            _hWnd,
            _hwndClientRectInScreenCoords.right - _hwndClientRectInScreenCoords.left,
            _hwndClientRectInScreenCoords.bottom - _hwndClientRectInScreenCoords.top,
            MediaSystem.ForceSoftwareRendering,
            (int)DpiAwarenessContext,
            CurrentDpiScale,
            channel
        );

        var hWorldTransform = ((DUCE.IResource)_worldTransform).AddRefOnChannel(channel);

        DUCE.CompositionNode.SetTransform(
            _contentRoot.GetHandle(channel),
            hWorldTransform,
            channel);

        DUCE.CompositionTarget.SetClearColor(
            _compositionTarget.GetHandle(channel),
            _backgroundColor,
            channel);

        //
        // Set initial state on the visual target.
        //

        Rect clientRect = new(
            0,
            0,
            (float)Math.Ceiling((double)(_hwndClientRectInScreenCoords.right - _hwndClientRectInScreenCoords.left)),
            (float)Math.Ceiling((double)(_hwndClientRectInScreenCoords.bottom - _hwndClientRectInScreenCoords.top)));

        StateChangedCallback(
            new object[]
            {
                HostStateFlags.WorldTransform |
                HostStateFlags.ClipBounds,
                _worldTransform.Matrix,
                clientRect
            });

        DUCE.CompositionTarget.SetRoot(
            _compositionTarget.GetHandle(channel),
            _contentRoot.GetHandle(channel),
            channel);

        // reset the disable cookie when creating the slave resource. This happens when creating the
        // managed resource and on handling a connect.
        _disableCookie = 0;

        //
        // Finally, update window settings to reflect the state of this object.
        // Because CreateUCEResources is called for each channel, only call
        // UpdateWindowSettings on that channel this time.
        //
        DUCE.ChannelSet channelSet;
        channelSet.Channel = channel;
        channelSet.OutOfBandChannel = outOfBandChannel;
        UpdateWindowSettings(_isRenderTargetEnabled, channelSet);
    }

    internal override void ReleaseUCEResources(DUCE.Channel channel, DUCE.Channel outOfBandChannel)
    {
        if (_compositionTarget.IsOnChannel(channel))
        {
            //
            // If we need to flush the batch we need to render first all visual targets that
            // are still registered with the MediaContext to avoid strutural tearing.


            // Set the composition target root node to null.
            DUCE.CompositionTarget.SetRoot(
                _compositionTarget.GetHandle(channel),
                DUCE.ResourceHandle.Null,
                channel);

            _compositionTarget.ReleaseOnChannel(channel);
        }

        if (_compositionTarget.IsOnChannel(outOfBandChannel)) _compositionTarget.ReleaseOnChannel(outOfBandChannel);

        var hWorldTransform = ((DUCE.IResource)_worldTransform).GetHandle(channel);
        if (!hWorldTransform.IsNull)
            // Release the world transform from this channel if it's currently on the channel.
            ((DUCE.IResource)_worldTransform).ReleaseOnChannel(channel);

        // release all the visual target resources.
        base.ReleaseUCEResources(channel, outOfBandChannel);
    }

    private bool HandleDpiChangedMessage(IntPtr wParam, IntPtr lParam)
    {
        var handled = false;
        if (IsPerMonitorDpiScalingEnabled)
        {
            var hwndSource = HwndSource.FromHwnd(_hWnd);
            if (hwndSource != null)
            {
                var oldDpi = CurrentDpiScale;
                var newDpi =
                    DpiScale2.FromPixelsPerInch(
                        NativeMethods.SignedLOWORD(wParam),
                        NativeMethods.SignedHIWORD(wParam));
                if (oldDpi != newDpi)
                {
                    var nativeRect =
                        Marshal.PtrToStructure<NativeMethods.RECT>(lParam);
                    var suggestedRect =
                        new Rect(nativeRect.left, nativeRect.top, nativeRect.Width, nativeRect.Height);

                    hwndSource.ChangeDpi(
                        new HwndDpiChangedEventArgs(oldDpi, newDpi, suggestedRect));

                    handled = true;
                }
            }
        }

        return handled;
    }

    private bool HandleDpiChangedAfterParentMessage()
    {
        var handled = false;

        if (IsPerMonitorDpiScalingEnabled)
        {
            var oldDpi = CurrentDpiScale;
            var newDpi = GetDpiScaleForWindow(_hWnd);

            if (oldDpi != newDpi)
            {
                var hwndSource = HwndSource.FromHwnd(_hWnd);
                if (hwndSource != null)
                {
                    // During DPI change (and at other times), the parent
                    // is expected to layout the child. At this point, that layout process
                    // is expected to have been completed, and the new
                    // client rect is whatever the *current* client rect
                    // already happens to be.
                    var rcClient = SafeNativeMethods.GetClientRect(_hWnd.MakeHandleRef(this));
                    var clientRect =
                        new Rect(
                            rcClient.left,
                            rcClient.top,
                            rcClient.right - rcClient.left,
                            rcClient.bottom - rcClient.top);

                    hwndSource.ChangeDpi(new HwndDpiChangedAfterParentEventArgs(oldDpi, newDpi, clientRect));
                    handled = true;
                }
            }
        }

        return handled;
    }

    internal IntPtr HandleMessage(WindowMessage msg, IntPtr wparam, IntPtr lparam)
    {
        var result = Unhandled;

        // Handle custom messages with IDs stored in a non-const
        // field here.
        //
        // Handle all other messages with const IDs in the switch-block
        // further down.
        //
        // Note that the guard for 'IsDisposed' is further down, and
        // this if/else block is not guarded by that. Be careful of this
        // fact when adding additional custom-message handling here. So far,
        // the custom-messages being handled here seem immune to the possibility
        // of this HwndTarget having been disposed.
        if (msg == s_DisplayDevicesAvailabilityChanged)
        {
            _displayDevicesAvailable = wparam.ToInt32() != 0;
            if (_displayDevicesAvailable && _wasWmPaintProcessingDeferred)
            {
                UnsafeNativeMethods.InvalidateRect(_hWnd.MakeHandleRef(this), IntPtr.Zero, true);
                DoPaint();
            }
        }
        else if (msg == s_updateWindowSettings)
        {
            // Make sure we enable the render target if the window is visible.
            if (SafeNativeMethods.IsWindowVisible(_hWnd.MakeHandleRef(this))) UpdateWindowSettings(true);
        }
        else if (msg == s_needsRePresentOnWake)
        {
            //
            // If the session is disconnected (due to machine lock) or in a suspended power
            // state, don't invalidate the window immediately, unless
            // we're within the allowed failure window after an unlock (See member comments on
            // _lastWakeOrUnlockEvent and _allowedPresentFailureDelay for explanation).
            // Save the invalidate for when the wake/unlock does occur, so that we avoid the
            // WM_PAINT/Invalidate storm, by setting _needsRePresentOnWake.
            //
            // If we've previously received this message and we don't know that we're
            // disconnected or suspended, we may be a window that has been created since a
            // lock/disconnect occurred, and thus didn't get the message. Set the
            // _nedsRePresentOnWake flag in this case too.
            //

            var delta = DateTime.Now - _lastWakeOrUnlockEvent;
            var fWithinPresentRetryWindow = delta.TotalSeconds < _allowedPresentFailureDelay;

            // Either display devices are available, or we are in a 'don't-care' state - ie..,
            // running under a non-interactive Window Station.
            // Note that running under a non-interactive Window Station is not supported by WPF,
            // but we try to keep things working anyway.
            var displayDevicesAvailable =
                _displayDevicesAvailable || MediaContext.ShouldRenderEvenWhenNoDisplayDevicesAreAvailable;

            if (_isSessionDisconnected || _isSuspended ||
                (_hasRePresentedSinceWake && !fWithinPresentRetryWindow) ||
                !displayDevicesAvailable)
            {
                _needsRePresentOnWake = true;
            }
            else
            {
                if (!_hasRePresentedSinceWake || fWithinPresentRetryWindow)
                {
                    UnsafeNativeMethods.InvalidateRect(_hWnd.MakeHandleRef(this), IntPtr.Zero, true);
                    DoPaint();
                    _hasRePresentedSinceWake = true;
                }
            }

            return Handled;
        }


        if (IsDisposed) return result;

        switch (msg)
        {
            case WindowMessage.WM_DPICHANGED:
                result = HandleDpiChangedMessage(wparam, lparam) ? Handled : Unhandled;
                break;
            case WindowMessage.WM_DPICHANGED_AFTERPARENT:
                result = HandleDpiChangedAfterParentMessage() ? Handled : Unhandled;
                break;
            case WindowMessage.WM_NCCREATE:
                // user32!GetDpiForWindow is only supported on Windows 10 v1607 and later
                // IsPerMonitorDpiScalingEnabled tests for this indirectly
                if (IsProcessPerMonitorDpiAware == true)
                    UnsafeNativeMethods.EnableNonClientDpiScaling(NormalizeWindow(new HandleRef(this, _hWnd), false,
                        true));
                break;
            case WindowMessage.WM_ERASEBKGND:
                result = Handled; // Indicates that this message is handled.
                break;

            case WindowMessage.WM_PAINT:
                // If the current Window Station is non-interactive (i.e., NOT WinSta0)
                // then we will never find usable display devices. Normally,
                // WPF is not supported when running in a non-interactive Window
                // Station, for e.g., a typical SCM service calling into WPF UI
                // oriented API's is unsupported, and has never been tested. Some
                // applications nevertheless do this. When we notice that we are running
                // in a non-interactive Window Station, we will try to keep on rendering as best
                // as we can, ignoring the fact that actual display devices aren't
                // available in this configuration.
                if (_displayDevicesAvailable || MediaContext.ShouldRenderEvenWhenNoDisplayDevicesAreAvailable)
                {
                    _wasWmPaintProcessingDeferred = false;
                    DoPaint();
                    result = Handled;
                }
                else
                {
                    _wasWmPaintProcessingDeferred = true;
                }

                break;

            case WindowMessage.WM_SIZE:

                //
                //      When locked on downlevel, MIL stops rendering and invalidates the
                //      window causing WM_PAINT. When the window is layered and minimized
                //      before the lock, it'll never get the WM_PAINT on unlock and the MIL will
                //      never get out of the "don't render" state.
                //
                //      To work around this, we will invalidate ourselves on restore and not
                //      render while minimized.
                //

                // If the Window is in minimized state, don't do layout. otherwise, in some cases, it would
                // pollute the measure data based on the Minized window size.
                if (NativeMethods.IntPtrToInt32(wparam) != NativeMethods.SIZE_MINIMIZED)
                {
                    // Rendering sometimes does not refresh propertly,and results in
                    // rendering artifacts that look like a patchwork of black unpainted squares.
                    // This is is caused by a race condition in Windows 7 (and possibly
                    // Windows Vista, though we haven't observed the effect there).
                    // Sometimes when we restore from minimized, when we present into the newly
                    // resized window, the present silently fails, and we end up with garbage in
                    // our window buffer. This work around queues another invalidate to occur after 100ms.
                    if (_isMinimized) _restoreDT.Start();

                    _isMinimized = false;
                    DoPaint();

                    OnResize();
                }
                else
                {
                    _isMinimized = true;
                }

                break;

            case WindowMessage.WM_SETTINGCHANGE:
                if (OnSettingChange(NativeMethods.IntPtrToInt32(wparam)))
                    UnsafeNativeMethods.InvalidateRect(_hWnd.MakeHandleRef(this), IntPtr.Zero, true);
                break;

            case WindowMessage.WM_GETOBJECT:
                result = CriticalHandleWMGetobject(wparam, lparam, RootVisual, _hWnd);
                break;

            case WindowMessage.WM_WINDOWPOSCHANGING:
                OnWindowPosChanging(lparam);
                break;

            case WindowMessage.WM_WINDOWPOSCHANGED:
                OnWindowPosChanged(lparam);
                break;

            case WindowMessage.WM_SHOWWINDOW:
                var enableRenderTarget = wparam != IntPtr.Zero;
                OnShowWindow(enableRenderTarget);
                //
                //
                //      When locked on downlevel, MIL stops rendering and invalidates the
                //      window causing WM_PAINT. When the window is layered and hidden
                //      before the lock, it won't get the WM_PAINT on unlock and the MIL will
                //      never get out of the "don't render" state if the window is shown again.
                //
                //      To work around this, we will invalidate the window ourselves on Show().
                if (enableRenderTarget) DoPaint();
                break;

            case WindowMessage.WM_ENTERSIZEMOVE:
                OnEnterSizeMove();
                break;

            case WindowMessage.WM_EXITSIZEMOVE:
                OnExitSizeMove();
                break;

            case WindowMessage.WM_STYLECHANGING:
                unsafe
                {
                    var styleStruct = (NativeMethods.STYLESTRUCT*)lparam;

                    if ((int)wparam == NativeMethods.GWL_EXSTYLE)
                    {
                        if (UsesPerPixelOpacity)
                            // We need layered composition to accomplish per-pixel opacity.
                            //
                            styleStruct->styleNew |= NativeMethods.WS_EX_LAYERED;
                        else
                            // No properties that require layered composition exist.
                            // Make sure the layered bit is off.
                            //
                            // Note: this prevents an external program from making
                            // us system-layered (if we are a top-level window).
                            //
                            // If we are a child window, we still can't stop our
                            // parent from being made system-layered, and we will
                            // end up leaving visual artifacts on the screen under
                            // WindowsXP.
                            //
                            styleStruct->styleNew &= ~NativeMethods.WS_EX_LAYERED;
                    }
                }

                break;

            case WindowMessage.WM_STYLECHANGED:
                unsafe
                {
                    var updateWindowSettings = false;

                    var styleStruct = (NativeMethods.STYLESTRUCT*)lparam;

                    if ((int)wparam == NativeMethods.GWL_STYLE)
                    {
                        var oldIsChild = (styleStruct->styleOld & NativeMethods.WS_CHILD) == NativeMethods.WS_CHILD;
                        var newIsChild = (styleStruct->styleNew & NativeMethods.WS_CHILD) == NativeMethods.WS_CHILD;
                        updateWindowSettings = oldIsChild != newIsChild;
                    }
                    else
                    {
                        var oldIsRTL = (styleStruct->styleOld & NativeMethods.WS_EX_LAYOUTRTL) ==
                                       NativeMethods.WS_EX_LAYOUTRTL;
                        var newIsRTL = (styleStruct->styleNew & NativeMethods.WS_EX_LAYOUTRTL) ==
                                       NativeMethods.WS_EX_LAYOUTRTL;
                        updateWindowSettings = oldIsRTL != newIsRTL;
                    }

                    if (updateWindowSettings) UpdateWindowSettings();
                }

                break;

            //
            //      When a Fast User Switch happens, MIL gets an invalid display error when trying to
            //      render and they invalidate the window resulting in us getting a WM_PAINT. For
            //      layered windows, we get the WM_PAINT immediately which causes us to
            //      tell MIL to render and the cycle repeats. On Vista, this creates an infinite loop.
            //      Downlevel there isn't a loop, but the layered window will never update again.
            //
            //      To work around this problem, we'll make sure not to tell MIL to render when
            //      we're switched out and will render on coming back.
            //
            case WindowMessage.WM_WTSSESSION_CHANGE:
                // If this message did not originate in our workstation session, then ignore it.
                if (_sessionId.HasValue && _sessionId.Value != lparam.ToInt32()) break;
                switch (NativeMethods.IntPtrToInt32(wparam))
                {
                    // Session is disconnected. Due to:
                    // 1. Switched to a different user
                    // 2. TS logoff
                    // 3. Screen locked
                    case NativeMethods.WTS_CONSOLE_DISCONNECT:
                    case NativeMethods.WTS_REMOTE_DISCONNECT:
                    case NativeMethods.WTS_SESSION_LOCK:
                        _hasRePresentedSinceWake = false;
                        _isSessionDisconnected = true;

                        _lastWakeOrUnlockEvent = DateTime.MinValue;

                        break;

                    // Session is reconnected. See above
                    case NativeMethods.WTS_CONSOLE_CONNECT:
                    case NativeMethods.WTS_REMOTE_CONNECT:
                    case NativeMethods.WTS_SESSION_UNLOCK:
                        _isSessionDisconnected = false;
                        if (_needsRePresentOnWake || _wasWmPaintProcessingDeferred)
                        {
                            UnsafeNativeMethods.InvalidateRect(_hWnd.MakeHandleRef(this), IntPtr.Zero, true);
                            _needsRePresentOnWake = false;
                        }

                        DoPaint();

                        _lastWakeOrUnlockEvent = DateTime.Now;

                        break;
                }

                break;

            //
            //      Downlevel, if we try to present a layered window while suspended the app will crash.
            //      This has been fixed in Vista but we still need to work around it for older versions
            //      by not invalidating while suspended.
            //
            case WindowMessage.WM_POWERBROADCAST:
                switch (NativeMethods.IntPtrToInt32(wparam))
                {
                    case NativeMethods.PBT_APMSUSPEND:
                        _isSuspended = true;
                        _hasRePresentedSinceWake = false;

                        _lastWakeOrUnlockEvent = DateTime.MinValue;

                        break;

                    case NativeMethods.PBT_APMRESUMESUSPEND:
                    case NativeMethods.PBT_APMRESUMECRITICAL:
                    case NativeMethods.PBT_APMRESUMEAUTOMATIC:
                        _isSuspended = false;
                        if (_needsRePresentOnWake)
                        {
                            UnsafeNativeMethods.InvalidateRect(_hWnd.MakeHandleRef(this), IntPtr.Zero, true);
                            _needsRePresentOnWake = false;
                        }

                        DoPaint();

                        _lastWakeOrUnlockEvent = DateTime.Now;

                        break;
                }

                break;
        }

        return result;
    }

    private void OnMonitorPowerEvent(object sender, MonitorPowerEventArgs eventArgs)
    {
        OnMonitorPowerEvent(sender, eventArgs.PowerOn, true);
    }

    private void OnMonitorPowerEvent(object sender, bool powerOn, bool paintOnWake)
    {
        if (powerOn)
        {
            _isSuspended = false;
            if (paintOnWake)
            {
                if (_needsRePresentOnWake)
                {
                    UnsafeNativeMethods.InvalidateRect(_hWnd.MakeHandleRef(this), IntPtr.Zero, true);
                    _needsRePresentOnWake = false;
                }

                DoPaint();
            }

            _lastWakeOrUnlockEvent = DateTime.Now;
        }
        else
        {
            _isSuspended = true;
            _hasRePresentedSinceWake = false;

            _lastWakeOrUnlockEvent = DateTime.MinValue;
        }
    }

    private void InvalidateSelf(object s, EventArgs args)
    {
        UnsafeNativeMethods.InvalidateRect(_hWnd.MakeHandleRef(this), IntPtr.Zero, true);
        var sourceDT = (DispatcherTimer)s;
        if (sourceDT != null)
        {
            Debug.Assert(_restoreDT == sourceDT);

            sourceDT.Stop();
        }
    }

    private void DoPaint()
    {
        NativeMethods.PAINTSTRUCT ps = new();
        NativeMethods.HDC hdc;

        HandleRef handleRef = new(this, _hWnd);
        hdc.h = UnsafeNativeMethods.BeginPaint(handleRef, ref ps);
        int retval = UnsafeNativeMethods.GetWindowLong(handleRef, NativeMethods.GWL_EXSTYLE);

        NativeMethods.RECT rcPaint = new(ps.rcPaint_left, ps.rcPaint_top, ps.rcPaint_right, ps.rcPaint_bottom);

        //
        // If we get a BeginPaint with an empty rect then check
        // if this is a special layered, non-redirected window
        // which would mean we need to do a full paint when it
        // won't cause a problem.
        //
        if (rcPaint.IsEmpty
            && (retval & NativeMethods.WS_EX_LAYERED) != 0
            && !UnsafeNativeMethods.GetLayeredWindowAttributes(_hWnd.MakeHandleRef(this), IntPtr.Zero, IntPtr.Zero,
                IntPtr.Zero)
            && !_isSessionDisconnected
            && !_isMinimized
            && (!_isSuspended ||
                UnsafeNativeMethods.GetSystemMetrics(SM.REMOTESESSION) !=
                0)) // Checking if we are in a remote session works around the fact that power
            // notifications for the server monitor are being broad-casted when the
            // machine is in a non-local TS session.
            rcPaint = new NativeMethods.RECT(
                0,
                0,
                _hwndClientRectInScreenCoords.right - _hwndClientRectInScreenCoords.left,
                _hwndClientRectInScreenCoords.bottom - _hwndClientRectInScreenCoords.top);

        AdjustForRightToLeft(ref rcPaint, handleRef);

        if (!rcPaint.IsEmpty) InvalidateRect(rcPaint);

        UnsafeNativeMethods.EndPaint(_hWnd.MakeHandleRef(this), ref ps);
    }

    internal AutomationPeer EnsureAutomationPeer(Visual root)
    {
        return EnsureAutomationPeer(root, _hWnd);
    }

    internal static AutomationPeer EnsureAutomationPeer(Visual root, IntPtr handle)
    {
        AutomationPeer peer = null;

        if (root.CheckFlagsAnd(VisualFlags.IsUIElement))
        {
            var uiroot = (UIElement)root;

            peer = UIElementAutomationPeer.CreatePeerForElement(uiroot);

            //there is no specific peer for this UIElement, create a generic root
            peer ??= uiroot.CreateGenericRootAutomationPeer();

            peer?.Hwnd = handle;
        }

        // This can happen if the root visual is not UIElement. In this case,
        // attempt to find one in the visual tree.
        peer ??= UIElementAutomationPeer.GetRootAutomationPeer(root, handle);

        peer?.AddToAutomationEventList();

        return peer;
    }

    private static IntPtr CriticalHandleWMGetobject(IntPtr wparam, IntPtr lparam, Visual root, IntPtr handle)
    {
        try
        {
            if (root == null)
                // Valid case, but need to handle separately. For now, return 0 to avoid exceptions
                // in referencing this later on. Real solution is more complex, see WindowsClient#873800.
                return IntPtr.Zero;

            var peer = EnsureAutomationPeer(root, handle);
            if (peer == null) return IntPtr.Zero;

            // get the element proxy
            // it's ok to pass the same peer as reference connected peer here because
            // it's guaranteed to be a connected one (it's initialized as root already)
            IRawElementProviderSimple el = ElementProxy.StaticWrap(peer, peer);

            return AutomationInteropProvider.ReturnRawElementProvider(handle, wparam, lparam, el);
        }
        catch (Exception e)
        {
            if (CriticalExceptions.IsCriticalException(e)) throw;

            return new IntPtr(Marshal.GetHRForException(e));
        }
    }

    internal void AdjustForRightToLeft(ref NativeMethods.RECT rc, HandleRef handleRef)
    {
        var windowStyle = SafeNativeMethods.GetWindowStyle(handleRef, true);

        if ((windowStyle & NativeMethods.WS_EX_LAYOUTRTL) == NativeMethods.WS_EX_LAYOUTRTL)
        {
            NativeMethods.RECT rcClient = new();
            SafeNativeMethods.GetClientRect(handleRef, ref rcClient);

            var width = rc.right - rc.left; // preserve width
            rc.right = rcClient.right -
                       rc.left; // set right of rect to be as far from right of window as left of rect was from left of window
            rc.left = rc.right - width; // restore width by adjusting left and preserving right
        }
    }

    private bool OnSettingChange(int firstParam)
    {
        if (firstParam is NativeMethods.SPI_SETFONTSMOOTHING or
            NativeMethods.SPI_SETFONTSMOOTHINGTYPE or
            NativeMethods.SPI_SETFONTSMOOTHINGCONTRAST or
            NativeMethods.SPI_SETFONTSMOOTHINGORIENTATION or
            NativeMethods.SPI_SETDISPLAYPIXELSTRUCTURE or
            NativeMethods.SPI_SETDISPLAYGAMMA or
            NativeMethods.SPI_SETDISPLAYCLEARTYPELEVEL or
            NativeMethods.SPI_SETDISPLAYTEXTCONTRASTLEVEL
           )
        {
            HRESULT.Check(MILUpdateSystemParametersInfo.Update());
            return true;
        }

        return false;
    }

    private void InvalidateRect(NativeMethods.RECT rcDirty)
    {
        var channelSet = MediaContext.From(Dispatcher).GetChannels();
        var channel = channelSet.Channel;
        var outOfBandChannel = channelSet.OutOfBandChannel;

        // handle InvalidateRect requests only if we have uce resources.
        if (_compositionTarget.IsOnChannel(channel))
            //
            // Send a message with the invalid region to the compositor. We create a little batch to send this
            // out of order.
            //
            DUCE.CompositionTarget.Invalidate(
                _compositionTarget.GetHandle(outOfBandChannel),
                ref rcDirty,
                outOfBandChannel);
    }

    private void OnResize()
    {
#if DEBUG
        MediaTrace.HwndTarget.Trace("OnResize");
#endif

        // handle OnResize requests only if we have uce resources.
        if (_compositionTarget.IsOnAnyChannel)
        {
            var mctx = MediaContext.From(Dispatcher);

            //
            // Let the render target know that window size has changed.
            //

            UpdateWindowSettings();

            //
            // Push client size chnage to the visual target.
            //
            Rect clientRect = new(
                0,
                0,
                (float)Math.Ceiling((double)(_hwndClientRectInScreenCoords.right - _hwndClientRectInScreenCoords.left)),
                (float)Math.Ceiling((double)(_hwndClientRectInScreenCoords.bottom -
                                             _hwndClientRectInScreenCoords.top)));

            StateChangedCallback(
                new object[] { HostStateFlags.ClipBounds, null, clientRect });

            mctx.Resize(this);

            int style = UnsafeNativeMethods.GetWindowLong(_hWnd.MakeHandleRef(this), NativeMethods.GWL_STYLE);
            if (_userInputResize || _usesPerPixelOpacity ||
                ((style & NativeMethods.WS_CHILD) != 0 && Utilities.IsCompositionEnabled))
                //
                // To ensure that the client area and the non-client area resize
                // together, we need to wait, on resize, for the composition
                // engine to present the resized frame. The call to CompleteRender
                // blocks until that happens.
                //
                // When the user isn't resizing, the disconnect between client
                // and non-client isn't as noticeable so we will err on the side
                // of performance for multi-hwnd apps like Visual Studio.
                //
                // We think syncing is always necessary for layered windows.
                //
                // For child windows we also need to sync to work-around some DWM issues (see , #782372).
                //
                mctx.CompleteRender();
        }
    }


    private void UpdateWindowAndClientCoordinates()
    {
        var hWnd = _hWnd.MakeHandleRef(this);

        // Update the window rect
        SafeNativeMethods.GetWindowRect(hWnd, ref _hwndWindowRectInScreenCoords);

        // Get the client rect
        NativeMethods.RECT rcClient = new();
        SafeNativeMethods.GetClientRect(hWnd, ref rcClient);

        // Convert the client rect to screen coordinates, adjusting for RTL
        NativeMethods.POINT ptClientTopLeft = new(rcClient.left, rcClient.top);
        UnsafeNativeMethods.ClientToScreen(hWnd, ref ptClientTopLeft);

        NativeMethods.POINT ptClientBottomRight = new(rcClient.right, rcClient.bottom);
        UnsafeNativeMethods.ClientToScreen(hWnd, ref ptClientBottomRight);

        if (ptClientBottomRight.x >= ptClientTopLeft.x)
        {
            _hwndClientRectInScreenCoords.left = ptClientTopLeft.x;
            _hwndClientRectInScreenCoords.right = ptClientBottomRight.x;
        }
        else
        {
            // RTL windows will cause the right edge to be on the left...
            _hwndClientRectInScreenCoords.left = ptClientBottomRight.x;
            _hwndClientRectInScreenCoords.right = ptClientTopLeft.x;
        }

        if (ptClientBottomRight.y >= ptClientTopLeft.y)
        {
            _hwndClientRectInScreenCoords.top = ptClientTopLeft.y;
            _hwndClientRectInScreenCoords.bottom = ptClientBottomRight.y;
        }
        else
        {
            // RTL windows will cause the right edge to be on the left...
            // This doesn't affect top/bottom, but the code should be symmetrical.
            _hwndClientRectInScreenCoords.top = ptClientBottomRight.y;
            _hwndClientRectInScreenCoords.bottom = ptClientTopLeft.y;
        }

        // Need to assert that _hwndClientRectInScreenCoords == _hwndWindowRectInScreenCoords
        // when UsesPerPixelOpacity is true
    }

    private void UpdateWorldTransform(DpiScale2 dpiScale)
    {
        // Occasionally, the world transform can be more than
        // a simple DpiScale based transform. This can happen if an
        // HWND is :
        // (a) a child or a popup
        // (b) The hosting behavior of the window is DPI_HOSTING_BEHAVIOR_MIXED
        // If these are true, then we will walk the HWND's all the way up and
        // multiply the DPI scale factors to create the world transform.

        _worldTransform = new MatrixTransform(new Matrix(
            dpiScale.DpiScaleX, 0,
            0, dpiScale.DpiScaleY,
            0, 0));

        // Push the transform to render thread.
        var channelSet = MediaContext.From(Dispatcher).GetChannels();
        var channel = channelSet.Channel;

        var hWorldTransform = ((DUCE.IResource)_worldTransform).AddRefOnChannel(channel);

        DUCE.CompositionNode.SetTransform(
            _contentRoot.GetHandle(channel),
            hWorldTransform,
            channel);
    }

    private void PropagateDpiChangeToRootVisual(DpiScale2 oldDpi, DpiScale2 newDpi)
    {
        // Update the static array that stores the actual DpiScales.
        // output is the index that will be set to the visual flags.
        var dpiFlags = DpiUtil.UpdateDpiScalesAndGetIndex(newDpi.PixelsPerInchX, newDpi.PixelsPerInchY);

        if (RootVisual != null)
            // Propagate the visual flags from the RootVisual.
            RecursiveUpdateDpiFlagAndInvalidateMeasure(RootVisual,
                new DpiRecursiveChangeArgs(dpiFlags, oldDpi, newDpi));
    }

    private void NotifyListenersOfWorldTransformAndClipBoundsChanged()
    {
        var clipBounds = new Rect(
            0,
            0,
            _hwndClientRectInScreenCoords.right - _hwndClientRectInScreenCoords.left,
            _hwndClientRectInScreenCoords.bottom - _hwndClientRectInScreenCoords.top);

        StateChangedCallback(
            new object[]
            {
                HostStateFlags.WorldTransform |
                HostStateFlags.ClipBounds,
                _worldTransform.Matrix,
                clipBounds
            });
    }

    internal void OnDpiChanged(HwndDpiChangedEventArgs e)
    {
        var oldDpi = CurrentDpiScale;
        var newDpi = new DpiScale2(e.NewDpi);
        CurrentDpiScale = newDpi;

        UpdateWorldTransform(newDpi);
        PropagateDpiChangeToRootVisual(oldDpi, newDpi);
        NotifyListenersOfWorldTransformAndClipBoundsChanged();
        NotifyRendererOfDpiChange(false);

        // Set the new window size.
        UnsafeNativeMethods.SetWindowPos(
            _hWnd.MakeHandleRef(this),
            new HandleRef(null, IntPtr.Zero), // HWND_TOP
            (int)e.SuggestedRect.Left, (int)e.SuggestedRect.Top, (int)e.SuggestedRect.Width,
            (int)e.SuggestedRect.Height,
            NativeMethods.SWP_NOZORDER | NativeMethods.SWP_ASYNCWINDOWPOS);
    }

    internal void OnDpiChangedAfterParent(HwndDpiChangedAfterParentEventArgs e)
    {
        var oldDpi = CurrentDpiScale;
        var newDpi = new DpiScale2(e.NewDpi);
        CurrentDpiScale = newDpi;

        UpdateWorldTransform(newDpi);
        PropagateDpiChangeToRootVisual(oldDpi, newDpi);
        NotifyListenersOfWorldTransformAndClipBoundsChanged();
        NotifyRendererOfDpiChange(true);

        // Update the window position
        UnsafeNativeMethods.SetWindowPos(
            _hWnd.MakeHandleRef(this),
            new HandleRef(null, IntPtr.Zero), // HWND_TOP
            (int)e.SuggestedRect.Left, (int)e.SuggestedRect.Top, (int)e.SuggestedRect.Width,
            (int)e.SuggestedRect.Height,
            NativeMethods.SWP_NOZORDER | NativeMethods.SWP_NOACTIVATE);

        // Invalidates and repaints the client area
        UnsafeNativeMethods.InvalidateRect(new HandleRef(this, _hWnd), IntPtr.Zero, true);
        DoPaint();
    }

    private void NotifyRendererOfDpiChange(bool afterParent)
    {
        var channelSet = MediaContext.From(Dispatcher).GetChannels();
        var channel = channelSet.Channel;

        DUCE.CompositionTarget.ProcessDpiChanged(
            _compositionTarget.GetHandle(channel),
            CurrentDpiScale,
            afterParent,
            channel);
    }

    private void RecursiveUpdateDpiFlagAndInvalidateMeasure(DependencyObject d, DpiRecursiveChangeArgs args)
    {
        var childrenCount = VisualTreeHelper.GetChildrenCount(d);
        for (var i = 0; i < childrenCount; i++)
        {
            var child = VisualTreeHelper.GetChild(d, i);
            if (child != null) RecursiveUpdateDpiFlagAndInvalidateMeasure(child, args);
        }

        if (d is Visual visual)
        {
            visual.SetDpiScaleVisualFlags(args);
            var element = d as UIElement;
            element?.InvalidateMeasure();
        }
    }

    private void OnWindowPosChanging(IntPtr lParam)
    {
        _windowPosChanging = true;

        UpdateWindowPos(lParam);
    }

    private void OnWindowPosChanged(IntPtr lParam)
    {
        _windowPosChanging = false;

        UpdateWindowPos(lParam);
    }

    private void UpdateWindowPos(IntPtr lParam)
    {
        //
        // We need to update the window settings used by the render thread when
        // 1) The size or position of the render target needs to change
        // 2) The render target needs to be enabled or disabled.
        //
        // Further, we need to synchronize the render thread during sizing operations.
        // This is because some APIs that the render thread uses (such as
        // UpdateLayeredWindow) have the unintended side-effect of also changing the
        // window size.  We can't let the render thread and the UI thread fight
        // over setting the window size.
        //
        // Generally, Windows sends our window to messages that bracket the size
        // operation:
        // 1) WM_WINDOWPOSCHANGING
        //    Here we synchronize with the render thread, and ask the render thread
        //    to not render to this window for a while.
        // 2) WM_WINDOWPOSCHANGED
        //    This is after the window size has actually been changed, so we tell
        //    the render thread that it can render to the window again.
        //
        // However, there are complications.  Sometimes Windows will send a
        // WM_WINDOWPOSCHANGING without sending a WM_WINDOWPOSCHANGED.  This happens
        // when the window size is not really going to change.  Also note that
        // more than just size/position information is provided by these messages.
        // We'll get these messages when nothing but the z-order changes for instance.
        //


        //
        // The first order of business is to determine if the render target
        // size or position changed.  If so, we need to pass this information to
        // the render thread.
        //
        var windowPos = Marshal.PtrToStructure<NativeMethods.WINDOWPOS>(lParam);
        var isMove = (windowPos.flags & NativeMethods.SWP_NOMOVE) == 0;
        var isSize = (windowPos.flags & NativeMethods.SWP_NOSIZE) == 0;
        var positionChanged = isMove || isSize;
        if (positionChanged)
        {
            //
            // We have found that sometimes we get told that the size or position
            // of the window has changed, when it really hasn't.  So we double
            // check here.  This is critical because we won't be given a
            // WM_WINDOWPOSCHANGED unless the size or position really had changed.
            //
            if (!isMove)
                // This is just to avoid any possible integer overflow problems.
                windowPos.x = windowPos.y = 0;
            if (!isSize)
                // This is just to avoid any possible integer overflow problems.
                windowPos.cx = windowPos.cy = 0;

            //
            // WINDOWPOS stores the window coordinates relative to its parent.
            // If the parent is NULL, then these are already screen coordinates.
            // Otherwise, we need to convert to screen coordinates.
            //
            NativeMethods.RECT windowRectInScreenCoords = new(windowPos.x, windowPos.y, windowPos.x + windowPos.cx,
                windowPos.y + windowPos.cy);
            IntPtr hwndParent = UnsafeNativeMethods.GetParent(new HandleRef(null, windowPos.hwnd));
            if (hwndParent != IntPtr.Zero)
                SafeSecurityHelper.TransformLocalRectToScreen(new HandleRef(null, hwndParent),
                    ref windowRectInScreenCoords);

            if (!isMove)
            {
                // We weren't actually moving, so the WINDOWPOS structure
                // did not contain valid (x,y) information.  Just use our
                // old values.
                var width = windowRectInScreenCoords.right - windowRectInScreenCoords.left;
                var height = windowRectInScreenCoords.bottom - windowRectInScreenCoords.top;
                windowRectInScreenCoords.left = _hwndWindowRectInScreenCoords.left;
                windowRectInScreenCoords.right = windowRectInScreenCoords.left + width;
                windowRectInScreenCoords.top = _hwndWindowRectInScreenCoords.top;
                windowRectInScreenCoords.bottom = windowRectInScreenCoords.top + height;
            }

            if (!isSize)
            {
                // We weren't actually sizing, so the WINDOWPOS structure
                // did not contain valid (cx,cy) information.  Just use our
                // old values.
                var width = _hwndWindowRectInScreenCoords.right - _hwndWindowRectInScreenCoords.left;
                var height = _hwndWindowRectInScreenCoords.bottom - _hwndWindowRectInScreenCoords.top;

                windowRectInScreenCoords.right = windowRectInScreenCoords.left + width;
                windowRectInScreenCoords.bottom = windowRectInScreenCoords.top + height;
            }

            positionChanged = _hwndWindowRectInScreenCoords.left != windowRectInScreenCoords.left
                              || _hwndWindowRectInScreenCoords.top != windowRectInScreenCoords.top
                              || _hwndWindowRectInScreenCoords.right != windowRectInScreenCoords.right
                              || _hwndWindowRectInScreenCoords.bottom != windowRectInScreenCoords.bottom;
        }


        //
        // The second order of business is to determine whether or not the render
        // target should be enabled.  If we are disabling the render target, then
        // we need to synchronize with the render thread.  Basically,
        // a WM_WINDOWPOSCHANGED always enables the render target it the window is
        // visible.  And a WM_WINDOWPOSCHANGING will disable the render target
        // unless it is not really a size/move, in which case we will not be sent
        // a WM_WINDOWPOSCHANGED, so we can't disable the render target.
        //
        var enableRenderTarget = SafeNativeMethods.IsWindowVisible(_hWnd.MakeHandleRef(this));
        if (enableRenderTarget)
            if (_windowPosChanging && positionChanged)
                enableRenderTarget = false;


        if (positionChanged || enableRenderTarget != _isRenderTargetEnabled) UpdateWindowSettings(enableRenderTarget);
    }

    private bool _windowPosChanging;

    private void OnShowWindow(bool enableRenderTarget)
    {
        if (enableRenderTarget != _isRenderTargetEnabled) UpdateWindowSettings(enableRenderTarget);
    }


    private static PROCESS_DPI_AWARENESS? ProcessDpiAwareness { get; set; }

    private static PROCESS_DPI_AWARENESS? AppManifestProcessDpiAwareness { get; set; }


    private DpiAwarenessContextValue DpiAwarenessContext { get; set; }

    internal DpiScale2 CurrentDpiScale { get; private set; }

    internal static bool IsPerMonitorDpiScalingSupportedOnCurrentPlatform => OSVersionHelper.IsOsWindows10RS1OrGreater;

    internal static bool IsPerMonitorDpiScalingEnabled =>
        !CoreAppContextSwitches.DoNotScaleForDpiChanges &&
        IsPerMonitorDpiScalingSupportedOnCurrentPlatform;

    internal static bool? IsProcessPerMonitorDpiAware
    {
        get
        {
            if (ProcessDpiAwareness.HasValue)
                return ProcessDpiAwareness.Value == PROCESS_DPI_AWARENESS.PROCESS_PER_MONITOR_DPI_AWARE;

            return null;
        }
    }

    internal static bool? IsProcessSystemAware
    {
        get
        {
            if (ProcessDpiAwareness.HasValue)
                return ProcessDpiAwareness.Value == PROCESS_DPI_AWARENESS.PROCESS_SYSTEM_DPI_AWARE;

            return null;
        }
    }

    internal static bool? IsProcessUnaware
    {
        get
        {
            if (ProcessDpiAwareness.HasValue)
                return ProcessDpiAwareness.Value == PROCESS_DPI_AWARENESS.PROCESS_DPI_UNAWARE;

            return null;
        }
    }

    internal bool IsWindowPerMonitorDpiAware =>
        DpiAwarenessContext is DpiAwarenessContextValue.PerMonitorAware or
            DpiAwarenessContextValue.PerMonitorAwareVersion2;


    private void OnEnterSizeMove()
    {
        _userInputResize = true;
    }

    private void OnExitSizeMove()
    {
        if (_windowPosChanging)
        {
            _windowPosChanging = false;
            UpdateWindowSettings(true);
        }

        _userInputResize = false;
    }

    private void UpdateWindowSettings()
    {
        UpdateWindowSettings(_isRenderTargetEnabled, null);
    }

    private void UpdateWindowSettings(bool enableRenderTarget)
    {
        UpdateWindowSettings(enableRenderTarget, null);
    }

    private void UpdateWindowSettings(bool enableRenderTarget, DUCE.ChannelSet? channelSet)
    {
        var mctx = MediaContext.From(Dispatcher);

        // It's possible that this method could be called multiple times in a row
        // with the same enableRenderTarget value and we'd like to minimize the
        // number of flushes on the OOB channel by only flushing when transitioning
        // rather than ever time we get a disable.
        var firstTimeRenderTargetDisabled = false;
        var firstTimeRenderTargetEnabled = false;
        if (_isRenderTargetEnabled != enableRenderTarget)
        {
            _isRenderTargetEnabled = enableRenderTarget;
            firstTimeRenderTargetDisabled = !enableRenderTarget;
            firstTimeRenderTargetEnabled = enableRenderTarget;

            // Basic idea: the render thread and the UI thread have a
            // race condition when the UI thread wants to modify
            // HWND data and the render thread is using it.  The render
            // thread can paint garbage on the screen, and it can also
            // cause the old data to be set again (ULW issue, hence ULWEx).
            //
            // So we tell the render thread to stop rendering and then we
            // wait for them to stop when disabling the render target by
            // issuing the UpdateWindowSettings command synchronously on
            // an out-of-band channel.
        }


        // if we are disconnected we are done.
        if (!_compositionTarget.IsOnAnyChannel) return;

        //
        // Calculate the client rectangle in screen coordinates.
        //

        UpdateWindowAndClientCoordinates();

        int style = UnsafeNativeMethods.GetWindowLong(_hWnd.MakeHandleRef(this), NativeMethods.GWL_STYLE);
        int exStyle = UnsafeNativeMethods.GetWindowLong(_hWnd.MakeHandleRef(this), NativeMethods.GWL_EXSTYLE);

        var isLayered = (exStyle & NativeMethods.WS_EX_LAYERED) != 0;

        var isChild = (style & NativeMethods.WS_CHILD) != 0;
        var isRTL = (exStyle & NativeMethods.WS_EX_LAYOUTRTL) != 0;

        var width = _hwndClientRectInScreenCoords.right - _hwndClientRectInScreenCoords.left;
        var height = _hwndClientRectInScreenCoords.bottom - _hwndClientRectInScreenCoords.top;

        var flags = MILTransparencyFlags.Opaque;
        // if (!DoubleUtil.AreClose(_opacity, 1.0))
        // {
        //     flags |= MILTransparencyFlags.ConstantAlpha;
        // }

        // if (_colorKey.HasValue)
        // {
        //     flags |= MILTransparencyFlags.ColorKey;
        // }

        if (_usesPerPixelOpacity) flags |= MILTransparencyFlags.PerPixelAlpha;

        if (!isLayered && flags != MILTransparencyFlags.Opaque)
        {
            // The window is not layered, but it should be -- set the layered flag.
            UnsafeNativeMethods.SetWindowLong(_hWnd.MakeHandleRef(this), NativeMethods.GWL_EXSTYLE,
                new IntPtr(exStyle | NativeMethods.WS_EX_LAYERED));
        }
        else if (isLayered && flags == MILTransparencyFlags.Opaque)
        {
            // The window is layered but should not be -- unset the layered flag.
            UnsafeNativeMethods.SetWindowLong(_hWnd.MakeHandleRef(this), NativeMethods.GWL_EXSTYLE,
                new IntPtr(exStyle & ~NativeMethods.WS_EX_LAYERED));
        }
        else if (isLayered && flags != MILTransparencyFlags.Opaque && _isRenderTargetEnabled &&
                 (width == 0 || height == 0))
        {
            // The window is already layered, and it should be.  But we are enabling a window
            // that is has a 0-size dimension.  This may cause us to leave the last sprite
            // on the screen.  The best way to get rid of this is to just make the entire
            // sprite transparent.

            NativeMethods.BLENDFUNCTION blend = new()
            {
                BlendOp = NativeMethods.AC_SRC_OVER,
                SourceConstantAlpha = 0 // transparent
            };
            unsafe
            {
                UnsafeNativeMethods.UpdateLayeredWindow(_hWnd.h, IntPtr.Zero, null, null, IntPtr.Zero, null, 0,
                    ref blend, NativeMethods.ULW_ALPHA);
            }
        }

        isLayered = flags != MILTransparencyFlags.Opaque;

        channelSet ??= mctx.GetChannels();

        // If this is the first time going from disabled -> enabled, flush
        // the out of band to make sure all disable packets have been
        // processed before sending the enable later below. Otherwise,
        // the enable could be ignored if the disable cookie doesn't match
        var outOfBandChannel = channelSet.Value.OutOfBandChannel;
        if (firstTimeRenderTargetEnabled)
        {
            outOfBandChannel.Commit();
            outOfBandChannel.SyncFlush();
        }

        // Every UpdateWindowSettings command that disables the render target is
        // assigned a new cookie.  Every UpdateWindowSettings command that enables
        // the render target uses the most recent cookie.  This allows the
        // compositor to ignore UpdateWindowSettings(enable) commands that come
        // out of order due to us disabling out-of-band and enabling in-band.
        if (!_isRenderTargetEnabled) _disableCookie++;

        //
        // When enabling the render target, stay in-band.  This allows any
        // client-side rendering instructions to be included in the same packet.
        // Otherwise pass in the OutOfBand handle.
        //
        var channel = channelSet.Value.Channel;
        DUCE.CompositionTarget.UpdateWindowSettings(
            _isRenderTargetEnabled
                ? _compositionTarget.GetHandle(channel)
                : _compositionTarget.GetHandle(outOfBandChannel),
            _hwndClientRectInScreenCoords,
            Colors.Transparent, // _colorKey.GetValueOrDefault(Colors.Black),
            1.0f, // (float)_opacity,
            isLayered
                ? _usesPerPixelOpacity
                    ? MILWindowLayerType.ApplicationManagedLayer
                    : MILWindowLayerType.SystemManagedLayer
                : MILWindowLayerType.NotLayered,
            flags,
            isChild,
            isRTL,
            _isRenderTargetEnabled,
            _disableCookie,
            _isRenderTargetEnabled ? channel : outOfBandChannel);

        if (_isRenderTargetEnabled)
        {
            //
            // Re-render the visual tree.
            //

            mctx.PostRender();
        }
        else
        {
            if (firstTimeRenderTargetDisabled)
            {
                outOfBandChannel.CloseBatch();
                outOfBandChannel.Commit();

                //
                // Wait for the command to be processed -- sync flush will take care
                // of that while being safe w.r.t. zombie partitions.
                //

                outOfBandChannel.SyncFlush();
            }

            // If we disabled the render target, we run the risk of leaving it disabled.
            // One such example is when a window is programatically sized, but then
            // GetMinMaxInfo denies the change.  We do not receive any message that would
            // allow us to re-enable the render targer.  To cover these odd cases, we
            // post ourselves a message to possible re-enable the render target when
            // we are done with the current message processing.
            UnsafeNativeMethods.PostMessage(new HandleRef(this, _hWnd), s_updateWindowSettings, IntPtr.Zero,
                IntPtr.Zero);
        }
    }

    public override Visual RootVisual
    {
        set
        {
            base.RootVisual = value;

            if (value != null)
            {
                // Update the static array that stores the actual DpiScales.
                // output is the index that will be set to the visual flags.
                if (IsProcessPerMonitorDpiAware == true)
                {
                    var dpiFlags = DpiUtil.UpdateDpiScalesAndGetIndex(CurrentDpiScale.PixelsPerInchX,
                        CurrentDpiScale.PixelsPerInchY);
                    DpiScale newDpiScale = new(UIElement.DpiScaleXValues[dpiFlags.Index],
                        UIElement.DpiScaleYValues[dpiFlags.Index]);
                    RootVisual.RecursiveSetDpiScaleVisualFlags(new DpiRecursiveChangeArgs(dpiFlags, RootVisual.GetDpi(),
                        newDpiScale));
                }

                // UIAutomation listens for the EventObjectUIFragmentCreate WinEvent to
                // understand when UI that natively implements UIAutomation comes up

                // Need to figure out how to handle when _rootVisual is replaced above (is there some
                // event when this happens?); MS.Internal.Automation.NativeEventListener may have a context
                // monitor that is holding onto the old _rootVisual and that would need to be cleaned up.
                // Do we treat swapping in a new root as a new app?  Need to understand when this could happen.
                UnsafeNativeMethods.NotifyWinEvent(UnsafeNativeMethods.EventObjectUIFragmentCreate,
                    _hWnd.MakeHandleRef(this), 0, 0);
            }
        }
    }

    public override Matrix TransformToDevice
    {
        get
        {
            VerifyAPIReadOnly();
            var m = Matrix.Identity;
            m.Scale(CurrentDpiScale.DpiScaleX, CurrentDpiScale.DpiScaleY);
            return m;
        }
    }

    public override Matrix TransformFromDevice
    {
        get
        {
            VerifyAPIReadOnly();
            var m = Matrix.Identity;
            m.Scale(1.0f / CurrentDpiScale.DpiScaleX, 1.0f / CurrentDpiScale.DpiScaleY);
            return m;
        }
    }

    public Color BackgroundColor
    {
        get
        {
            VerifyAPIReadOnly();

            return _backgroundColor;
        }
        set
        {
            VerifyAPIReadWrite();

            if (_backgroundColor != value)
            {
                _backgroundColor = value;
                var mctx = MediaContext.From(Dispatcher);

                var channelSet = mctx.GetChannels();
                var channel = channelSet.Channel;
                if (channel == null)
                {
                    // MediaContext is in disconnected state, so we will send
                    // the clear color when CreateUCEResources gets called
                    Debug.Assert(!_compositionTarget.IsOnChannel(channel));
                }
                else
                {
                    DUCE.CompositionTarget.SetClearColor(
                        _compositionTarget.GetHandle(channel),
                        _backgroundColor,
                        channel);
                    mctx.PostRender();
                }
            }
        }
    }

    // /// <summary>
    // ///     Specifies the color to display as transparent.
    // /// </summary>
    // /// <remarks>
    // ///     Use null to indicate that no color should be transparent.
    // /// </remarks>
    // public Nullable<Color> ColorKey
    // {
    //     get
    //     {
    //         VerifyAPIReadOnly();
    //
    //         return _colorKey;
    //     }
    //
    //     set
    //     {
    //         VerifyAPIReadWrite();
    //
    //         if(_colorKey != value)
    //         {
    //             _colorKey = value;
    //
    //             UpdateWindowSettings();
    //         }
    //     }
    // }

    // /// <summary>
    // ///     Specifies the constant opacity to apply to the window.
    // /// </summary>
    // /// <remarks>
    // ///     The valid values range from [0..1].  Values outside of this range are clamped.
    // /// </remarks>
    // public double Opacity
    // {
    //     get
    //     {
    //         VerifyAPIReadOnly();
    //
    //         return _opacity;
    //     }
    //
    //     set
    //     {
    //         VerifyAPIReadWrite();
    //
    //         if(value < 0.0) value = 0.0;
    //         if(value > 1.0) value = 1.0;
    //
    //         if(!MS.Internal.DoubleUtil.AreClose(value, _opacity))
    //         {
    //             _opacity = value;
    //
    //             UpdateWindowSettings();
    //         }
    //     }
    // }

    public bool UsesPerPixelOpacity
    {
        get
        {
            VerifyAPIReadOnly();

            return _usesPerPixelOpacity;
        }

        internal set
        {
            VerifyAPIReadWrite();

            if (_usesPerPixelOpacity != value)
            {
                _usesPerPixelOpacity = value;

                UpdateWindowSettings();
            }
        }
    }


    [ThreadStatic] private static NotificationWindowHelper _notificationWindowHelper;

    private void EnsureNotificationWindow()
    {
        _notificationWindowHelper ??= new NotificationWindowHelper();
    }

    private class MonitorPowerEventArgs : EventArgs
    {
        public MonitorPowerEventArgs(bool powerOn)
        {
            PowerOn = powerOn;
        }

        public bool PowerOn { get; }
    }

    private class NotificationWindowHelper : IDisposable
    {
        private readonly HwndWrapperHook _notificationHook; // The hwnd hook to listen to window messages

        private IntPtr _hPowerNotify;

        private int _hwndTargetCount;
        private bool _monitorOn = true;

        private HwndWrapper _notificationHwnd; // The hwnd used to listen system wide messages


        public NotificationWindowHelper()
        {
            // Check for Vista or newer is needed for RegisterPowerSettingNotification.
            // This check needs to rescoped to the said method call, if other
            // notifications are implemented.
            if (Utilities.IsOSVistaOrNewer)
            {
                // _notificationHook needs to be member variable otherwise
                // it is GC'ed and we don't get messages from HwndWrapper
                // (HwndWrapper keeps a WeakReference to the hook)

                _notificationHook = NotificationFilterMessage;
                HwndWrapperHook[] wrapperHooks = [_notificationHook];

                _notificationHwnd = new HwndWrapper(
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    "",
                    IntPtr.Zero,
                    wrapperHooks);

                var monitorGuid = NativeMethods.GUID_MONITOR_POWER_ON;
                unsafe
                {
                    _hPowerNotify =
                        UnsafeNativeMethods.RegisterPowerSettingNotification(_notificationHwnd.Handle, &monitorGuid, 0);
                }
            }
        }

        public void Dispose()
        {
            if (_hPowerNotify != IntPtr.Zero)
            {
                UnsafeNativeMethods.UnregisterPowerSettingNotification(_hPowerNotify);
                _hPowerNotify = IntPtr.Zero;
            }

            // Remove any attached event handlers.
            MonitorPowerEvent = null;

            _hwndTargetCount = 0;
            _notificationHwnd?.Dispose();
            _notificationHwnd = null;
        }

        public event EventHandler<MonitorPowerEventArgs> MonitorPowerEvent;

        public void AttachHwndTarget(HwndTarget hwndTarget)
        {
            Debug.Assert(hwndTarget != null);
            MonitorPowerEvent += hwndTarget.OnMonitorPowerEvent;
            if (_hwndTargetCount > 0)
                // Every hwnd which registers to listen PBT_POWERSETTINGCHANGE
                // gets the message atleast once so as to set the appropriate
                // state. This call to the event handler simulates similar
                // behavior. It is too early for the hwnd to paint, hence
                // pass paintOnWake=false assuming that it will soon get
                // a WM_PAINT message.
                hwndTarget.OnMonitorPowerEvent(null, _monitorOn, false);
            _hwndTargetCount++;
        }

        public bool DetachHwndTarget(HwndTarget hwndTarget)
        {
            Debug.Assert(hwndTarget != null);
            MonitorPowerEvent -= hwndTarget.OnMonitorPowerEvent;
            _hwndTargetCount--;
            Debug.Assert(_hwndTargetCount >= 0);
            return _hwndTargetCount == 0;
        }

        private IntPtr NotificationFilterMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            var retInt = IntPtr.Zero;
            switch ((WindowMessage)msg)
            {
                case WindowMessage.WM_POWERBROADCAST:
                    switch (NativeMethods.IntPtrToInt32(wParam))
                    {
                        case NativeMethods.PBT_POWERSETTINGCHANGE:
                            // PBT_POWERSETTINGCHANGE logic is implemented as a thread singleton
                            // instead of application singleton so as to avoid race between
                            // notification hwnd's PBT_POWERSETTINGCHANGE and other thread
                            // hwnd's WM_PAINT.
                            unsafe
                            {
                                var powerBroadcastSetting = (NativeMethods.POWERBROADCAST_SETTING*)lParam;
                                if ((*powerBroadcastSetting).PowerSetting == NativeMethods.GUID_MONITOR_POWER_ON)
                                {
                                    if ((*powerBroadcastSetting).Data == 0)
                                        // Monitor is off
                                        _monitorOn = false;
                                    else
                                        // Monitor is on
                                        _monitorOn = true;
                                    if (MonitorPowerEvent != null)
                                        MonitorPowerEvent(null, new MonitorPowerEventArgs(_monitorOn));
                                }
                            }

                            break;
                    }

                    break;
                default:
                    handled = false;
                    break;
            }

            return retInt;
        }
    }
}