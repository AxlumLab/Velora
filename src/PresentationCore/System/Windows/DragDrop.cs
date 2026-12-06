// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// 
// Description: The DragDrop system is for drag-and-drop operation.
//
// See spec at http://avalon/uis/Data%20Transfer%20clipboard%20dragdrop/DragDrop%20design%20on%20WPP.mht
// 
//

using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using MS.Internal;
using MS.Win32;
using IComDataObject = System.Runtime.InteropServices.ComTypes.IDataObject;

namespace System.Windows;

public static class DragDrop
{
    public static readonly RoutedEvent PreviewQueryContinueDragEvent =
        EventManager.RegisterRoutedEvent("PreviewQueryContinueDrag", RoutingStrategy.Tunnel,
            typeof(QueryContinueDragEventHandler), typeof(DragDrop));

    public static readonly RoutedEvent QueryContinueDragEvent = EventManager.RegisterRoutedEvent("QueryContinueDrag",
        RoutingStrategy.Bubble, typeof(QueryContinueDragEventHandler), typeof(DragDrop));

    public static readonly RoutedEvent PreviewGiveFeedbackEvent =
        EventManager.RegisterRoutedEvent("PreviewGiveFeedback", RoutingStrategy.Tunnel,
            typeof(GiveFeedbackEventHandler), typeof(DragDrop));

    public static readonly RoutedEvent GiveFeedbackEvent = EventManager.RegisterRoutedEvent("GiveFeedback",
        RoutingStrategy.Bubble, typeof(GiveFeedbackEventHandler), typeof(DragDrop));

    public static readonly RoutedEvent PreviewDragEnterEvent = EventManager.RegisterRoutedEvent("PreviewDragEnter",
        RoutingStrategy.Tunnel, typeof(DragEventHandler), typeof(DragDrop));

    public static readonly RoutedEvent DragEnterEvent = EventManager.RegisterRoutedEvent("DragEnter",
        RoutingStrategy.Bubble, typeof(DragEventHandler), typeof(DragDrop));

    public static readonly RoutedEvent PreviewDragOverEvent = EventManager.RegisterRoutedEvent("PreviewDragOver",
        RoutingStrategy.Tunnel, typeof(DragEventHandler), typeof(DragDrop));

    public static readonly RoutedEvent DragOverEvent = EventManager.RegisterRoutedEvent("DragOver",
        RoutingStrategy.Bubble, typeof(DragEventHandler), typeof(DragDrop));

    public static readonly RoutedEvent PreviewDragLeaveEvent = EventManager.RegisterRoutedEvent("PreviewDragLeave",
        RoutingStrategy.Tunnel, typeof(DragEventHandler), typeof(DragDrop));

    public static readonly RoutedEvent DragLeaveEvent = EventManager.RegisterRoutedEvent("DragLeave",
        RoutingStrategy.Bubble, typeof(DragEventHandler), typeof(DragDrop));

    public static readonly RoutedEvent PreviewDropEvent = EventManager.RegisterRoutedEvent("PreviewDrop",
        RoutingStrategy.Tunnel, typeof(DragEventHandler), typeof(DragDrop));

    public static readonly RoutedEvent DropEvent = EventManager.RegisterRoutedEvent("Drop", RoutingStrategy.Bubble,
        typeof(DragEventHandler), typeof(DragDrop));

    internal static readonly RoutedEvent DragDropStartedEvent = EventManager.RegisterRoutedEvent("DragDropStarted",
        RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(DragDrop));

    internal static readonly RoutedEvent DragDropCompletedEvent = EventManager.RegisterRoutedEvent("DragDropCompleted",
        RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(DragDrop));

    public static void AddPreviewQueryContinueDragHandler(DependencyObject element,
        QueryContinueDragEventHandler handler)
    {
        UIElement.AddHandler(element, PreviewQueryContinueDragEvent, handler);
    }

