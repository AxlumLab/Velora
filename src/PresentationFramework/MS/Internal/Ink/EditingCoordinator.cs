// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
// Coordinates editing for InkCanvas
// Features:
//


using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MS.Internal.Ink;

internal class EditingCoordinator
{
    private readonly Stack<EditingBehavior> _activationStack;


    private readonly InkCanvas _inkCanvas;

    // Fields related to cursor and transform.
    private BehaviorValidFlag _behaviorValidFlag;
    private MouseDevice _capturedMouse;
    private StylusDevice _capturedStylus;

    private StylusPointDescription _commonDescription;
    private EraserBehavior _eraserBehavior;
    private InkCollectionBehavior _inkCollectionBehavior;
    private LassoSelectionBehavior _lassoSelectionBehavior;
    private SelectionEditingBehavior _selectionEditingBehavior;
    private SelectionEditor _selectionEditor;


    internal EditingCoordinator(InkCanvas inkCanvas)
    {
        ArgumentNullException.ThrowIfNull(inkCanvas);

        _inkCanvas = inkCanvas;

        // Create a stack for tracking the behavior
        _activationStack = new Stack<EditingBehavior>(2);

        // 
        // listen to in-air move so that we could get notified when Stylus is inverted.
        //
        _inkCanvas.AddHandler(Stylus.StylusInRangeEvent, new StylusEventHandler(OnInkCanvasStylusInAirOrInRangeMove));
        _inkCanvas.AddHandler(Stylus.StylusInAirMoveEvent, new StylusEventHandler(OnInkCanvasStylusInAirOrInRangeMove));
        _inkCanvas.AddHandler(Stylus.StylusOutOfRangeEvent, new StylusEventHandler(OnInkCanvasStylusOutOfRange));
    }


    internal bool MoveEnabled { get; set; } = true;

    internal bool UserIsEditing { get; set; }

    internal bool StylusOrMouseIsDown
    {
        get
        {
            var stylusDown = false;
            var stylusDevice = Stylus.CurrentStylusDevice;
            if (stylusDevice != null && _inkCanvas.IsStylusOver && !stylusDevice.InAir) stylusDown = true;

            var mouseDown = _inkCanvas.IsMouseOver && Mouse.PrimaryDevice.LeftButton == MouseButtonState.Pressed;
            if (stylusDown || mouseDown) return true;
            return false;
        }
    }

    internal bool ResizeEnabled { get; set; } = true;

    internal LassoSelectionBehavior LassoSelectionBehavior
    {
        get
        {
            _lassoSelectionBehavior ??= new LassoSelectionBehavior(this, _inkCanvas);
            return _lassoSelectionBehavior;
        }
    }

    internal SelectionEditingBehavior SelectionEditingBehavior
    {
        get
        {
            _selectionEditingBehavior ??= new SelectionEditingBehavior(this, _inkCanvas);
            return _selectionEditingBehavior;
        }
    }

    internal InkCanvasEditingMode ActiveEditingMode
    {
        get
        {
            if (IsStylusInverted) return _inkCanvas.EditingModeInverted;
            return _inkCanvas.EditingMode;
        }
    }

    internal SelectionEditor SelectionEditor
    {
        get
        {
            _selectionEditor ??= new SelectionEditor(this, _inkCanvas);
            return _selectionEditor;
        }
    }

    internal bool IsInMidStroke => _capturedStylus != null || _capturedMouse != null;

    internal bool IsStylusInverted { get; private set; }


    private EditingBehavior ActiveEditingBehavior
    {
        get
        {
            EditingBehavior EditingBehavior = null;
            if (_activationStack.Count > 0) EditingBehavior = _activationStack.Peek();
            return EditingBehavior;
        }
    }

    internal InkCollectionBehavior InkCollectionBehavior
    {
        get
        {
            _inkCollectionBehavior ??= new InkCollectionBehavior(this, _inkCanvas);
            return _inkCollectionBehavior;
        }
    }

    private EraserBehavior EraserBehavior
    {
        get
        {
            _eraserBehavior ??= new EraserBehavior(this, _inkCanvas);
            return _eraserBehavior;
        }
    }


