// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Input.StylusPointer;
using System.Windows.Input.StylusWisp;
using System.Windows.Input.Tracing;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.Interop;
using MS.Win32;
// for RegistryKey class
// for *NativeMethods


namespace System.Windows.Input;

internal abstract class StylusLogic : DispatcherObject
{
    private const int FlickCommandMask = 0x001F;


    private const string WispKeyAssert = @"HKEY_CURRENT_USER\" + WispRootKey;

    private const string WispRootKey = @"Software\Microsoft\Wisp\";

    private const string WispPenSystemEventParametersKey =
        WispRootKey + @"Software\Microsoft\Wisp\Pen\SysEventParameters";

    private const string WispTouchConfigKey = WispRootKey + @"Software\Microsoft\Wisp\Touch";

    private const string WispDoubleTapDistanceValue = "DlbDist";

    private const string WispDoubleTapTimeValue = "DlbTime";

    private const string WispCancelDeltaValue = "Cancel";

    private const string WispTouchDoubleTapDistanceValue = "TouchModeN_DtapDist";

    private const string WispTouchDoubleTapTimeValue = "TouchModeN_DtapTime";


    private const string WpfPointerKeyAssert = @"HKEY_CURRENT_USER\" + WpfPointerKey;

    private const string WpfPointerKey = @"Software\Microsoft\Avalon.Touch\";

    private const string WpfPointerValue = @"EnablePointerSupport";


    private const uint PromotedMouseEventTag = 0xFF515700;

    private const uint PromotedMouseEventMask = 0xFFFFFF00;

    private const byte PromotedMouseEventCursorIdMask = 0x7F;

    protected const double DoubleTapMinFactor = 0.7; // 70% of the default threshold.
    protected const double DoubleTapMaxFactor = 1.3; // 130% of the default threshold.

    // Caches the pointer stack enabled state
    private static bool? _isPointerStackEnabled;

    [ThreadStatic] private static StylusLogic _currentStylusLogic;

    // Caches TransformToDevice matrices per DpiScale2
    private readonly Dictionary<DpiScale2, Matrix> _transformToDeviceMatrices = new();
    protected int _cancelDelta = 10; // The move distance is 1.0mm default (value in .1 mm)
    protected int _stylusDoubleTapDelta = 15; // The default double tap distance is .1 mm values (default is 1.5mm)


    // Information used to distinguish double-taps (actually, multi taps) from
    // multiple independent taps.
    protected int _stylusDoubleTapDeltaTime = 800; // this is in milli-seconds for stylus touch
    protected int _touchDoubleTapDelta = 45; // The default double tap distance for finger touch (4.5mm)

    protected int _touchDoubleTapDeltaTime = 300; // this is in milli seconds for finger touch


    internal static bool IsInstantiated => _currentStylusLogic is not null;

    internal static bool IsStylusAndTouchSupportEnabled => !CoreAppContextSwitches.DisableStylusAndTouchSupport;

    internal static bool IsPointerStackEnabled
    {
        get
        {
            if (!_isPointerStackEnabled.HasValue)
                _isPointerStackEnabled = IsStylusAndTouchSupportEnabled
                                         && (CoreAppContextSwitches.EnablePointerSupport || IsPointerEnabledInRegistry)
                                         && OSVersionHelper.IsOsWindows10RS2OrGreater;

            return _isPointerStackEnabled.Value;
        }
    }

    internal static StylusLogic CurrentStylusLogic
    {
        get
        {
            if (_currentStylusLogic is null) Initialize();

            return _currentStylusLogic;
        }
    }

    private static bool IsPointerEnabledInRegistry
    {
        get
        {
#if WPF_XPLAT
            return false;
#else
            bool result = false;

            try
            {
                result =
 ((int)(Registry.CurrentUser.OpenSubKey(WpfPointerKey, RegistryKeyPermissionCheck.ReadSubTree)?.GetValue(WpfPointerValue, 0) ?? 0)) == 1;
            }
            catch (Exception e) when (e is IOException)
            {
                // No permission to access registry or someone 
                // changed the key type to REG_SZ/REG_EXPAND_SZ/REG_MULTI_SZ.
                // Do nothing here.
            }

            return result;
#endif
        }
    }


    internal int StylusDoubleTapDelta => _stylusDoubleTapDelta;

