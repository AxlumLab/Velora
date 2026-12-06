// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      Provides basic ink editing
// Features:
//

//#define TRACE_MAJOR         // DO NOT LEAVE ENABLED IN CHECKED IN CODE
//#define TRACE_ADDITIONAL    // DO NOT LEAVE ENABLED IN CHECKED IN CODE

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MS.Internal.Ink;

internal class SelectionEditor : EditingBehavior
{
    private InkCanvasSelectionHitResult _hitResult;


    internal SelectionEditor(EditingCoordinator editingCoordinator, InkCanvas inkCanvas) : base(editingCoordinator,
        inkCanvas)
    {
    }


    internal void OnInkCanvasSelectionChanged()
    {
        var currentPosition = Mouse.PrimaryDevice.GetPosition(InkCanvas.SelectionAdorner);
        UpdateSelectionCursor(currentPosition);
    }


    protected override void OnActivate()
    {
        // Add mouse event handles to InkCanvas.SelectionAdorner
        InkCanvas.SelectionAdorner.AddHandler(Mouse.MouseDownEvent,
            new MouseButtonEventHandler(OnAdornerMouseButtonDownEvent));
        InkCanvas.SelectionAdorner.AddHandler(Mouse.MouseMoveEvent, new MouseEventHandler(OnAdornerMouseMoveEvent));
        InkCanvas.SelectionAdorner.AddHandler(Mouse.MouseEnterEvent, new MouseEventHandler(OnAdornerMouseMoveEvent));
        InkCanvas.SelectionAdorner.AddHandler(Mouse.MouseLeaveEvent, new MouseEventHandler(OnAdornerMouseLeaveEvent));

        var currentPosition = Mouse.PrimaryDevice.GetPosition(InkCanvas.SelectionAdorner);
        UpdateSelectionCursor(currentPosition);
    }

    protected override void OnDeactivate()
    {
        // Remove all event hanlders.
        InkCanvas.SelectionAdorner.RemoveHandler(Mouse.MouseDownEvent,
            new MouseButtonEventHandler(OnAdornerMouseButtonDownEvent));
        InkCanvas.SelectionAdorner.RemoveHandler(Mouse.MouseMoveEvent, new MouseEventHandler(OnAdornerMouseMoveEvent));
        InkCanvas.SelectionAdorner.RemoveHandler(Mouse.MouseEnterEvent, new MouseEventHandler(OnAdornerMouseMoveEvent));
        InkCanvas.SelectionAdorner.RemoveHandler(Mouse.MouseLeaveEvent,
            new MouseEventHandler(OnAdornerMouseLeaveEvent));
    }

    protected override void OnCommit(bool commit)
    {
        // Nothing to do.
    }

    protected override Cursor GetCurrentCursor()
    {
        // 
        // We only show the selection related cursor when the mouse is over the SelectionAdorner.
        // If mouse is outside of the SelectionAdorner, we let the system to pick up the default cursor.
        if (InkCanvas.SelectionAdorner.IsMouseOver)
            return PenCursorManager.GetSelectionCursor(_hitResult,
                InkCanvas.FlowDirection == FlowDirection.RightToLeft);

        return null;
    }


    private void OnAdornerMouseButtonDownEvent(object sender, MouseButtonEventArgs args)
    {
        // If the ButtonDown is raised by RightMouse, we should just bail out.
        if (args.StylusDevice == null && args.LeftButton != MouseButtonState.Pressed) return;

        var pointOnSelectionAdorner = args.GetPosition(InkCanvas.SelectionAdorner);

        var hitResult = InkCanvasSelectionHitResult.None;

        // Check if we should start resizing/moving
        hitResult = HitTestOnSelectionAdorner(pointOnSelectionAdorner);
        if (hitResult != InkCanvasSelectionHitResult.None)
            // We always use MouseDevice for the selection editing.
            EditingCoordinator.ActivateDynamicBehavior(EditingCoordinator.SelectionEditingBehavior, args.Device);
        else
            //
            //push selection and we're done
            //
            // If the current captured device is Stylus, we should activate the LassoSelectionBehavior with
            // the Stylus. Otherwise, use mouse.
            EditingCoordinator.ActivateDynamicBehavior(EditingCoordinator.LassoSelectionBehavior,
                args.StylusDevice ?? args.Device);
    }

    private void OnAdornerMouseMoveEvent(object sender, MouseEventArgs args)
    {
        var pointOnSelectionAdorner = args.GetPosition(InkCanvas.SelectionAdorner);
        UpdateSelectionCursor(pointOnSelectionAdorner);
    }

    private void OnAdornerMouseLeaveEvent(object sender, MouseEventArgs args)
    {
        // We are leaving the adorner, update our cursor.
        EditingCoordinator.InvalidateBehaviorCursor(this);
    }

    private InkCanvasSelectionHitResult HitTestOnSelectionAdorner(Point position)
    {
        var hitResult = InkCanvasSelectionHitResult.None;

        if (InkCanvas.InkCanvasSelection.HasSelection)
        {
            // First, do hit test on the adorner
            hitResult = InkCanvas.SelectionAdorner.SelectionHandleHitTest(position);

            // Now, check if ResizeEnabled or MoveEnabled has been set.
            // If so, reset the grab handle.
            if (hitResult is >= InkCanvasSelectionHitResult.TopLeft and <= InkCanvasSelectionHitResult.Left)
                hitResult = InkCanvas.ResizeEnabled ? hitResult : InkCanvasSelectionHitResult.None;
            else if (hitResult == InkCanvasSelectionHitResult.Selection)
                hitResult = InkCanvas.MoveEnabled ? hitResult : InkCanvasSelectionHitResult.None;
        }

        return hitResult;
    }

    private void UpdateSelectionCursor(Point hitPoint)
    {
        var hitResult = HitTestOnSelectionAdorner(hitPoint);
        if (_hitResult != hitResult)
        {
            // Keep the current handle
            _hitResult = hitResult;
            EditingCoordinator.InvalidateBehaviorCursor(this);
        }
    }
}