    internal void ActivateDynamicBehavior(EditingBehavior dynamicBehavior, InputDevice inputDevice)
    {
        // Only SelectionEditor should be enable to initiate dynamic behavior
        Debug.Assert(ActiveEditingBehavior == SelectionEditor,
            "Only SelectionEditor should be able to initiate dynamic behavior");

        DebugCheckDynamicBehavior(dynamicBehavior);

        // Push the dynamic behavior.
        PushEditingBehavior(dynamicBehavior);

        // If this is LassoSelectionBehavior, we should capture the current stylus and feed the cached 
        if (dynamicBehavior == LassoSelectionBehavior)
        {
            var fSucceeded = false;

            // The below code might call out StrokeErasing or StrokeErased event.
            // The out-side code could throw exception. 
            // We use try/finally block to protect our status.
            try
            {
                //we pass true for userInitiated because we've simply consulted the InputDevice
                //(and only StylusDevice or MouseDevice) for the current position of the device
                InitializeCapture(inputDevice, (IStylusEditing)dynamicBehavior,
                    true /*userInitiated*/, false /*Don't reset the RTI*/);
                fSucceeded = true;
            }
            finally
            {
                if (!fSucceeded)
                {
                    // Abort the current editing.
                    ActiveEditingBehavior.Commit(false);

                    // Release capture and do clean-up.
                    ReleaseCapture(true);
                }
            }
        }

        _inkCanvas.RaiseActiveEditingModeChanged(new RoutedEventArgs(InkCanvas.ActiveEditingModeChangedEvent,
            _inkCanvas));
    }

    internal void DeactivateDynamicBehavior()
    {
        // Make sure we are under correct state:
        // ActiveEditingBehavior has to be either LassoSelectionBehavior or SelectionEditingBehavior.
        DebugCheckDynamicBehavior(ActiveEditingBehavior);

        // Pop the dynamic behavior.
        PopEditingBehavior();
    }

    internal void UpdateActiveEditingState()
    {
        UpdateEditingState(IsStylusInverted);
    }

    internal void UpdateEditingState(bool inverted)
    {
        // If the mode is inactive currently, we should skip the update.
        if (inverted != IsStylusInverted) return;

        // Get the current behavior and the new behavior.
        var currentBehavior = ActiveEditingBehavior;
        var newBehavior = GetBehavior(ActiveEditingMode);

        // Check whether the user is editing.
        if (UserIsEditing)
        {
            // Check if we are in the mid-stroke.
            if (IsInMidStroke)
            {
                // We are in mid-stroke now.

                Debug.Assert(currentBehavior is StylusEditingBehavior,
                    "The current behavoir has to be one of StylusEditingBehaviors");
                ((StylusEditingBehavior)currentBehavior).SwitchToMode(ActiveEditingMode);
            }
            else
            {
                if (currentBehavior == SelectionEditingBehavior)
                    // Commit the current moving/resizing behavior
                    currentBehavior.Commit(true);

                ChangeEditingBehavior(newBehavior);
            }
        }
        else
        {
            // Check if we are in the mid-stroke.
            if (IsInMidStroke)
            {
                // We are in mid-stroke now.

                Debug.Assert(currentBehavior is StylusEditingBehavior,
                    "The current behavoir has to be one of StylusEditingBehaviors");
                ((StylusEditingBehavior)currentBehavior).SwitchToMode(ActiveEditingMode);
            }
            else
            {
                // Make sure we are under correct state:
                // currentBehavior cannot be any of Dynamic Behavior.
                DebugCheckNonDynamicBehavior(currentBehavior);
                ChangeEditingBehavior(newBehavior);
            }
        }

        _inkCanvas.UpdateCursor();
    }

    internal void UpdatePointEraserCursor()
    {
        // We only have to update the point eraser when the active mode is EraseByPoint
        // In other case, EraseBehavior will update cursor properly in its OnActivate routine.
        if (ActiveEditingMode == InkCanvasEditingMode.EraseByPoint) InvalidateBehaviorCursor(EraserBehavior);
    }

    internal void InvalidateTransform()
    {
        // We only have to invalidate transform flags for InkCollectionBehavior and EraserBehavior for now.
        SetTransformValid(InkCollectionBehavior, false);
        SetTransformValid(EraserBehavior, false);
    }