    internal int TouchDoubleTapDelta => _touchDoubleTapDelta;

    internal int StylusDoubleTapDeltaTime => _stylusDoubleTapDeltaTime;

    internal int TouchDoubleTapDeltaTime => _touchDoubleTapDeltaTime;

    internal abstract StylusDeviceBase CurrentStylusDevice { get; }

    internal abstract TabletDeviceCollection TabletDevices { get; }


    protected StylusLogicShutDownListener ShutdownListener { get; set; }

    public StylusTraceLogger.StylusStatistics Statistics { get; protected set; } = new();

    internal static T GetCurrentStylusLogicAs<T>()
        where T : StylusLogic
    {
        return CurrentStylusLogic as T;
    }

    private static void Initialize()
    {
        // Initialize a new StylusLogic based on AppContext switches
        // or do nothing if touch is turned off.
        if (IsStylusAndTouchSupportEnabled)
        {
            // Choose between WISP and Pointer stacks
            if (IsPointerStackEnabled)
                _currentStylusLogic = new PointerLogic(InputManager.UnsecureCurrent);
            else
                _currentStylusLogic = new WispLogic(InputManager.UnsecureCurrent);
        }
    }

    protected void ReadSystemConfig()
    {
#if !WPF_XPLAT
        object obj;
        RegistryKey stylusKey = null; // This object has finalizer to close the key.
        RegistryKey touchKey = null; // This object has finalizer to close the key.

        try
        {
            stylusKey = Registry.CurrentUser.OpenSubKey(WispPenSystemEventParametersKey);

            if (stylusKey != null)
            {
                obj = stylusKey.GetValue(WispDoubleTapDistanceValue);
                _stylusDoubleTapDelta =
 (obj == null) ? _stylusDoubleTapDelta : (Int32)obj;      // The default double tap distance is 15 pixels (value is given in pixels)

                obj = stylusKey.GetValue(WispDoubleTapTimeValue);
                _stylusDoubleTapDeltaTime =
 (obj == null) ? _stylusDoubleTapDeltaTime : (Int32)obj;      // The default double tap timeout is 800ms

                obj = stylusKey.GetValue(WispCancelDeltaValue);
                _cancelDelta = (obj == null) ? _cancelDelta : (Int32)obj;      // The default move delta is 40 (4mm)
            }

            touchKey = Registry.CurrentUser.OpenSubKey(WispTouchConfigKey);

            if (touchKey != null)
            {
                obj = touchKey.GetValue(WispTouchDoubleTapDistanceValue);
                // min = 70%; max = 130%, these values are taken from Stylus\Biblio.txt - 2
                _touchDoubleTapDelta =
 (obj == null) ? _touchDoubleTapDelta : FitToCplCurve(_touchDoubleTapDelta * DoubleTapMinFactor, _touchDoubleTapDelta, _touchDoubleTapDelta * DoubleTapMaxFactor, (Int32)obj);

                obj = touchKey.GetValue(WispTouchDoubleTapTimeValue);
                _touchDoubleTapDeltaTime =
 (obj == null) ? _touchDoubleTapDeltaTime : FitToCplCurve(_touchDoubleTapDeltaTime * DoubleTapMinFactor, _touchDoubleTapDeltaTime, _touchDoubleTapDeltaTime * DoubleTapMaxFactor, (Int32)obj);
            }
        }
        finally
        {
            stylusKey?.Close();
            touchKey?.Close();
        }
#endif
    }

    internal abstract void UpdateOverProperty(StylusDeviceBase stylusDevice, IInputElement newOver);

    protected Matrix GetAndCacheTransformToDeviceMatrix(PresentationSource source)
    {
        var hwndSource = source as HwndSource;
        var toDevice = Matrix.Identity;

        if (hwndSource?.CompositionTarget != null)
        {
            // If we have not yet seen this DPI, store the matrix for it.
            if (!_transformToDeviceMatrices.ContainsKey(hwndSource.CompositionTarget.CurrentDpiScale))
            {
                _transformToDeviceMatrices[hwndSource.CompositionTarget.CurrentDpiScale] =
                    hwndSource.CompositionTarget.TransformToDevice;
                Debug.Assert(_transformToDeviceMatrices[hwndSource.CompositionTarget.CurrentDpiScale].HasInverse);
            }

            toDevice = _transformToDeviceMatrices[hwndSource.CompositionTarget.CurrentDpiScale];
        }

        return toDevice;
    }

