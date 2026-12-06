// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Windows.Input.StylusPlugIns;
using System.Windows.Interop;
using System.Windows.Media;
using MS.Internal;
using MS.Win32.Pointer;

namespace System.Windows.Input.StylusPointer;

internal class PointerStylusDevice : StylusDeviceBase
{
    private readonly UnsafeNativeMethods.POINTER_DEVICE_CURSOR_INFO _cursorInfo;

    private readonly PointerInteractionEngine _interactionEngine;

    private readonly PointerLogic _pointerLogic;

    private readonly StylusButtonCollection _stylusButtons;

    private CaptureMode _captureMode = CaptureMode.None;

    private StylusPointCollection _currentStylusPoints;

    private PresentationSource _inputSource;

    private int _lastEventTimeTicks;

    private PointerData _pointerData;

    private Point _rawElementRelativePosition = new(0, 0);

    private IInputElement _stylusCapture;

    private StylusPlugInCollection _stylusCapturePlugInCollection;

    private IInputElement _stylusOver;


    internal PointerStylusDevice(PointerTabletDevice tabletDevice,
        UnsafeNativeMethods.POINTER_DEVICE_CURSOR_INFO cursorInfo)
    {
        _cursorInfo = cursorInfo;
        PointerTabletDevice = tabletDevice;
        _pointerLogic = StylusLogic.GetCurrentStylusLogicAs<PointerLogic>();

        // Touch devices have a special set of handling code
        if (tabletDevice.Type == TabletDeviceType.Touch) TouchDevice = new PointerTouchDevice(this);

        _interactionEngine = new PointerInteractionEngine(this);

        _interactionEngine.InteractionDetected += HandleInteraction;

        List<StylusButton> buttons = new();

        // Create a button collection for this StylusDevice based off the button properties stored in the tablet
        // This needs to be done as each button instance has a StylusDevice owner that it uses to access the raw
        // data in the StylusDevice.
        foreach (var prop in PointerTabletDevice.DeviceInfo.StylusPointProperties)
            if (prop.IsButton)
            {
                StylusButton button = new(StylusPointPropertyIds.GetStringRepresentation(prop.Id), prop.Id);
                button.SetOwner(this);
                buttons.Add(button);
            }

        _stylusButtons = new StylusButtonCollection(buttons);
    }


    internal override IInputElement Target => DirectlyOver;

    internal override PresentationSource ActiveSource => _inputSource;


    internal UnsafeNativeMethods.POINTER_INFO CurrentPointerInfo => _pointerData.Info;

    internal HwndPointerInputProvider CurrentPointerProvider { get; private set; }

    internal uint CursorId => _cursorInfo.cursorId;

    internal bool IsNew =>
        _pointerData?.Info.pointerFlags.HasFlag(UnsafeNativeMethods.POINTER_FLAGS.POINTER_FLAG_NEW) ?? false;

    internal bool IsInContact =>
        _pointerData?.Info.pointerFlags.HasFlag(UnsafeNativeMethods.POINTER_FLAGS.POINTER_FLAG_INCONTACT) ?? false;

    internal bool IsPrimary =>
        _pointerData?.Info.pointerFlags.HasFlag(UnsafeNativeMethods.POINTER_FLAGS.POINTER_FLAG_PRIMARY) ?? false;

    internal bool IsFirstButton =>
        _pointerData?.Info.pointerFlags.HasFlag(UnsafeNativeMethods.POINTER_FLAGS.POINTER_FLAG_FIRSTBUTTON) ?? false;

    internal bool IsSecondButton =>
        _pointerData?.Info.pointerFlags.HasFlag(UnsafeNativeMethods.POINTER_FLAGS.POINTER_FLAG_SECONDBUTTON) ?? false;

    internal bool IsThirdButton =>
        _pointerData?.Info.pointerFlags.HasFlag(UnsafeNativeMethods.POINTER_FLAGS.POINTER_FLAG_THIRDBUTTON) ?? false;

    internal bool IsFourthButton =>
        _pointerData?.Info.pointerFlags.HasFlag(UnsafeNativeMethods.POINTER_FLAGS.POINTER_FLAG_FOURTHBUTTON) ?? false;

    internal bool IsFifthButton =>
        _pointerData?.Info.pointerFlags.HasFlag(UnsafeNativeMethods.POINTER_FLAGS.POINTER_FLAG_FIFTHBUTTON) ?? false;