    internal void InvalidateBehaviorCursor(EditingBehavior behavior)
    {
        // Should never be null
        Debug.Assert(behavior != null);

        // InvalidateCursor first
        SetCursorValid(behavior, false);

        if (!GetTransformValid(behavior))
        {
            behavior.UpdateTransform();
            SetTransformValid(behavior, true);
        }

        // If the behavior is active, we have to update cursor right now.
        if (behavior == ActiveEditingBehavior) _inkCanvas.UpdateCursor();
    }

    internal bool IsCursorValid(EditingBehavior behavior)
    {
        return GetCursorValid(behavior);
    }

    internal bool IsTransformValid(EditingBehavior behavior)
    {
        return GetTransformValid(behavior);
    }

    internal IStylusEditing ChangeStylusEditingMode(StylusEditingBehavior sourceBehavior, InkCanvasEditingMode newMode)
    {
        // NOTICE-2006/04/27-WAYNEZEN,
        // Before the caller invokes the method, the external event could have been fired.
        // The user code may interrupt the Mid-Stroke by releasing capture or switching to another mode. 
        // So we should check if we still is under mid-stroke and the source behavior still is active.
        // If not, we just no-op.
        if (IsInMidStroke &&
            (( // We expect that either InkCollectionBehavior or EraseBehavior is active.
                 sourceBehavior != LassoSelectionBehavior && sourceBehavior == ActiveEditingBehavior)
             // Or We expect SelectionEditor is active here since
             // LassoSelectionBehavior will be deactivated once it gets committed. 
             || (sourceBehavior == LassoSelectionBehavior && SelectionEditor == ActiveEditingBehavior)))
        {
            Debug.Assert(_activationStack.Count == 1, "The behavior stack has to contain one behavior.");

            // Pop up the old behavior
            PopEditingBehavior();

            // Get the new behavior
            var newBehavior = GetBehavior(ActiveEditingMode);

            if (newBehavior != null)
            {
                // Push the new behavior
                PushEditingBehavior(newBehavior);

                // If the new mode is Select, we should push the LassoSelectionBehavior now.
                if (newMode == InkCanvasEditingMode.Select
                    // NOTICE-2006/04/27-WAYNEZEN,
                    // Make sure the newBehavior is SelectionEditor since it could be changed by the user event handling code.
                    && newBehavior == SelectionEditor)
                    PushEditingBehavior(LassoSelectionBehavior);
            }
            else
            {
                // None-mode now. We stop collecting the packets.
                ReleaseCapture(true);
            }

            _inkCanvas.RaiseActiveEditingModeChanged(new RoutedEventArgs(InkCanvas.ActiveEditingModeChangedEvent,
                _inkCanvas));

            return ActiveEditingBehavior as IStylusEditing;
        }

        // No-op
        return null;
    }

    [Conditional("DEBUG")]
    internal void DebugCheckActiveBehavior(EditingBehavior behavior)
    {
        Debug.Assert(behavior == ActiveEditingBehavior);
    }

    [Conditional("DEBUG")]
    private void DebugCheckDynamicBehavior(EditingBehavior behavior)
    {
        Debug.Assert(behavior == LassoSelectionBehavior || behavior == SelectionEditingBehavior,
            "Only LassoSelectionBehavior or SelectionEditingBehavior is dynamic behavior");
    }

    [Conditional("DEBUG")]
    private void DebugCheckNonDynamicBehavior(EditingBehavior behavior)
    {
        Debug.Assert(behavior != LassoSelectionBehavior && behavior != SelectionEditingBehavior,
            "behavior cannot be LassoSelectionBehavior or SelectionEditingBehavior");
    }

    internal InputDevice GetInputDeviceForReset()
    {
        Debug.Assert((_capturedStylus != null && _capturedMouse == null)
                     || (_capturedStylus == null && _capturedMouse != null),
            "There must be one and at most one device being captured.");

        if (_capturedStylus != null && !_capturedStylus.InAir) return _capturedStylus;

        if (_capturedMouse != null && _capturedMouse.LeftButton == MouseButtonState.Pressed) return _capturedMouse;

        return null;
    }