    internal abstract Point DeviceUnitsFromMeasureUnits(PresentationSource source, Point measurePoint);

    internal abstract Point MeasureUnitsFromDeviceUnits(PresentationSource source, Point measurePoint);

    internal abstract void UpdateStylusCapture(StylusDeviceBase stylusDevice, IInputElement oldStylusDeviceCapture,
        IInputElement newStylusDeviceCapture, int timestamp);

    internal abstract void ReevaluateCapture(DependencyObject element, DependencyObject oldParent, bool isCoreParent);

    internal abstract void ReevaluateStylusOver(DependencyObject element, DependencyObject oldParent,
        bool isCoreParent);


    protected abstract void OnTabletRemoved(uint wisptisIndex);


    internal abstract void HandleMessage(WindowMessage msg, IntPtr wParam, IntPtr lParam);


    private static int FitToCplCurve(double vMin, double vMid, double vMax, int value)
    {
        if (value < 0) return (int)vMin;

        if (value > 100) return (int)vMax;

        var f = value / 100.0d;

        double v = 0;

        if (f <= 0.5d)
            v = vMin + 2.0d * f * (vMid - vMin);
        else
            v = vMid + 2.0d * (f - 0.5d) * (vMax - vMid);

        return (int)v;
    }


    internal static bool IsPromotedMouseEvent(RawMouseInputReport mouseInputReport)
    {
        var mouseExtraInfo = NativeMethods.IntPtrToInt32(mouseInputReport.ExtraInformation);
        return (mouseExtraInfo & PromotedMouseEventMask) == PromotedMouseEventTag; // MI_WP_SIGNATURE
    }

    internal static uint GetCursorIdFromMouseEvent(RawMouseInputReport mouseInputReport)
    {
        var mouseExtraInfo = NativeMethods.IntPtrToInt32(mouseInputReport.ExtraInformation);
        return (uint)(mouseExtraInfo & PromotedMouseEventCursorIdMask);
    }

    internal static void CurrentStylusLogicReevaluateStylusOver(DependencyObject element, DependencyObject oldParent,
        bool isCoreParent)
    {
        CurrentStylusLogic.ReevaluateStylusOver(element, oldParent, isCoreParent);
    }

    internal static void CurrentStylusLogicReevaluateCapture(DependencyObject element, DependencyObject oldParent,
        bool isCoreParent)
    {
        CurrentStylusLogic.ReevaluateCapture(element, oldParent, isCoreParent);
    }


    internal static RoutedEvent GetMainEventFromPreviewEvent(RoutedEvent routedEvent)
    {
        if (routedEvent == Stylus.PreviewStylusDownEvent)
            return Stylus.StylusDownEvent;
        if (routedEvent == Stylus.PreviewStylusUpEvent)
            return Stylus.StylusUpEvent;
        if (routedEvent == Stylus.PreviewStylusMoveEvent)
            return Stylus.StylusMoveEvent;
        if (routedEvent == Stylus.PreviewStylusInAirMoveEvent)
            return Stylus.StylusInAirMoveEvent;
        if (routedEvent == Stylus.PreviewStylusInRangeEvent)
            return Stylus.StylusInRangeEvent;
        if (routedEvent == Stylus.PreviewStylusOutOfRangeEvent)
            return Stylus.StylusOutOfRangeEvent;
        if (routedEvent == Stylus.PreviewStylusSystemGestureEvent)
            return Stylus.StylusSystemGestureEvent;
        if (routedEvent == Stylus.PreviewStylusButtonDownEvent)
            return Stylus.StylusButtonDownEvent;
        if (routedEvent == Stylus.PreviewStylusButtonUpEvent)
            return Stylus.StylusButtonUpEvent;
        return null;
    }