    internal uint TimeStamp => _pointerData?.Info.dwTime ?? 0;

    internal bool IsDown =>
        _pointerData?.Info.pointerFlags.HasFlag(UnsafeNativeMethods.POINTER_FLAGS.POINTER_FLAG_DOWN) ?? false;

    internal bool IsUpdate =>
        _pointerData?.Info.pointerFlags.HasFlag(UnsafeNativeMethods.POINTER_FLAGS.POINTER_FLAG_UPDATE) ?? false;

    internal bool IsUp => _pointerData?.Info.pointerFlags.HasFlag(UnsafeNativeMethods.POINTER_FLAGS.POINTER_FLAG_UP) ??
                          false;

    internal bool HasCaptureChanged =>
        _pointerData?.Info.pointerFlags.HasFlag(UnsafeNativeMethods.POINTER_FLAGS.POINTER_FLAG_CAPTURECHANGED) ?? false;

    internal bool HasTransform =>
        _pointerData?.Info.pointerFlags.HasFlag(UnsafeNativeMethods.POINTER_FLAGS.POINTER_FLAG_HASTRANSFORM) ?? false;

    internal PointerTouchDevice TouchDevice { get; }


    internal override StylusPlugInCollection CurrentVerifiedTarget { get; set; }

    internal override PresentationSource CriticalActiveSource => _inputSource;

    internal override StylusButtonCollection StylusButtons => _stylusButtons;

    internal override StylusPoint RawStylusPoint => _currentStylusPoints[^1];

    internal override bool IsValid => true;

    internal override IInputElement DirectlyOver => _stylusOver;

    internal override IInputElement Captured => _stylusCapture;

    internal override TabletDevice TabletDevice => PointerTabletDevice.TabletDevice;

    internal PointerTabletDevice PointerTabletDevice { get; }

    internal override string Name =>
        _cursorInfo.cursor == UnsafeNativeMethods.POINTER_DEVICE_CURSOR_TYPE.POINTER_DEVICE_CURSOR_TYPE_ERASER
            ? "Eraser"
            : "Stylus";

    internal override int Id
    {
        get
        {
            unchecked
            {
                return (int)CursorId;
            }
        }
    }

    internal override bool InAir =>
        !(_pointerData?.Info.pointerFlags.HasFlag(UnsafeNativeMethods.POINTER_FLAGS.POINTER_FLAG_INCONTACT) ?? false)
        && (_pointerData?.Info.pointerFlags.HasFlag(UnsafeNativeMethods.POINTER_FLAGS.POINTER_FLAG_INRANGE) ?? false);

    internal override bool Inverted =>
        PointerTabletDevice.Type == TabletDeviceType.Stylus
        && (_pointerData?.PenInfo.penFlags.HasFlag(UnsafeNativeMethods.PEN_FLAGS.PEN_FLAG_INVERTED) ?? false);

    internal override bool InRange =>
        _pointerData?.Info.pointerFlags.HasFlag(UnsafeNativeMethods.POINTER_FLAGS.POINTER_FLAG_INRANGE) ?? false;

    internal override int DoubleTapDeltaX => (int)PointerTabletDevice.DoubleTapSize.Width;

    internal override int DoubleTapDeltaY => (int)PointerTabletDevice.DoubleTapSize.Height;

    internal override int DoubleTapDeltaTime => PointerTabletDevice.DoubleTapDeltaTime;

    internal override int TapCount { get; set; } = 1;

    internal override CaptureMode CapturedMode => _captureMode;


    protected override void Dispose(bool disposing)
    {
        if (!_disposed)
            if (disposing)
                _interactionEngine.Dispose();

        _disposed = true;
    }