    private EditingBehavior GetBehavior(InkCanvasEditingMode editingMode)
    {
        EditingBehavior newBehavior = editingMode switch
        {
            InkCanvasEditingMode.Ink or InkCanvasEditingMode.GestureOnly or InkCanvasEditingMode.InkAndGesture =>
                InkCollectionBehavior,
            InkCanvasEditingMode.Select => SelectionEditor,
            InkCanvasEditingMode.EraseByPoint or InkCanvasEditingMode.EraseByStroke => EraserBehavior,
            _ => null // Treat as InkCanvasEditingMode.None. Return null value
        };
        return newBehavior;
    }


    private void PushEditingBehavior(EditingBehavior newEditingBehavior)
    {
        Debug.Assert(newEditingBehavior != null);

        var behavior = ActiveEditingBehavior;

        // Deactivate the previous behavior
        behavior?.Deactivate();

        // Activate the new behavior.
        _activationStack.Push(newEditingBehavior);
        newEditingBehavior.Activate();
    }

    private void PopEditingBehavior()
    {
        var behavior = ActiveEditingBehavior;

        if (behavior != null)
        {
            behavior.Deactivate();
            _activationStack.Pop();

            behavior = ActiveEditingBehavior;
            if (ActiveEditingBehavior != null) behavior.Activate();
        }
    }

    private void OnInkCanvasStylusInAirOrInRangeMove(object sender, StylusEventArgs args)
    {
        // If the current capture is mouse, we should reset the capture.
        if (_capturedMouse != null)
        {
            if (ActiveEditingBehavior == InkCollectionBehavior && _inkCanvas.InternalDynamicRenderer != null)
            {
                // 
                // When InkCanvas loses the current capture, we should stop the RTI since the App thread are no longer collecting ink.
                // By flipping the Enabled property, the RTI will be reset.
                _inkCanvas.InternalDynamicRenderer.Enabled = false;
                _inkCanvas.InternalDynamicRenderer.Enabled = true;
            }

            // Call ActiveEditingBehavior.Commit at the end of the routine. The method will cause an external event fired.
            // So it should be invoked after we set up our states.
            ActiveEditingBehavior.Commit(true);

            // Release capture and do clean-up.
            ReleaseCapture(true);
        }

        UpdateInvertedState(args.StylusDevice, args.Inverted);
    }

    private void OnInkCanvasStylusOutOfRange(object sender, StylusEventArgs args)
    {
        // Reset the inverted state once OutOfRange has been received.
        UpdateInvertedState(args.StylusDevice, false);
    }

    internal void OnInkCanvasDeviceDown(object sender, InputEventArgs args)
    {
        var mouseButtonEventArgs = args as MouseButtonEventArgs;
        var resetDynamicRenderer = false;
        if (mouseButtonEventArgs != null)
        {
            // NTRADI:WINDOWSOS#1563896-2006/03/20-WAYNEZEN,
            // Note we don't mark Handled for the None EditingMode.
            // Set focus to InkCanvas.
            if (_inkCanvas.Focus() && ActiveEditingMode != InkCanvasEditingMode.None)
                mouseButtonEventArgs.Handled = true;

            // ISSUE-2005/09/20-WAYNEZEN,
            // We will reevaluate whether we should allow the right-button down for the modes other than the Ink mode.
            // Skip collecting for the non-left buttons.
            if (mouseButtonEventArgs.ChangedButton != MouseButton.Left) return;

            // 
            // If the mouse down event is from a Stylus, make sure we have a correct inverted state.
            if (mouseButtonEventArgs.StylusDevice != null)
                UpdateInvertedState(mouseButtonEventArgs.StylusDevice, mouseButtonEventArgs.StylusDevice.Inverted);
        }
        else
        {
            // 
            // When StylusDown is received, We should check the Invert state again. 
            // If there is any change, the ActiveEditingMode will be updated.
            // The dynamic renderer will be reset in InkCollectionBehavior.OnActivated since the device is under down state. 
            var stylusEventArgs = args as StylusEventArgs;
            UpdateInvertedState(stylusEventArgs.StylusDevice, stylusEventArgs.Inverted);
        }

        // If the active behavior is not one of StylusEditingBehavior, don't even bother here.

        // We might receive StylusDown from a different device meanwhile we have already captured one. 
        // Make sure that we are starting from a fresh state.
        if (!IsInMidStroke && ActiveEditingBehavior is IStylusEditing stylusEditingBehavior)
        {
            var fSucceeded = false;

            try
            {
                InputDevice capturedDevice = null;
                // Capture the stylus (if mouse event make sure to use stylus if generated by a stylus)
                if (mouseButtonEventArgs != null && mouseButtonEventArgs.StylusDevice != null)
                {
                    capturedDevice = mouseButtonEventArgs.StylusDevice;
                    resetDynamicRenderer = true;
                }
                else
                {
                    capturedDevice = args.Device;
                }

                InitializeCapture(capturedDevice, stylusEditingBehavior, args.UserInitiated, resetDynamicRenderer);

                // The below code might call out StrokeErasing or StrokeErased event.
                // The out-side code could throw exception. 
                // We use try/finally block to protect our status.
                fSucceeded = true;
            }
            finally
            {
                if (!fSucceeded)
                {
                    // Abort the current editing.
                    ActiveEditingBehavior.Commit(false);

                    // Release capture and do clean-up.
                    ReleaseCapture(IsInMidStroke);
                }
            }
        }
    }