    public static void RemovePreviewQueryContinueDragHandler(DependencyObject element,
        QueryContinueDragEventHandler handler)
    {
        UIElement.RemoveHandler(element, PreviewQueryContinueDragEvent, handler);
    }

    public static void AddQueryContinueDragHandler(DependencyObject element, QueryContinueDragEventHandler handler)
    {
        UIElement.AddHandler(element, QueryContinueDragEvent, handler);
    }

    public static void RemoveQueryContinueDragHandler(DependencyObject element, QueryContinueDragEventHandler handler)
    {
        UIElement.RemoveHandler(element, QueryContinueDragEvent, handler);
    }

    public static void AddPreviewGiveFeedbackHandler(DependencyObject element, GiveFeedbackEventHandler handler)
    {
        UIElement.AddHandler(element, PreviewGiveFeedbackEvent, handler);
    }

    public static void RemovePreviewGiveFeedbackHandler(DependencyObject element, GiveFeedbackEventHandler handler)
    {
        UIElement.RemoveHandler(element, PreviewGiveFeedbackEvent, handler);
    }

    public static void AddGiveFeedbackHandler(DependencyObject element, GiveFeedbackEventHandler handler)
    {
        UIElement.AddHandler(element, GiveFeedbackEvent, handler);
    }

    public static void RemoveGiveFeedbackHandler(DependencyObject element, GiveFeedbackEventHandler handler)
    {
        UIElement.RemoveHandler(element, GiveFeedbackEvent, handler);
    }

    public static void AddPreviewDragEnterHandler(DependencyObject element, DragEventHandler handler)
    {
        UIElement.AddHandler(element, PreviewDragEnterEvent, handler);
    }

    public static void RemovePreviewDragEnterHandler(DependencyObject element, DragEventHandler handler)
    {
        UIElement.RemoveHandler(element, PreviewDragEnterEvent, handler);
    }

    public static void AddDragEnterHandler(DependencyObject element, DragEventHandler handler)
    {
        UIElement.AddHandler(element, DragEnterEvent, handler);
    }

    public static void RemoveDragEnterHandler(DependencyObject element, DragEventHandler handler)
    {
        UIElement.RemoveHandler(element, DragEnterEvent, handler);
    }

    public static void AddPreviewDragOverHandler(DependencyObject element, DragEventHandler handler)
    {
        UIElement.AddHandler(element, PreviewDragOverEvent, handler);
    }

    public static void RemovePreviewDragOverHandler(DependencyObject element, DragEventHandler handler)
    {
        UIElement.RemoveHandler(element, PreviewDragOverEvent, handler);
    }

    public static void AddDragOverHandler(DependencyObject element, DragEventHandler handler)
    {
        UIElement.AddHandler(element, DragOverEvent, handler);
    }

    public static void RemoveDragOverHandler(DependencyObject element, DragEventHandler handler)
    {
        UIElement.RemoveHandler(element, DragOverEvent, handler);
    }

    public static void AddPreviewDragLeaveHandler(DependencyObject element, DragEventHandler handler)
    {
        UIElement.AddHandler(element, PreviewDragLeaveEvent, handler);
    }

    public static void RemovePreviewDragLeaveHandler(DependencyObject element, DragEventHandler handler)
    {
        UIElement.RemoveHandler(element, PreviewDragLeaveEvent, handler);
    }

    public static void AddDragLeaveHandler(DependencyObject element, DragEventHandler handler)
    {
        UIElement.AddHandler(element, DragLeaveEvent, handler);
    }

    public static void RemoveDragLeaveHandler(DependencyObject element, DragEventHandler handler)
    {
        UIElement.RemoveHandler(element, DragLeaveEvent, handler);
    }

    public static void AddPreviewDropHandler(DependencyObject element, DragEventHandler handler)
    {
        UIElement.AddHandler(element, PreviewDropEvent, handler);
    }

    public static void RemovePreviewDropHandler(DependencyObject element, DragEventHandler handler)
    {
        UIElement.RemoveHandler(element, PreviewDropEvent, handler);
    }