    internal override bool Capture(IInputElement element, CaptureMode captureMode)
    {
        var timeStamp = Environment.TickCount;

        VerifyAccess();

        if (captureMode is not (CaptureMode.None or CaptureMode.Element or CaptureMode.SubTree))
            throw new InvalidEnumArgumentException("captureMode", (int)captureMode, typeof(CaptureMode));

        if (element == null) captureMode = CaptureMode.None;

        if (captureMode == CaptureMode.None) element = null;

        // Validate that element is either a UIElement, a ContentElement or a UIElement3D.
        var doStylusCapture = element as DependencyObject;

        if (doStylusCapture != null && !InputElement.IsValid(element))
            throw new InvalidOperationException(SR.Format(SR.Invalid_IInputElement, doStylusCapture.GetType()));

        doStylusCapture?.VerifyAccess();

        var success = false;

        // The element we are capturing to must be both enabled and visible.
        var e = element as UIElement;

        if ((e?.IsVisible ?? false) || (e?.IsEnabled ?? false))
        {
            success = true;
        }
        else
        {
            var ce = element as ContentElement;

            if (ce?.IsEnabled ?? false)
                success = true;
            else
                // Setting capture to null.
                success = true;
        }

        if (success) ChangeStylusCapture(element, captureMode, timeStamp);

        return success;
    }

    internal override bool Capture(IInputElement element)
    {
        // No need for calling ApplyTemplate since we forward the call.
        return Capture(element, CaptureMode.Element);
    }

    internal override void Synchronize()
    {
        // Simulate a stylus move (if we are current stylus, inrange, visuals still valid to update
        // and has moved).
        if (InRange && _inputSource?.CompositionTarget is { } target && !target.IsDisposed)
        {
            Point rawScreenPoint = new(_pointerData.Info.ptPixelLocationRaw.X, _pointerData.Info.ptPixelLocationRaw.Y);
            var ptDevice = PointUtil.ScreenToClient(rawScreenPoint, _inputSource);

            // GlobalHitTest always returns an IInputElement, so we are sure to have one.
            var stylusOver = StylusDevice.GlobalHitTest(_inputSource, ptDevice);
            var fOffsetChanged = false;

            if (_stylusOver == stylusOver)
            {
                var ptOffset = GetPosition(stylusOver);
                fOffsetChanged = !DoubleUtil.AreClose(ptOffset.X, _rawElementRelativePosition.X) ||
                                 !DoubleUtil.AreClose(ptOffset.Y, _rawElementRelativePosition.Y);
            }

            if (fOffsetChanged || _stylusOver != stylusOver)
            {
                var timeStamp = Environment.TickCount;

                if (_currentStylusPoints != null &&
                    _currentStylusPoints.Count > 0 &&
                    StylusPointDescription.AreCompatible(PointerTabletDevice.StylusPointDescription,
                        _currentStylusPoints.Description))
                {
                    var stylusPoint = _currentStylusPoints[^1];
                    var data = stylusPoint.GetPacketData();

                    // get back to the correct coordinate system
                    var m = PointerTabletDevice.TabletToScreen;
                    m.Invert();
                    var ptTablet = ptDevice * m;

                    data[0] = (int)ptTablet.X;
                    data[1] = (int)ptTablet.Y;

                    RawStylusInputReport report = new(InputMode.Foreground,
                        timeStamp,
                        _inputSource,
                        InAir ? RawStylusActions.InAirMove : RawStylusActions.Move,
                        () => { return PointerTabletDevice.StylusPointDescription; },
                        TabletDevice.Id,
                        Id,
                        data)
                    {
                        Synchronized = true
                    };

                    InputReportEventArgs inputReportEventArgs = new(StylusDevice, report)
                    {
                        RoutedEvent = InputManager.PreviewInputReportEvent
                    };

                    InputManager.Current.ProcessInput(inputReportEventArgs);
                }
            }
        }
    }

    internal override StylusPointCollection GetStylusPoints(IInputElement relativeTo)
    {
        VerifyAccess();

        // Fake up an empty one if we have to.
        if (_currentStylusPoints == null) return new StylusPointCollection(PointerTabletDevice.StylusPointDescription);
        return _currentStylusPoints.Clone(StylusDevice.GetElementTransform(relativeTo),
            _currentStylusPoints.Description);
    }

    internal override StylusPointCollection GetStylusPoints(IInputElement relativeTo,
        StylusPointDescription subsetToReformatTo)
    {
        ArgumentNullException.ThrowIfNull(subsetToReformatTo);
        // Fake up an empty one if we have to.
        if (_currentStylusPoints == null) return new StylusPointCollection(subsetToReformatTo);

        return _currentStylusPoints.Reformat(subsetToReformatTo, StylusDevice.GetElementTransform(relativeTo));
    }

