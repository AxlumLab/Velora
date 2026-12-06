// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description:
//      Ink Collection Behavior
//
// Authors: alexz/samgeo/bkrantz
//


using System.Windows;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Input;

namespace MS.Internal.Ink;

internal sealed class InkCollectionBehavior : StylusEditingBehavior
{
    private Cursor _cachedPenCursor;

    private DrawingAttributes _cursorDrawingAttributes;


    // A flag indicates that the dynamic renderer needs to be reset when StylusInputs begins.
    private bool _resetDynamicRenderer;

    private DrawingAttributes _strokeDrawingAttributes;

    private StylusPointCollection _stylusPoints;

    private bool _userInitiated;


    internal InkCollectionBehavior(EditingCoordinator editingCoordinator, InkCanvas inkCanvas)
        : base(editingCoordinator, inkCanvas)
    {
        _stylusPoints = null;
        _userInitiated = false;
    }


    private Cursor PenCursor
    {
        get
        {
            // We only update our cache cursor when DefaultDrawingAttributes has changed or 
            // there are animated transforms being applied to InkCanvas.
            if (_cachedPenCursor == null || _cursorDrawingAttributes != InkCanvas.DefaultDrawingAttributes)
            {
                //adjust the DA for any Layout/Render transforms.
                var xf = GetElementTransformMatrix();

                var da = InkCanvas.DefaultDrawingAttributes;
                if (!xf.IsIdentity)
                {
                    //scale the DA, zero the offsets.
                    xf *= da.StylusTipTransform;
                    xf.OffsetX = 0;
                    xf.OffsetY = 0;
                    if (xf.HasInverse)
                    {
                        da = da.Clone();
                        da.StylusTipTransform = xf;
                    }
                }

                _cursorDrawingAttributes = InkCanvas.DefaultDrawingAttributes.Clone();
                var dpi = InkCanvas.GetDpi();
                _cachedPenCursor = PenCursorManager.GetPenCursor(da, false,
                    InkCanvas.FlowDirection == FlowDirection.RightToLeft, dpi.DpiScaleX, dpi.DpiScaleY);
            }

            return _cachedPenCursor;
        }
    }


    internal void ResetDynamicRenderer()
    {
        _resetDynamicRenderer = true;
    }


    protected override void OnSwitchToMode(InkCanvasEditingMode mode)
    {
        Debug.Assert(EditingCoordinator.IsInMidStroke, "SwitchToMode should only be called in a mid-stroke");

        switch (mode)
        {
            case InkCanvasEditingMode.Ink:
            case InkCanvasEditingMode.InkAndGesture:
            case InkCanvasEditingMode.GestureOnly:
            {
                // We are under one of those Ink modes now. Nothing to change here except raising the mode change event.
                InkCanvas.RaiseActiveEditingModeChanged(new RoutedEventArgs(InkCanvas.ActiveEditingModeChangedEvent,
                    InkCanvas));
                break;
            }
            case InkCanvasEditingMode.EraseByPoint:
            case InkCanvasEditingMode.EraseByStroke:
            {
                // Discard the collected ink.
                Commit(false);

                // Change the Erase mode
                EditingCoordinator.ChangeStylusEditingMode(this, mode);
                break;
            }
            case InkCanvasEditingMode.Select:
            {
                // Make a copy of the current cached points.
                var cachedPoints = _stylusPoints?.Clone();

                // Discard the collected ink.
                Commit(false);

                // Change the Select mode
                var newBehavior = EditingCoordinator.ChangeStylusEditingMode(this, mode);

                if (cachedPoints != null
                    // NOTICE-2006/04/27-WAYNEZEN,
                    // EditingCoordinator.ChangeStylusEditingMode raises external event.
                    // The user code could take any arbitrary action for instance calling InkCanvas.ReleaseMouseCapture()
                    // So there is no guarantee that we could receive the newBehavior.
                    && newBehavior != null)
                    // Now add the previous points to the lasso behavior
                    // The SelectionBehavior doesn't check userInitiated, pass false
                    // even if our _userInitiated flag is true
                    newBehavior.AddStylusPoints(cachedPoints, false /*userInitiated*/);

                break;
            }
            case InkCanvasEditingMode.None:
            {
                // Discard the collected ink.
                Commit(false);

                // Change to the None mode
                EditingCoordinator.ChangeStylusEditingMode(this, mode);
                break;
            }
            default:
                Debug.Fail("Unknown InkCanvasEditingMode!");
                break;
        }
    }