    public static void AddDropHandler(DependencyObject element, DragEventHandler handler)
    {
        UIElement.AddHandler(element, DropEvent, handler);
    }

    public static void RemoveDropHandler(DependencyObject element, DragEventHandler handler)
    {
        UIElement.RemoveHandler(element, DropEvent, handler);
    }


    public static DragDropEffects DoDragDrop(DependencyObject dragSource, object data, DragDropEffects allowedEffects)
    {
        DataObject dataObject;

        ArgumentNullException.ThrowIfNull(dragSource);

        ArgumentNullException.ThrowIfNull(data);

        RoutedEventArgs args = new(DragDropStartedEvent, dragSource);

        // Raise the DragDropStarted internal event(Bubble).
        if (dragSource is UIElement)
            ((UIElement)dragSource).RaiseEvent(args);
        else if (dragSource is ContentElement)
            ((ContentElement)dragSource).RaiseEvent(args);
        else if (dragSource is UIElement3D)
            ((UIElement3D)dragSource).RaiseEvent(args);
        else
            throw new ArgumentException(SR.ScopeMustBeUIElementOrContent, nameof(dragSource));

        dataObject = data as DataObject;

        // Create DataObject for DragDrop from the data.
        dataObject ??= new DataObject(data);

        // Call OleDoDragDrop with DataObject.
        var ret = OleDoDragDrop(dragSource, dataObject, allowedEffects);

        args = new RoutedEventArgs(DragDropCompletedEvent, dragSource);

        // Raise the DragDropCompleted internal event(Bubble).
        if (dragSource is UIElement)
            ((UIElement)dragSource).RaiseEvent(args);
        else if (dragSource is ContentElement)
            ((ContentElement)dragSource).RaiseEvent(args);
        else if (dragSource is UIElement3D)
            ((UIElement3D)dragSource).RaiseEvent(args);
        else
            throw new ArgumentException(SR.ScopeMustBeUIElementOrContent, nameof(dragSource));

        return ret;
    }


    internal static void RegisterDropTarget(IntPtr windowHandle)
    {
        if (windowHandle != IntPtr.Zero)
        {
            // Create OleDragSource and call Ole DoDragDrop for starting DragDrop.
            OleDropTarget oleDropTarget = new(windowHandle);

            // Call OLE RegisterDragDrop and it will get the drop target events during drag-and-drop
            // operation on the drop target window.
            OleServicesContext.CurrentOleServicesContext.OleRegisterDragDrop(
                new HandleRef(null, windowHandle),
                (UnsafeNativeMethods.IOleDropTarget)oleDropTarget);
        }
    }

    internal static void RevokeDropTarget(IntPtr windowHandle)
    {
        if (windowHandle != IntPtr.Zero)
            // Call OLE RevokeDragDrop to revoke the droppable target window.
            OleServicesContext.CurrentOleServicesContext.OleRevokeDragDrop(
                new HandleRef(null, windowHandle));
    }

    internal static bool IsValidDragDropEffects(DragDropEffects dragDropEffects)
    {
        int dragDropEffectsAll;

        dragDropEffectsAll = (int)(DragDropEffects.None |
                                   DragDropEffects.Copy |
                                   DragDropEffects.Move |
                                   DragDropEffects.Link |
                                   DragDropEffects.Scroll |
                                   DragDropEffects.All);

        if (((int)dragDropEffects & ~dragDropEffectsAll) != 0) return false;

        return true;
    }

    internal static bool IsValidDragAction(DragAction dragAction)
    {
        if (dragAction is DragAction.Continue or
            DragAction.Drop or
            DragAction.Cancel)
            return true;

        return false;
    }