    internal override Point GetPosition(IInputElement relativeTo)
    {
        VerifyAccess();

        // Validate that relativeTo is either a UIElement, a ContentElement or a UIElement3D.
        if (relativeTo != null && !InputElement.IsValid(relativeTo)) throw new InvalidOperationException();

        PresentationSource relativePresentationSource = null;

        if (relativeTo != null)
        {
            var dependencyObject = relativeTo as DependencyObject;
            var containingVisual = InputElement.GetContainingVisual(dependencyObject);
            if (containingVisual != null)
                relativePresentationSource = PresentationSource.CriticalFromVisual(containingVisual);
        }
        else
        {
            if (_inputSource is not null) relativePresentationSource = _inputSource;
        }

        // Verify that we have a valid PresentationSource with a valid RootVisual
        // - if we don't we won't be able to invoke ClientToRoot or TranslatePoint and 
        //   we will just return 0,0
        if (relativePresentationSource == null || relativePresentationSource.RootVisual == null) return new Point(0, 0);

        Point curPoint = new(_pointerData.Info.ptPixelLocationRaw.X, _pointerData.Info.ptPixelLocationRaw.Y);

        var ptClient = PointUtil.ScreenToClient(curPoint, relativePresentationSource);
        var ptRoot = PointUtil.ClientToRoot(ptClient, relativePresentationSource);
        var ptRelative =
            InputElement.TranslatePoint(ptRoot, relativePresentationSource.RootVisual, (DependencyObject)relativeTo);

        return ptRelative;
    }

    internal override Point GetMouseScreenPosition(MouseDevice mouseDevice)
    {
        return mouseDevice.GetScreenPositionFromSystem();
    }

    internal override MouseButtonState GetMouseButtonState(MouseButton mouseButton, MouseDevice mouseDevice)
    {
        return mouseDevice.GetButtonStateFromSystem(mouseButton);
    }


    internal void Update(HwndPointerInputProvider provider, PresentationSource inputSource,
        PointerData pointerData, RawStylusInputReport rsir)
    {
        _lastEventTimeTicks = Environment.TickCount;

        _inputSource = inputSource;

        _pointerData = pointerData;

        // First get the initial stylus points.  Raw data from pointer input comes in screen coordinates, keep that here since that is what we expect.
        _currentStylusPoints = new StylusPointCollection(rsir.StylusPointDescription, rsir.GetRawPacketData(),
            GetTabletToElementTransform(null), Matrix.Identity);

        // If a plugin has modified these points, we need to fixup the points with the new input
        if (rsir?.RawStylusInput?.StylusPointsModified ?? false)
        {
            // Note that RawStylusInput.Target (of type StylusPluginCollection)
            // guarantees that ViewToElement is invertible.
            var transformToElement = rsir.RawStylusInput.Target.ViewToElement.Inverse;

            Debug.Assert(transformToElement != null);

            _currentStylusPoints = rsir.RawStylusInput.GetStylusPoints(transformToElement);
        }

        // Store the current hwnd provider so we know for what hwnd we are processing this message
        CurrentPointerProvider = provider;

        if (PointerTabletDevice.Type == TabletDeviceType.Touch)
            // If we are a touch device, sync the ActiveSource
            TouchDevice.ChangeActiveSource(_inputSource);
    }


    internal void UpdateInteractions(RawStylusInputReport rsir)
    {
        _interactionEngine.Update(rsir);
    }

    private void HandleInteraction(object clientData, RawStylusSystemGestureInputReport originalReport)
    {
        RawStylusSystemGestureInputReport report = new(
            InputMode.Foreground,
            Environment.TickCount,
            CriticalActiveSource,
            () => { return PointerTabletDevice.StylusPointDescription; },
            TabletDevice.Id,
            Id,
            originalReport.SystemGesture,
            originalReport.GestureX,
            originalReport.GestureY,
            originalReport.ButtonState)
        {
            StylusDevice = StylusDevice
        };

        // For a flick, update the points in the stylus device to the flick location.
        // This forces processing of the stylus over to use the initial flick location
        // instead of the last WM_POINTER message location allowing command processing to
        // be done on the flick location itself.
        if (report.SystemGesture == SystemGesture.Flick)
        {
            var flickPoint = _currentStylusPoints[^1];

            flickPoint.X = report.GestureX;
            flickPoint.Y = report.GestureY;

            _currentStylusPoints = new StylusPointCollection(flickPoint.Description,
                flickPoint.GetPacketData(),
                GetTabletToElementTransform(null),
                Matrix.Identity);
        }

        InputReportEventArgs irea = new(StylusDevice, report)
        {
            RoutedEvent = InputManager.PreviewInputReportEvent
        };

        // Now send the input report
        InputManager.UnsecureCurrent.ProcessInput(irea);
    }