    private void OnInkCanvasDeviceMove<TEventArgs>(object sender, TEventArgs args)
        where TEventArgs : InputEventArgs
    {
        // Make sure that the stylus is the one we captured previously.
        if (IsInputDeviceCaptured(args.Device))
        {
            var stylusEditingBehavior = ActiveEditingBehavior as IStylusEditing;
            Debug.Assert(stylusEditingBehavior != null || ActiveEditingBehavior == null,
                "The ActiveEditingBehavior should be either null (The None mode) or type of IStylusEditing.");

            if (stylusEditingBehavior != null)
            {
                StylusPointCollection stylusPoints;
                if (_capturedStylus != null)
                {
                    stylusPoints = _capturedStylus.GetStylusPoints(_inkCanvas, _commonDescription);
                }
                else
                {
                    // Make sure we ignore stylus generated mouse events.
                    if (args is MouseEventArgs mouseEventArgs && mouseEventArgs.StylusDevice != null) return;

                    stylusPoints = new StylusPointCollection(new[] { _capturedMouse.GetPosition(_inkCanvas) });
                }

                var fSucceeded = false;

                // The below code might call out StrokeErasing or StrokeErased event.
                // The out-side code could throw exception. 
                // We use try/finally block to protect our status.
                try
                {
                    stylusEditingBehavior.AddStylusPoints(stylusPoints, args.UserInitiated);
                    fSucceeded = true;
                }
                finally
                {
                    if (!fSucceeded)
                    {
                        // Abort the current editing.
                        ActiveEditingBehavior.Commit(false);

                        // Release capture and do clean-up.
                        ReleaseCapture(true);
                    }
                }
            }
        }
    }

    internal void OnInkCanvasDeviceUp(object sender, InputEventArgs args)
    {
        var mouseButtonEventArgs = args as MouseButtonEventArgs;

        StylusDevice stylusDevice = null;

        // If this is a mouse event, store the StylusDevice
        if (mouseButtonEventArgs != null) stylusDevice = mouseButtonEventArgs.StylusDevice;


        // In the new WM_POINTER based touch stack, we can have a mouse down promotion
        // that fires after the stylus up (due to how WM_POINTER promotes).  In this case,
        // we would capture the stylus on the down (since it understands mouse promotion)
        // but we would never release capture here since this only checked args.Device.
        // To ensure that we properly release capture, we need to test both the args.Device
        // (which is a Win32MouseDevice on promoted messages) and the StylusDevice present in
        // the mouse event (if it is one).  That allows us to release properly for post-stylus
        // up promoted mouse events.  Note that we do not do this for Update handling as we don't 
        // want promoted moves to change state there.
        //
        // WISP COMPAT NOTE:
        // This does not affect WISP as it will release capture on the actual StylusUp, so no capture
        // will exist to allow this to proceed when the promoted mouse up is received.

        // Make sure that the stylus is the one we captured previously.
        if (IsInputDeviceCaptured(args.Device)
            || (stylusDevice != null && IsInputDeviceCaptured(stylusDevice)))
        {
            Debug.Assert(ActiveEditingBehavior is null or IStylusEditing,
                "The ActiveEditingBehavior should be either null (The None mode) or type of IStylusEditing.");

            // Make sure we only look at mouse left button events if watching mouse events. 
            if (_capturedMouse != null)
                if (mouseButtonEventArgs != null)
                    if (mouseButtonEventArgs.ChangedButton != MouseButton.Left)
                        return;

            try
            {
                // The follow code raises variety editing events.
                // The out-side code could throw exception in the their handlers. We use try/finally block to protect our status.
                // Commit the current editing.
                ActiveEditingBehavior?.Commit(true);
            }
            finally
            {
                // Call ReleaseCapture(true) at the end of the routine. The method will cause an external event fired.
                // So it should be invoked after we set up our states.
                ReleaseCapture(true);
            }
        }
    }