    internal static bool IsValidDragDropKeyStates(DragDropKeyStates dragDropKeyStates)
    {
        int keyStatesAll;

        keyStatesAll = (int)(DragDropKeyStates.LeftMouseButton |
                             DragDropKeyStates.RightMouseButton |
                             DragDropKeyStates.ShiftKey |
                             DragDropKeyStates.ControlKey |
                             DragDropKeyStates.MiddleMouseButton |
                             DragDropKeyStates.AltKey);

        if (((int)dragDropKeyStates & ~keyStatesAll) != 0) return false;

        return true;
    }


    private static DragDropEffects OleDoDragDrop(DependencyObject dragSource, DataObject dataObject,
        DragDropEffects allowedEffects)
    {
        int[] dwEffect;
        OleDragSource oleDragSource;

        Debug.Assert(dragSource != null, "Invalid dragSource");
        Debug.Assert(dataObject != null, "Invalid dataObject");

        // Create the int array for passing parameter of OLE DoDragDrop
        dwEffect = new int[1];

        // Create OleDragSource and call Ole DoDragDrop for starting DragDrop.
        oleDragSource = new OleDragSource(dragSource);

        // Call OLE DoDragDrop and it will hanlde all mouse and keyboard input until drop the object.
        // We don't need to check the error return since PreserveSig attribute is defined as "false"
        // which will pops up the exception automatically.
        OleServicesContext.CurrentOleServicesContext.OleDoDragDrop(
            dataObject,
            (UnsafeNativeMethods.IOleDropSource)oleDragSource,
            (int)allowedEffects,
            dwEffect);

        // return the drop effect of DragDrop.
        return (DragDropEffects)dwEffect[0];
    }
}

internal class OleDragSource : UnsafeNativeMethods.IOleDropSource
{
    private readonly DependencyObject _dragSource;


    public OleDragSource(DependencyObject dragSource)
    {
        _dragSource = dragSource;
    }


    int UnsafeNativeMethods.IOleDropSource.OleQueryContinueDrag(int escapeKey, int grfkeyState)
    {
        bool escapePressed;
        QueryContinueDragEventArgs args;

        escapePressed = false;

        if (escapeKey != 0) escapePressed = true;

        // Create QueryContinueDrag event arguments.
        args = new QueryContinueDragEventArgs(escapePressed, (DragDropKeyStates)grfkeyState);

        // Raise the query continue drag event for both Tunnel(Preview) and Bubble.
        RaiseQueryContinueDragEvent(args);

        // Check the drag continue result.
        if (args.Action == DragAction.Continue) return NativeMethods.S_OK;

        if (args.Action == DragAction.Drop) return NativeMethods.DRAGDROP_S_DROP;

        if (args.Action == DragAction.Cancel) return NativeMethods.DRAGDROP_S_CANCEL;

        return NativeMethods.S_OK;
    }

    int UnsafeNativeMethods.IOleDropSource.OleGiveFeedback(int effect)
    {
        GiveFeedbackEventArgs args;

        // Create GiveFeedback event arguments.
        args = new GiveFeedbackEventArgs((DragDropEffects)effect, false);

        // Raise the give feedback event for both Tunnel(Preview) and Bubble.
        RaiseGiveFeedbackEvent(args);

        // Check the give feedback result whether use default cursors or not.
        if (args.UseDefaultCursors) return NativeMethods.DRAGDROP_S_USEDEFAULTCURSORS;

        return NativeMethods.S_OK;
    }