    internal override StylusPlugInCollection GetCapturedPlugInCollection(ref bool elementHasCapture)
    {
        elementHasCapture = _stylusCapture != null;
        return _stylusCapturePlugInCollection;
    }

    internal IInputElement FindTarget(PresentationSource inputSource, Point position)
    {
        IInputElement stylusOver = null;

        switch (_captureMode)
        {
            case CaptureMode.None:
            {
                stylusOver = StylusDevice.GlobalHitTest(inputSource, position);

                // We understand UIElements and ContentElements.
                // If we are over something else (like a raw visual)
                // find the containing element.
                if (!InputElement.IsValid(stylusOver))
                    stylusOver = InputElement.GetContainingInputElement(stylusOver as DependencyObject);
            }
                break;

            case CaptureMode.Element:
                stylusOver = _stylusCapture;
                break;

            case CaptureMode.SubTree:
            {
                var stylusCapture = InputElement.GetContainingInputElement(_stylusCapture as DependencyObject);

                if (stylusCapture != null && inputSource != null)
                    // We need to re-hit-test to get the "real" UIElement we are over.
                    // This allows us to have our capture-to-subtree span multiple windows.
                    // GlobalHitTest always returns an IInputElement, so we are sure to have one.
                    stylusOver = StylusDevice.GlobalHitTest(inputSource, position);

                if (stylusOver != null && !InputElement.IsValid(stylusOver))
                    stylusOver = InputElement.GetContainingInputElement(stylusOver as DependencyObject);

                // Make sure that the element we hit is acutally underneath
                // our captured element.  Because we did a global hit test, we
                // could have hit an element in a completely different window.
                //
                // Note that we support the child being in a completely different window.
                // So we use the GetUIParent method instead of just looking at
                // visual/content parents.
                if (stylusOver != null)
                {
                    var ieTest = stylusOver;
                    UIElement eTest = null;
                    ContentElement ceTest = null;

                    while (ieTest != null && ieTest != stylusCapture)
                    {
                        eTest = ieTest as UIElement;

                        if (eTest != null)
                        {
                            ieTest = InputElement.GetContainingInputElement(eTest.GetUIParent(true));
                        }
                        else
                        {
                            ceTest = ieTest as ContentElement; // Should never fail.

                            ieTest = InputElement.GetContainingInputElement(ceTest.GetUIParent(true));
                        }
                    }

                    // If we missed the capture point, we didn't hit anything.
                    if (ieTest != stylusCapture) stylusOver = _stylusCapture;
                }
                else
                {
                    // We didn't hit anything.  Consider the stylus over the capture point.
                    stylusOver = _stylusCapture;
                }
            }
                break;
        }

        return stylusOver;
    }

    internal void ChangeStylusOver(IInputElement stylusOver)
    {
        // We are not syncing the OverSourceChanged event
        // the reasons for doing so are listed in the MouseDevice.cs OnOverSourceChanged implementation
        if (_stylusOver != stylusOver)
        {
            _stylusOver = stylusOver;
            _rawElementRelativePosition = GetPosition(_stylusOver);
        }
        else
        {
            // Always update the relative position if InRange since ChangeStylusOver is only
            // called when something changed (like capture or stylus moved) and in
            // that case we want this updated properly.  This value is used in Synchronize().
            if (InRange) _rawElementRelativePosition = GetPosition(_stylusOver);
        }

        // The stylus over property is a singleton (only one stylus device at a time can
        // be over an element) so we let StylusLogic manager the element over state. 
        // NOTE: StylusLogic only allows the CurrentStylusDevice to change the over state.
        // Also note that Capture is also managed by StylusLogic in a similar fashion.
        _pointerLogic.UpdateOverProperty(this, _stylusOver);
    }