    private void OnInkCanvasLostDeviceCapture<TEventArgs>(object sender, TEventArgs args)
        where TEventArgs : InputEventArgs
    {
        // If user is editing, we have to commit the current operation and reset our state.
        if (UserIsEditing)
        {
            // Note ReleaseCapture(false) won't raise any external events. It only reset the internal states.
            ReleaseCapture(false);

            if (ActiveEditingBehavior == InkCollectionBehavior && _inkCanvas.InternalDynamicRenderer != null)
            {
                // 
                // When InkCanvas loses the current capture, we should stop the RTI since the App thread are no longer collecting ink.
                // By flipping the Enabled property, the RTI will be reset.
                _inkCanvas.InternalDynamicRenderer.Enabled = false;
                _inkCanvas.InternalDynamicRenderer.Enabled = true;
            }

            // Call ActiveEditingBehavior.Commit at the end of the routine. The method will cause an external event fired.
            // So it should be invoked after we set up our states.
            ActiveEditingBehavior.Commit(true);
        }
    }

    private void InitializeCapture(InputDevice inputDevice, IStylusEditing stylusEditingBehavior, bool userInitiated,
        bool resetDynamicRenderer)
    {
        Debug.Assert(inputDevice != null, "A null device is passed in.");
        Debug.Assert(stylusEditingBehavior != null, "stylusEditingBehavior cannot be null.");
        Debug.Assert(!IsInMidStroke, "The previous device hasn't been released yet.");

        StylusPointCollection stylusPoints;

        _capturedStylus = inputDevice as StylusDevice;
        _capturedMouse = inputDevice as MouseDevice;

        // NOTICE-2005/09/15-WAYNEZEN,
        // We assume that the StylusDown always happens before the MouseDown. So, we could safely add the listeners of
        // XXXMove and XXXUp as the below which branchs out the coming mouse or stylus events.
        if (_capturedStylus != null)
        {
            var newPoints = _capturedStylus.GetStylusPoints(_inkCanvas);

            _commonDescription =
                StylusPointDescription.GetCommonDescription(_inkCanvas.DefaultStylusPointDescription,
                    newPoints.Description);
            stylusPoints = newPoints.Reformat(_commonDescription);

            if (resetDynamicRenderer)
            {
                // Reset the dynamic renderer for InkCollectionBehavior
                var inkCollectionBehavior = stylusEditingBehavior as InkCollectionBehavior;
                inkCollectionBehavior?.ResetDynamicRenderer();
            }

            stylusEditingBehavior.AddStylusPoints(stylusPoints, userInitiated);

            // If the current down device is stylus, we should only listen to StylusMove, StylusUp and LostStylusCapture
            // events.

            _inkCanvas.CaptureStylus();

            if (_inkCanvas.IsStylusCaptured && ActiveEditingMode != InkCanvasEditingMode.None)
            {
                _inkCanvas.AddHandler(Stylus.StylusMoveEvent, new StylusEventHandler(OnInkCanvasDeviceMove));
                _inkCanvas.AddHandler(UIElement.LostStylusCaptureEvent,
                    new StylusEventHandler(OnInkCanvasLostDeviceCapture));
            }
            else
            {
                _capturedStylus = null;
            }
        }
        else
        {
            Debug.Assert(!resetDynamicRenderer, "The dynamic renderer shouldn't be reset for Mouse");

            _commonDescription = null;

            Point[] points = [_capturedMouse.GetPosition(_inkCanvas)];
            stylusPoints = new StylusPointCollection(points);
            stylusEditingBehavior.AddStylusPoints(stylusPoints, userInitiated);

            // 
            // CaptureMouse triggers MouseDevice.Synchronize which sends a simulated MouseMove event.
            // So we have to call CaptureMouse after at the end of the initialization. 
            // Otherwise, the MouseMove handlers will be executed in the middle of the initialization.
            _inkCanvas.CaptureMouse();

            // The user code could change mode or call release capture when the simulated Move event is received.
            // So we have to check the capture still is on and the mode is correct before hooking up our handlers.
            // If the current down device is mouse, we should only listen to MouseMove, MouseUp and LostMouseCapture
            // events.
            if (_inkCanvas.IsMouseCaptured && ActiveEditingMode != InkCanvasEditingMode.None)
            {
                _inkCanvas.AddHandler(Mouse.MouseMoveEvent, new MouseEventHandler(OnInkCanvasDeviceMove));
                _inkCanvas.AddHandler(UIElement.LostMouseCaptureEvent,
                    new MouseEventHandler(OnInkCanvasLostDeviceCapture));
            }
            else
            {
                _capturedMouse = null;
            }
        }
    }