    private void RaiseQueryContinueDragEvent(QueryContinueDragEventArgs args)
    {
        // Set PreviewQueryContinueDrag(Tunnel) first.
        args.RoutedEvent = DragDrop.PreviewQueryContinueDragEvent;

        // Raise the preview QueryContinueDrag event(Tunnel).
        if (_dragSource is UIElement)
            ((UIElement)_dragSource).RaiseEvent(args);
        else if (_dragSource is ContentElement)
            ((ContentElement)_dragSource).RaiseEvent(args);
        else if (_dragSource is UIElement3D)
            ((UIElement3D)_dragSource).RaiseEvent(args);
        else
            throw new ArgumentException(SR.ScopeMustBeUIElementOrContent, "scope");

        // Set QueryContinueDrag(Bubble).
        args.RoutedEvent = DragDrop.QueryContinueDragEvent;

        // Raise QueryContinueDrag event(Bubble).
        if (!args.Handled)
        {
            if (_dragSource is UIElement)
                ((UIElement)_dragSource).RaiseEvent(args);
            else if (_dragSource is ContentElement)
                ((ContentElement)_dragSource).RaiseEvent(args);
            else if (_dragSource is UIElement3D)
                ((UIElement3D)_dragSource).RaiseEvent(args);
            else
                throw new ArgumentException(SR.ScopeMustBeUIElementOrContent, "scope");
        }

        // Call the default event handling method internally if no one handle the drag source events.
        if (!args.Handled) OnDefaultQueryContinueDrag(args);
    }

    private void RaiseGiveFeedbackEvent(GiveFeedbackEventArgs args)
    {
        // Set PreviewGiveFeedback(Tunnel) first.
        args.RoutedEvent = DragDrop.PreviewGiveFeedbackEvent;

        // Raise the preview GiveFeedback(Tunnel).
        if (_dragSource is UIElement)
            ((UIElement)_dragSource).RaiseEvent(args);
        else if (_dragSource is ContentElement)
            ((ContentElement)_dragSource).RaiseEvent(args);
        else if (_dragSource is UIElement3D)
            ((UIElement3D)_dragSource).RaiseEvent(args);
        else
            throw new ArgumentException(SR.ScopeMustBeUIElementOrContent, "scope");

        // Set GiveFeedback event ID(Bubble).
        args.RoutedEvent = DragDrop.GiveFeedbackEvent;

        if (!args.Handled)
        {
            // Raise GiveFeedback event(Bubble).
            if (_dragSource is UIElement)
                ((UIElement)_dragSource).RaiseEvent(args);
            else if (_dragSource is ContentElement)
                ((ContentElement)_dragSource).RaiseEvent(args);
            else if (_dragSource is UIElement3D)
                ((UIElement3D)_dragSource).RaiseEvent(args);
            else
                throw new ArgumentException(SR.ScopeMustBeUIElementOrContent, "scope");
        }

        // Call the default event handling method internally if no one handle the drag source events.
        if (!args.Handled) OnDefaultGiveFeedback(args);
    }

    private void OnDefaultQueryContinueDrag(QueryContinueDragEventArgs e)
    {
        var mouseButtonDownCount = 0;

        if ((e.KeyStates & DragDropKeyStates.LeftMouseButton) == DragDropKeyStates.LeftMouseButton)
            mouseButtonDownCount++;
        if ((e.KeyStates & DragDropKeyStates.MiddleMouseButton) == DragDropKeyStates.MiddleMouseButton)
            mouseButtonDownCount++;
        if ((e.KeyStates & DragDropKeyStates.RightMouseButton) == DragDropKeyStates.RightMouseButton)
            mouseButtonDownCount++;

        e.Action = DragAction.Continue;

        if (e.EscapePressed ||
            mouseButtonDownCount >= 2)
            e.Action = DragAction.Cancel;
        else if (mouseButtonDownCount == 0) e.Action = DragAction.Drop;
    }

    private void OnDefaultGiveFeedback(GiveFeedbackEventArgs e)
    {
        // Show the default DragDrop cursor.
        e.UseDefaultCursors = true;
    }
}

internal class OleDropTarget : DispatcherObject, UnsafeNativeMethods.IOleDropTarget
{
    private readonly IntPtr _windowHandle;

    private IDataObject _dataObject;

    private DependencyObject _lastTarget;


    public OleDropTarget(IntPtr handle)
    {
        if (handle == IntPtr.Zero) throw new ArgumentNullException(nameof(handle));

        _windowHandle = handle;
    }