    internal void ChangeStylusCapture(IInputElement stylusCapture, CaptureMode captureMode, int timestamp)
    {
        // if the capture changed...
        if (stylusCapture != _stylusCapture)
        {
            // Actually change the capture first.  Invalidate the properties,
            // and then send the events.
            var oldStylusCapture = _stylusCapture;

            _stylusCapture = stylusCapture;
            _captureMode = captureMode;

            // We also need to figure out ahead of time if any plugincollections on this captured element (or a parent)
            // for the penthread hittesting code.
            _stylusCapturePlugInCollection = null;

            if (stylusCapture != null)
                if (InputElement.GetContainingUIElement(stylusCapture as DependencyObject) is UIElement uiElement)
                {
                    var source = PresentationSource.CriticalFromVisual(uiElement);

                    if (source != null)
                        if (_pointerLogic.PlugInManagers.TryGetValue(source, out var manager))
                            _stylusCapturePlugInCollection = manager.FindPlugInCollection(uiElement);
                }

            _pointerLogic.UpdateStylusCapture(this, oldStylusCapture, _stylusCapture, timestamp);

            // Send the LostStylusCapture and GotStylusCapture events.
            if (oldStylusCapture != null)
            {
                StylusEventArgs lostCapture = new(StylusDevice, timestamp)
                {
                    RoutedEvent = Stylus.LostStylusCaptureEvent,
                    Source = oldStylusCapture
                };
                InputManager.UnsecureCurrent.ProcessInput(lostCapture);
            }

            if (_stylusCapture != null)
            {
                StylusEventArgs gotCapture = new(StylusDevice, timestamp)
                {
                    RoutedEvent = Stylus.GotStylusCaptureEvent,
                    Source = _stylusCapture
                };
                InputManager.UnsecureCurrent.ProcessInput(gotCapture);
            }

            // Now update the stylus over state (only if this is the current stylus and 
            // it is inrange).
            if (_pointerLogic.CurrentStylusDevice == this || InRange)
            {
                if (_stylusCapture != null)
                {
                    var inputElementHit = _stylusCapture;

                    // See if we need to update over for subtree mode.
                    if (CapturedMode == CaptureMode.SubTree && _inputSource is not null)
                    {
                        var pt = _pointerLogic.DeviceUnitsFromMeasureUnits(_inputSource, GetPosition(null));
                        inputElementHit = FindTarget(_inputSource, pt);
                    }

                    ChangeStylusOver(inputElementHit);
                }
                else
                {
                    // Only try to update over if we have a valid input source.
                    if (_inputSource is not null)
                    {
                        var pt = GetPosition(null); // relative to window (root element)
                        pt = _pointerLogic.DeviceUnitsFromMeasureUnits(_inputSource,
                            pt); // change back to device coords.
                        var currentOver = StylusDevice.GlobalHitTest(_inputSource, pt);
                        ChangeStylusOver(currentOver);
                    }
                }
            }

            // For Mouse StylusDevice we want to make sure Mouse capture is set up the same.
            if (Mouse.Captured != _stylusCapture || Mouse.CapturedMode != _captureMode)
                Mouse.Capture(_stylusCapture, _captureMode);
        }
    }


    internal override void UpdateEventStylusPoints(RawStylusInputReport report, bool resetIfNoOverride)
    {
        if (report.RawStylusInput != null && report.RawStylusInput.StylusPointsModified)
        {
            var transformToElement = report.RawStylusInput.Target.ViewToElement.Inverse;
            //note that RawStylusInput.Target (of type StylusPluginCollection)
            //guarantees that ViewToElement is invertible
            Debug.Assert(transformToElement != null);

            _currentStylusPoints = report.RawStylusInput.GetStylusPoints(transformToElement);
        }
        else if (resetIfNoOverride)
        {
            _currentStylusPoints =
                new StylusPointCollection(report.StylusPointDescription,
                    report.GetRawPacketData(),
                    GetTabletToElementTransform(null),
                    Matrix.Identity);
        }
    }


    internal GeneralTransform GetTabletToElementTransform(IInputElement relativeTo)
    {
        GeneralTransformGroup group = new();
        var toDevice = _inputSource.CompositionTarget.TransformToDevice;
        toDevice.Invert();
        group.Children.Add(new MatrixTransform(PointerTabletDevice.TabletToScreen * toDevice));
        group.Children.Add(StylusDevice.GetElementTransform(relativeTo));
        return group;
    }
}