    protected override void OnActivate()
    {
        base.OnActivate();

        // Enable RealTimeInking.
        if (InkCanvas.InternalDynamicRenderer != null)
        {
            InkCanvas.InternalDynamicRenderer.Enabled = true;
            InkCanvas.UpdateDynamicRenderer(); // Kick DynamicRenderer to be hooked up to renderer.
        }

        //if we're activated in PreviewStylusDown or in mid-stroke, the DynamicRenderer will miss the down
        //and will not ink.  If that is the case, flag InkCollectionBehavior to reset RTI.
        _resetDynamicRenderer = EditingCoordinator.StylusOrMouseIsDown;
    }

    protected override void OnDeactivate()
    {
        base.OnDeactivate();

        // Disable RealTimeInking.
        if (InkCanvas.InternalDynamicRenderer != null)
        {
            InkCanvas.InternalDynamicRenderer.Enabled = false;
            InkCanvas.UpdateDynamicRenderer(); // Kick DynamicRenderer to be removed from renderer.
        }
    }

    protected override Cursor GetCurrentCursor()
    {
        if (EditingCoordinator.UserIsEditing) return Cursors.None;

        return PenCursor;
    }


    protected override void StylusInputBegin(StylusPointCollection stylusPoints, bool userInitiated)
    {
        _userInitiated = false;

        //we only initialize to true if the first stylusPoints were user initiated
        if (userInitiated) _userInitiated = true;

        _stylusPoints = new StylusPointCollection(stylusPoints.Description, 100);
        _stylusPoints.Add(stylusPoints);

        _strokeDrawingAttributes = InkCanvas.DefaultDrawingAttributes.Clone();

        // Reset the dynamic renderer if it's been flagged.
        if (_resetDynamicRenderer)
        {
            var inputDevice = EditingCoordinator.GetInputDeviceForReset();
            if (InkCanvas.InternalDynamicRenderer != null && inputDevice != null)
            {
                var stylusDevice = inputDevice as StylusDevice;
                // If the input device is MouseDevice, null will be passed in Reset Method.
                InkCanvas.InternalDynamicRenderer.Reset(stylusDevice, stylusPoints);
            }

            _resetDynamicRenderer = false;
        }

        // Call InvalidateBehaviorCursor at the end of the routine. The method will cause an external event fired.
        // So it should be invoked after we set up our states.
        EditingCoordinator.InvalidateBehaviorCursor(this);
    }

    protected override void StylusInputContinue(StylusPointCollection stylusPoints, bool userInitiated)
    {
        //we never set _userInitated to true after it is initialized, only to false
        if (!userInitiated) _userInitiated = false;

        _stylusPoints.Add(stylusPoints);
    }

    protected override void StylusInputEnd(bool commit)
    {
        // The follow code raises Gesture and/or StrokeCollected event
        // The out-side code could throw exception in the their handlers. We use try/finally block to protect our status.
        try
        {
            if (commit)
                // 
                // It's possible that the input may end up without any StylusPoint being collected since the behavior can be deactivated by
                // the user code in the any event handler.
                if (_stylusPoints != null)
                {
                    Debug.Assert(_strokeDrawingAttributes != null,
                        "_strokeDrawingAttributes can not be null, did we not see a down?");

                    Stroke stroke =
                        new(_stylusPoints, _strokeDrawingAttributes);

                    //we don't add the stroke to the InkCanvas stroke collection until RaiseStrokeCollected
                    //since this might be a gesture and in some modes, gestures don't get added
                    InkCanvasStrokeCollectedEventArgs argsStroke = new(stroke);
                    InkCanvas.RaiseGestureOrStrokeCollected(argsStroke, _userInitiated);
                }
        }
        finally
        {
            _stylusPoints = null;
            _strokeDrawingAttributes = null;
            _userInitiated = false;
            EditingCoordinator.InvalidateBehaviorCursor(this);
        }
    }

    protected override void OnTransformChanged()
    {
        // Drop the cached pen cursor.
        _cachedPenCursor = null;
    }
}