    int UnsafeNativeMethods.IOleDropTarget.OleDragEnter(object data, int dragDropKeyStates, long point, ref int effects)
    {
        DependencyObject target;

        // Get the data object and immediately return if there isn't the data object or no available data.
        _dataObject = GetDataObject(data);
        if (_dataObject == null || !IsDataAvailable(_dataObject))
        {
            // Set the none effect.
            effects = (int)DragDropEffects.None;

            return NativeMethods.S_FALSE;
        }

        // Get the current target from the mouse drag point that is based on screen.
        target = GetCurrentTarget(point, out var targetPoint);

        // Set the last target element with the current target.
        _lastTarget = target;

        if (target != null)
            // Create DragEvent argument and then raise DragEnter event for Tunnel or Bubble event.
            RaiseDragEvent(
                DragDrop.DragEnterEvent,
                dragDropKeyStates,
                ref effects,
                target,
                targetPoint);
        else
            // Set the none effect.
            effects = (int)DragDropEffects.None;

        return NativeMethods.S_OK;
    }

    int UnsafeNativeMethods.IOleDropTarget.OleDragOver(int dragDropKeyStates, long point, ref int effects)
    {
        DependencyObject target;

        Invariant.Assert(_dataObject != null);

        // Get the current target from the mouse drag point that is based on screen.
        target = GetCurrentTarget(point, out var targetPoint);

        // Raise DragOver event to the target to get DragDrop effect status from the target.
        if (target != null)
        {
            // Avalon apps can have only one window handle, so we need to generate DragLeave and 
            // DragEnter event to target when target is changed by the mouse dragging.
            // If the current target is the same as the last target, just raise DragOver event to the target.
            if (target != _lastTarget)
                try
                {
                    if (_lastTarget != null)
                        // Raise DragLeave event to the last target.
                        RaiseDragEvent(
                            DragDrop.DragLeaveEvent,
                            dragDropKeyStates,
                            ref effects,
                            _lastTarget,
                            targetPoint);

                    // Raise DragEnter event to the new target.
                    RaiseDragEvent(
                        DragDrop.DragEnterEvent,
                        dragDropKeyStates,
                        ref effects,
                        target,
                        targetPoint);
                }
                finally
                {
                    // Reset the last target element to check it with the next current element.
                    _lastTarget = target;
                }
            else
                // Raise DragOver event to the target.
                RaiseDragEvent(
                    DragDrop.DragOverEvent,
                    dragDropKeyStates,
                    ref effects,
                    target,
                    targetPoint);
        }
        else
        {
            try
            {
                if (_lastTarget != null)
                    // Raise DragLeave event to the last target.
                    RaiseDragEvent(
                        DragDrop.DragLeaveEvent,
                        dragDropKeyStates,
                        ref effects,
                        _lastTarget,
                        targetPoint);
            }
            finally
            {
                // Update the last target element as the current target element.
                _lastTarget = target;
                effects = (int)DragDropEffects.None;
            }
        }

        return NativeMethods.S_OK;
    }

    int UnsafeNativeMethods.IOleDropTarget.OleDragLeave()
    {
        if (_lastTarget != null)
        {
            int effects;

            // Set DragDrop effects as DragDropEffects.None
            effects = 0;

            try
            {
                // Raise DragLeave event for the last target element.
                RaiseDragEvent(
                    DragDrop.DragLeaveEvent,
                    /* DragDropKeyStates.None */ 0,
                    ref effects,
                    _lastTarget,
                    new Point(0, 0));
            }
            finally
            {
                // Reset the last target and data object.
                _lastTarget = null;
                _dataObject = null;
            }
        }

        return NativeMethods.S_OK;
    }