    private void ReleaseCapture(bool releaseDevice)
    {
        Debug.Assert(IsInMidStroke || !releaseDevice, "The captured device has been release unexpectly.");

        if (_capturedStylus != null)
        {
            // The Stylus was captured. Remove the stylus listeners.
            _commonDescription = null;

            _inkCanvas.RemoveHandler(Stylus.StylusMoveEvent, new StylusEventHandler(OnInkCanvasDeviceMove));
            _inkCanvas.RemoveHandler(UIElement.LostStylusCaptureEvent,
                new StylusEventHandler(OnInkCanvasLostDeviceCapture));

            _capturedStylus = null;

            if (releaseDevice)
                // Call ReleaseStylusCapture at the end of the routine. The method will cause an external event fired.
                // So it should be invoked after we set up our states.
                _inkCanvas.ReleaseStylusCapture();
        }
        else if (_capturedMouse != null)
        {
            // The Mouse was captured. Remove the mouse listeners.
            _inkCanvas.RemoveHandler(Mouse.MouseMoveEvent, new MouseEventHandler(OnInkCanvasDeviceMove));
            _inkCanvas.RemoveHandler(UIElement.LostMouseCaptureEvent,
                new MouseEventHandler(OnInkCanvasLostDeviceCapture));

            _capturedMouse = null;
            if (releaseDevice)
                // Call ReleaseMouseCapture at the end of the routine. The method will cause an external event fired.
                // So it should be invoked after we set up our states.
                _inkCanvas.ReleaseMouseCapture();
        }
    }

    private bool IsInputDeviceCaptured(InputDevice inputDevice)
    {
        Debug.Assert(_capturedStylus == null || _capturedMouse == null,
            "InkCanvas cannot capture both stylus and mouse at the same time.");
        return (inputDevice == _capturedStylus && ((StylusDevice)inputDevice).Captured == _inkCanvas)
               || (inputDevice == _capturedMouse && ((MouseDevice)inputDevice).Captured == _inkCanvas);
    }

    internal Cursor GetActiveBehaviorCursor()
    {
        var behavior = ActiveEditingBehavior;

        if (behavior == null)
            // Return the default Arrow cursor for the None mode.
            return Cursors.Arrow;

        // Retrieve the cursor.
        var cursor = behavior.Cursor;

        // Clean up the dirty flag when it's done.
        if (!GetCursorValid(behavior)) SetCursorValid(behavior, true);

        return cursor;
    }

    private bool GetCursorValid(EditingBehavior behavior)
    {
        var flag = GetBehaviorCursorFlag(behavior);
        return GetBitFlag(flag);
    }

    private void SetCursorValid(EditingBehavior behavior, bool isValid)
    {
        var flag = GetBehaviorCursorFlag(behavior);
        SetBitFlag(flag, isValid);
    }

    private bool GetTransformValid(EditingBehavior behavior)
    {
        var flag = GetBehaviorTransformFlag(behavior);
        return GetBitFlag(flag);
    }