    internal static RoutedEvent GetPreviewEventFromRawStylusActions(RawStylusActions actions)
    {
        RoutedEvent previewEvent = null;

        switch (actions)
        {
            case RawStylusActions.Down:
            {
                previewEvent = Stylus.PreviewStylusDownEvent;
            }
                break;
            case RawStylusActions.Up:
            {
                previewEvent = Stylus.PreviewStylusUpEvent;
            }
                break;
            case RawStylusActions.Move:
            {
                previewEvent = Stylus.PreviewStylusMoveEvent;
            }
                break;
            case RawStylusActions.InAirMove:
            {
                previewEvent = Stylus.PreviewStylusInAirMoveEvent;
            }
                break;
            case RawStylusActions.InRange:
            {
                previewEvent = Stylus.PreviewStylusInRangeEvent;
            }
                break;
            case RawStylusActions.OutOfRange:
            {
                previewEvent = Stylus.PreviewStylusOutOfRangeEvent;
            }
                break;
            case RawStylusActions.SystemGesture:
            {
                previewEvent = Stylus.PreviewStylusSystemGestureEvent;
            }
                break;
        }

        return previewEvent;
    }


    protected bool ValidateUIElementForCapture(UIElement element)
    {
        return element.IsEnabled && element.IsVisible && element.IsHitTestVisible;
    }

    protected bool ValidateContentElementForCapture(ContentElement element)
    {
        return element.IsEnabled;
    }

    protected bool ValidateUIElement3DForCapture(UIElement3D element)
    {
        return element.IsEnabled && element.IsVisible && element.IsHitTestVisible;
    }

    protected bool ValidateVisualForCapture(DependencyObject visual, StylusDeviceBase currentStylusDevice)
    {
        if (visual == null)
            return false;

        var presentationSource = PresentationSource.CriticalFromVisual(visual);

        if (presentationSource == null) return false;

        if (currentStylusDevice != null &&
            currentStylusDevice.CriticalActiveSource != presentationSource &&
            currentStylusDevice.Captured == null)
            return false;

        return true;
    }


    internal static FlickAction GetFlickAction(int flickData)
    {
        return (FlickAction)(flickData & FlickCommandMask);
    }

    protected static bool GetIsScrollUp(int flickData)
    {
        Debug.Assert(GetFlickAction(flickData) == FlickAction.Scroll); // Make sure scroll action is set in flickdata.
        return (FlickScrollDirection)NativeMethods.SignedHIWORD(flickData) == FlickScrollDirection.Up;
    }

    internal bool HandleFlick(int flickData, IInputElement element)
    {
        var handled = false; // By default say we didn't handle this flick action.

        switch (GetFlickAction(flickData))
        {
            case FlickAction.Scroll:
                // Process scroll command.
                var command = GetIsScrollUp(flickData)
                    ? ComponentCommands.ScrollPageUp
                    : ComponentCommands.ScrollPageDown;
                if (element != null)
                {
                    if (command.CanExecute(null, element))
                    {
                        // Mark that an element accepted a flick scroll
                        // We want statistics on how often this gesture is used
                        // as it may be removed soon.
                        Statistics.FeaturesUsed |= StylusTraceLogger.FeatureFlags.FlickScrollingUsed;

                        command.Execute(null, element);
                    }

                    // 
                    // We should always report handled if there is a potential flick element.
                    // Otherwise, the flick UIHub will send WM_KEYXXX for the PageDown/PageUp to this window.
                    // So the focused element will react to those messages.
                    handled = true; // Say we handled it.
                }

                break;
            case FlickAction.GenericKey:
            case FlickAction.AppCommand:
            case FlickAction.CustomKey:
            case FlickAction.KeyModifier:
                // Say we didn't handle it so UIHub will do default processing.
                break;
            default:
            {
                Debug.Fail("Unknown Flick Action encountered");
            }
                break;
        }

        return handled;
    }

    internal enum FlickAction
    {
        GenericKey = 0,
        Scroll = 1,
        AppCommand = 2,
        CustomKey = 3,
        KeyModifier = 4
    }

    internal enum FlickScrollDirection
    {
        Up = 0,
        Down = 1
    }

    protected class StylusLogicShutDownListener : ShutDownListener
    {
        public StylusLogicShutDownListener(StylusLogic target, ShutDownEvents events) : base(target, events)
        {
        }

        internal override void OnShutDown(object target, object sender, EventArgs e)
        {
            var stylusLogic = (StylusLogic)target;

            StylusTraceLogger.LogStatistics(stylusLogic.Statistics);

            StylusTraceLogger.LogShutdown();
        }
    }
}