    int UnsafeNativeMethods.IOleDropTarget.OleDrop(object data, int dragDropKeyStates, long point, ref int effects)
    {
        IDataObject dataObject;
        DependencyObject target;

        // Get the data object and then immediately return fail if there isn't the proper data.
        dataObject = GetDataObject(data);
        if (dataObject == null || !IsDataAvailable(dataObject))
        {
            effects = (int)DragDropEffects.None;

            return NativeMethods.S_FALSE;
        }

        // Reset last element and target point.
        _lastTarget = null;

        // Get the current target from the screen mouse point.
        target = GetCurrentTarget(point, out var targetPoint);

        // Raise Drop event to the target element.
        if (target != null)
            // Raise Drop event to the drop target.
            RaiseDragEvent(
                DragDrop.DropEvent,
                dragDropKeyStates,
                ref effects,
                target,
                targetPoint);
        else
            effects = (int)DragDropEffects.None;

        return NativeMethods.S_OK;
    }


    private void RaiseDragEvent(RoutedEvent dragEvent, int dragDropKeyStates, ref int effects, DependencyObject target,
        Point targetPoint)
    {
        DragEventArgs dragEventArgs;

        Invariant.Assert(_dataObject != null);
        Invariant.Assert(target != null);

        // Create DragEvent argument to raise DragEnter events to the target.
        dragEventArgs = new DragEventArgs(
            _dataObject,
            (DragDropKeyStates)dragDropKeyStates,
            (DragDropEffects)effects,
            target,
            targetPoint);

        // Set the preview(Tunnel) drop target events(Tunnel) first.
        if (dragEvent == DragDrop.DragEnterEvent)
            dragEventArgs.RoutedEvent = DragDrop.PreviewDragEnterEvent;
        else if (dragEvent == DragDrop.DragOverEvent)
            dragEventArgs.RoutedEvent = DragDrop.PreviewDragOverEvent;
        else if (dragEvent == DragDrop.DragLeaveEvent)
            dragEventArgs.RoutedEvent = DragDrop.PreviewDragLeaveEvent;
        else if (dragEvent == DragDrop.DropEvent) dragEventArgs.RoutedEvent = DragDrop.PreviewDropEvent;

        // Raise the preview drop target events(Tunnel).
        if (target is UIElement)
            ((UIElement)target).RaiseEvent(dragEventArgs);
        else if (target is ContentElement)
            ((ContentElement)target).RaiseEvent(dragEventArgs);
        else if (target is UIElement3D)
            ((UIElement3D)target).RaiseEvent(dragEventArgs);
        else
            throw new ArgumentException(SR.ScopeMustBeUIElementOrContent, "scope");

        // Raise the bubble DragEvent event if the preview DragEvent isn't handled.
        if (!dragEventArgs.Handled)
        {
            // Set the drop target events(Bubble).
            dragEventArgs.RoutedEvent = dragEvent;

            // Raise the drop target events(Bubble).
            if (target is UIElement)
                ((UIElement)target).RaiseEvent(dragEventArgs);
            else if (target is ContentElement)
                ((ContentElement)target).RaiseEvent(dragEventArgs);
            else if (target is UIElement3D)
                ((UIElement3D)target).RaiseEvent(dragEventArgs);
            else
                throw new ArgumentException(SR.ScopeMustBeUIElementOrContent, "scope");
        }

        // Call the default drop target event handling method internally if no one handle the drop target events.
        if (!dragEventArgs.Handled)
        {
            if (dragEvent == DragDrop.DragEnterEvent)
                OnDefaultDragEnter(dragEventArgs);
            else if (dragEvent == DragDrop.DragOverEvent) OnDefaultDragOver(dragEventArgs);
        }

        // Update DragDrop effects after raise DragEvent.
        effects = (int)dragEventArgs.Effects;
    }

    private void OnDefaultDragEnter(DragEventArgs e)
    {
        bool ctrlKeyDown;

        // If there's no supported data available, don't allow the drag-and-drop.
        if (e.Data == null)
        {
            e.Effects = DragDropEffects.None;
            return;
        }

        // Ok, there's data to move or copy here.
        if ((e.AllowedEffects & DragDropEffects.Move) != 0) e.Effects = DragDropEffects.Move;

        ctrlKeyDown = (int)(e.KeyStates & DragDropKeyStates.ControlKey) != 0;

        if (ctrlKeyDown) e.Effects = DragDropEffects.Copy;
    }