    private void SetTransformValid(EditingBehavior behavior, bool isValid)
    {
        var flag = GetBehaviorTransformFlag(behavior);
        SetBitFlag(flag, isValid);
    }

    private bool GetBitFlag(BehaviorValidFlag flag)
    {
        return (_behaviorValidFlag & flag) != 0;
    }

    private void SetBitFlag(BehaviorValidFlag flag, bool value)
    {
        if (value)
            _behaviorValidFlag |= flag;
        else
            _behaviorValidFlag &= ~flag;
    }

    private BehaviorValidFlag GetBehaviorCursorFlag(EditingBehavior behavior)
    {
        BehaviorValidFlag flag = 0;

        if (behavior == InkCollectionBehavior)
            flag = BehaviorValidFlag.InkCollectionBehaviorCursorValid;
        else if (behavior == EraserBehavior)
            flag = BehaviorValidFlag.EraserBehaviorCursorValid;
        else if (behavior == LassoSelectionBehavior)
            flag = BehaviorValidFlag.LassoSelectionBehaviorCursorValid;
        else if (behavior == SelectionEditingBehavior)
            flag = BehaviorValidFlag.SelectionEditingBehaviorCursorValid;
        else if (behavior == SelectionEditor)
            flag = BehaviorValidFlag.SelectionEditorCursorValid;
        else
            Debug.Fail("Unknown behavior");

        return flag;
    }

    private BehaviorValidFlag GetBehaviorTransformFlag(EditingBehavior behavior)
    {
        BehaviorValidFlag flag = 0;

        if (behavior == InkCollectionBehavior)
            flag = BehaviorValidFlag.InkCollectionBehaviorTransformValid;
        else if (behavior == EraserBehavior)
            flag = BehaviorValidFlag.EraserBehaviorTransformValid;
        else if (behavior == LassoSelectionBehavior)
            flag = BehaviorValidFlag.LassoSelectionBehaviorTransformValid;
        else if (behavior == SelectionEditingBehavior)
            flag = BehaviorValidFlag.SelectionEditingBehaviorTransformValid;
        else if (behavior == SelectionEditor)
            flag = BehaviorValidFlag.SelectionEditorTransformValid;
        else
            Debug.Fail("Unknown behavior");

        return flag;
    }

    private void ChangeEditingBehavior(EditingBehavior newBehavior)
    {
        Debug.Assert(!IsInMidStroke, "ChangeEditingBehavior cannot be called in a mid-stroke");
        Debug.Assert(_activationStack.Count <= 1,
            "The behavior stack has to contain at most one behavior when user is not editing.");

        try
        {
            _inkCanvas.ClearSelection(true);
        }
        finally
        {
            if (ActiveEditingBehavior != null)
                // Pop the old behavior.
                PopEditingBehavior();

            // Push the new behavior
            if (newBehavior != null) PushEditingBehavior(newBehavior);

            _inkCanvas.RaiseActiveEditingModeChanged(new RoutedEventArgs(InkCanvas.ActiveEditingModeChangedEvent,
                _inkCanvas));
        }
    }

    private bool UpdateInvertedState(StylusDevice stylusDevice, bool stylusIsInverted)
    {
        if (!IsInMidStroke ||
            (IsInMidStroke && IsInputDeviceCaptured(stylusDevice)))
            if (stylusIsInverted != IsStylusInverted)
            {
                IsStylusInverted = stylusIsInverted;

                //
                // this can change editing state
                //
                UpdateActiveEditingState();

                return true;
            }

        return false;
    }


    [Flags]
    private enum BehaviorValidFlag
    {
        InkCollectionBehaviorCursorValid = 0x00000001,
        EraserBehaviorCursorValid = 0x00000002,
        LassoSelectionBehaviorCursorValid = 0x00000004,
        SelectionEditingBehaviorCursorValid = 0x00000008,
        SelectionEditorCursorValid = 0x00000010,
        InkCollectionBehaviorTransformValid = 0x00000020,
        EraserBehaviorTransformValid = 0x00000040,
        LassoSelectionBehaviorTransformValid = 0x00000080,
        SelectionEditingBehaviorTransformValid = 0x00000100,
        SelectionEditorTransformValid = 0x00000200
    }
}