    private void OnDefaultDragOver(DragEventArgs e)
    {
        bool ctrlKeyDown;

        // If there's no supported data available, don't allow the drag-and-drop.
        if (e.Data == null)
        {
            e.Effects = DragDropEffects.None;
            return;
        }

        // Ok, there's data to move or copy here.
        if ((e.AllowedEffects & DragDropEffects.Move) != 0) e.Effects = DragDropEffects.Move;

        ctrlKeyDown = (int)(e.KeyStates & DragDropKeyStates.ControlKey) != 0;

        if (ctrlKeyDown) e.Effects = DragDropEffects.Copy;
    }

    private Point GetClientPointFromScreenPoint(long dragPoint, PresentationSource source)
    {
        Point screenPoint;
        Point clientPoint;

        // Convert the screen point to the client window point
        screenPoint = new Point((int)(dragPoint & 0xffffffff), (int)((dragPoint >> 32) & 0xffffffff));
        clientPoint = PointUtil.ScreenToClient(screenPoint, source);

        return clientPoint;
    }

    private DependencyObject GetCurrentTarget(long dragPoint, out Point targetPoint)
    {
        HwndSource source;
        DependencyObject target;

        // Initialize the target as null.
        target = null;

        // Get the source from the source to hit-test and translate point.
        source = HwndSource.FromHwnd(_windowHandle);

        // Get the client point from the screen point.
        targetPoint = GetClientPointFromScreenPoint(dragPoint, source);

        if (source != null)
        {
            UIElement targetUIElement;

            // Hit-Testing to get the target object from the current mouse dragging point.
            // LocalHitTest() will get the hit-tested object from the mouse dragging point after 
            // conversion the pixel to the measure unit.
            target = MouseDevice.LocalHitTest(targetPoint, source) as DependencyObject;

            targetUIElement = target as UIElement;
            if (targetUIElement != null)
            {
                if (targetUIElement.AllowDrop)
                    // Assign the target as the UIElement.
                    target = targetUIElement;
                else
                    target = null;
            }
            else
            {
                ContentElement targetContentElement;

                targetContentElement = target as ContentElement;
                if (targetContentElement != null)
                {
                    if (targetContentElement.AllowDrop)
                        // Assign the target as the ContentElement.
                        target = targetContentElement;
                    else
                        target = null;
                }
                else
                {
                    UIElement3D targetUIElement3D;

                    targetUIElement3D = target as UIElement3D;
                    if (targetUIElement3D != null)
                    {
                        if (targetUIElement3D.AllowDrop)
                            target = targetUIElement3D;
                        else
                            target = null;
                    }
                }
            }

            if (target != null)
            {
                // Translate the client point to the root point and then translate it to target point.
                targetPoint = PointUtil.ClientToRoot(targetPoint, source);
                targetPoint = InputElement.TranslatePoint(targetPoint, source.RootVisual, target);
            }
        }

        return target;
    }

    private IDataObject GetDataObject(object data)
    {
        IDataObject dataObject;

        dataObject = null;

        // We see if data is available on the data object.
        if (data != null)
        {
            if (data is DataObject)
                dataObject = (DataObject)data;
            else
                dataObject = new DataObject((IComDataObject)data);
        }

        return dataObject;
    }

    private bool IsDataAvailable(IDataObject dataObject)
    {
        bool dataAvailable;

        dataAvailable = false;

        if (dataObject != null)
        {
            string[] formats;

            formats = dataObject.GetFormats();

            for (var i = 0; i < formats.Length; i++)
                if (dataObject.GetDataPresent(formats[i]))
                {
                    dataAvailable = true;
                    break;
                }
        }

        return dataAvailable;
    }
}