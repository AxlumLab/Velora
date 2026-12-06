// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Input.StylusPlugIns;
using System.Windows.Input.Tracing;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace System.Windows.Input.StylusPointer;

internal class PointerStylusPlugInManager
{
    private static StylusPointDescription _mousePointDescription;

    [ThreadStatic] private static StylusPlugInCollection _activeMousePlugInCollection;

    private readonly List<StylusPlugInCollection> _plugInCollectionList = new();

    internal PresentationSource _inputSource;

    internal PointerStylusPlugInManager(PresentationSource source)
    {
        _inputSource = source;
    }

    private static StylusPointDescription MousePointDescription
    {
        get
        {
            _mousePointDescription ??= new StylusPointDescription(
                new[]
                {
                    StylusPointPropertyInfoDefaults.X,
                    StylusPointPropertyInfoDefaults.Y,
                    StylusPointPropertyInfoDefaults.NormalPressure,
                    StylusPointPropertyInfoDefaults.PacketStatus,
                    StylusPointPropertyInfoDefaults.TipButton,
                    StylusPointPropertyInfoDefaults.BarrelButton
                },
                -1); // No real pressure in data

            return _mousePointDescription;
        }
    }


    internal void AddStylusPlugInCollection(StylusPlugInCollection pic)
    {
        // insert in ZOrder
        _plugInCollectionList.Insert(FindZOrderIndex(pic), pic);
    }

    internal void RemoveStylusPlugInCollection(StylusPlugInCollection pic)
    {
        _plugInCollectionList.Remove(pic);
    }


    private Matrix GetTabletToViewTransform(TabletDevice tablet)
    {
        var matrix = (_inputSource as HwndSource)?.CompositionTarget?.TransformToDevice ?? Matrix.Identity;

        matrix.Invert();
        matrix *= tablet.TabletDeviceImpl.TabletToScreen;

        return matrix;
    }

    internal int FindZOrderIndex(StylusPlugInCollection spicAdding)
    {
        // As we do not have real time input, we no longer need a lock here.
        // When real-time input is added back, make sure to add the lock back.
        //should be called inside of lock(__rtiLock)
        DependencyObject spicAddingVisual = spicAdding.Element;
        int i;
        for (i = 0; i < _plugInCollectionList.Count; i++)
        {
            // first see if parent of node, if it is then we can just scan till we find the 
            // first non parent and we're done
            DependencyObject curV = _plugInCollectionList[i].Element;
            if (VisualTreeHelper.IsAncestorOf(spicAddingVisual, curV))
            {
                i++;
                while (i < _plugInCollectionList.Count)
                {
                    curV = _plugInCollectionList[i].Element;
                    if (!VisualTreeHelper.IsAncestorOf(spicAddingVisual, curV))
                        break; // done
                    i++;
                }

                return i;
            }

            // Look to see if spicAddingVisual is higher in ZOrder than i, if so then we're done
            var commonParent = VisualTreeHelper.FindCommonAncestor(spicAddingVisual, curV);
            // If no common parent found then we must have multiple plugincollection elements 
            // that have been removed from the visual tree and we haven't been notified yet of
            // that change.  In this case just ignore this plugincollection element and go to 
            // the next.
            if (commonParent == null)
                continue;
            // If curV is the commonParent we find then we're done.  This new plugin should be
            // above this one.
            if (curV == commonParent)
                return i;
            // now find first child for each under that common visual that these fall under (not they must be different or common parent is sort of busted.
            while (VisualTreeHelper.GetParentInternal(spicAddingVisual) != commonParent)
                spicAddingVisual = VisualTreeHelper.GetParentInternal(spicAddingVisual);
            while (VisualTreeHelper.GetParentInternal(curV) != commonParent)
                curV = VisualTreeHelper.GetParentInternal(curV);
            // now see which is higher in zorder
            var count = VisualTreeHelper.GetChildrenCount(commonParent);
            for (var j = 0; j < count; j++)
            {
                var child = VisualTreeHelper.GetChild(commonParent, j);
                if (child == spicAddingVisual)
                    return i;
                if (child == curV)
                    break; // look at next index in _piList.                        
            }
        }

        return i; // this wasn't higher so return last index.
    }

    internal StylusPlugInCollection TargetPlugInCollection(RawStylusInputReport inputReport)
    {
        StylusPlugInCollection pic = null;

        var stylusDevice = inputReport.StylusDevice.As<PointerStylusDevice>();

        var elementHasCapture = false;

        pic = stylusDevice.GetCapturedPlugInCollection(ref elementHasCapture);

        var pointLength = inputReport.StylusPointDescription.GetInputArrayLengthPerPoint();

        // Make sure that the captured Plugin Collection is still in the list.  CaptureChanges are
        // deferred so there is a window where the stylus device is not updated yet.  This protects us
        // from using a bogus plugin collecton for an element that is in an invalid state.
        if (elementHasCapture &&
            !_plugInCollectionList.Contains(pic)) elementHasCapture = false; // force true hittesting to be done!

        if (!elementHasCapture && inputReport.Data != null && inputReport.Data.Length >= pointLength)
        {
            var data = inputReport.Data;
            Debug.Assert(data.Length % pointLength == 0);
            Point ptTablet = new(data[^pointLength], data[data.Length - pointLength + 1]);
            // Note: the StylusLogic data inside DeviceUnitsFromMeasurUnits is protected by __rtiLock.
            ptTablet *= stylusDevice.TabletDevice.TabletDeviceImpl.TabletToScreen;
            ptTablet.X = (int)Math.Round(ptTablet.X); // Make sure we snap to whole window pixels.
            ptTablet.Y = (int)Math.Round(ptTablet.Y);
            ptTablet *= inputReport.InputSource.CompositionTarget.TransformFromDevice; // change to measured units now.

            pic = HittestPlugInCollection(ptTablet); // Use cached rectangles for UIElements.
        }

        return pic;
    }

    internal StylusPlugInCollection FindPlugInCollection(UIElement element)
    {
        foreach (var plugInCollection in _plugInCollectionList)
            // If same element or element is child of the plugincollection element than say we hit it.
            if (plugInCollection.Element == element ||
                plugInCollection.Element.IsAncestorOf(element))
                return plugInCollection;

        return null;
    }

    private StylusPlugInCollection HittestPlugInCollection(Point pt)
    {
        foreach (var plugInCollection in _plugInCollectionList)
            if (plugInCollection.IsHit(pt))
                return plugInCollection;

        return null;
    }


    internal void VerifyStylusPlugInCollectionTarget(RawStylusInputReport rawStylusInputReport)
    {
        switch (rawStylusInputReport.Actions)
        {
            case RawStylusActions.Down:
            case RawStylusActions.Move:
            case RawStylusActions.Up:
                break;
            default:
                return; // do nothing if not Down, Move or Up.
        }

        var pointerLogic = StylusLogic.GetCurrentStylusLogicAs<PointerLogic>();

        var originalRSI = rawStylusInputReport.RawStylusInput;
        // See if we have a plugin for the target of this input.
        StylusPlugInCollection targetPIC = null;
        var targetRtiPIC = originalRSI?.Target;
        var updateEventPoints = false;

        // Make sure we use UIElement for target if non NULL and hit ContentElement.

        if (InputElement.GetContainingUIElement(rawStylusInputReport.StylusDevice.DirectlyOver as DependencyObject) is
            UIElement newTarget) targetPIC = FindPlugInCollection(newTarget);

        // Make sure any lock() calls do not reenter on us.
        using (Dispatcher.CurrentDispatcher.DisableProcessing())
        {
            // See if we hit the wrong PlugInCollection on the pen thread and clean things up if we did.
            if (targetRtiPIC != null && targetRtiPIC != targetPIC && originalRSI != null)
            {
                // Fire custom data not confirmed events for both pre and post since bad target...
                foreach (var customData in originalRSI.CustomDataList)
                    customData.Owner.FireCustomData(customData.Data, rawStylusInputReport.Actions, false);

                updateEventPoints = originalRSI.StylusPointsModified;

                // Clear RawStylusInput data.
                rawStylusInputReport.RawStylusInput = null;
            }

            // See if we need to build up an RSI to send to the plugincollection (due to a mistarget).
            var sendRawStylusInput = false;
            if (targetPIC != null && rawStylusInputReport.RawStylusInput == null)
            {
                // NOTE: (This applies when RTI is back in) Info will not change (it gets rebuilt instead so keeping ref is fine)
                //    The transformTabletToView matrix and plugincollection rects though can change based
                //    off of layout events which is why we need to lock this.
                GeneralTransformGroup transformTabletToView = new();
                transformTabletToView.Children.Add(rawStylusInputReport.StylusDevice.As<PointerStylusDevice>()
                    .GetTabletToElementTransform(null)); // this gives matrix in measured units (not device)
                transformTabletToView.Children.Add(targetPIC.ViewToElement); // Make it relative to the element.
                transformTabletToView.Freeze(); // Must be frozen for multi-threaded access.

                RawStylusInput rawStylusInput = new(rawStylusInputReport, transformTabletToView, targetPIC);
                rawStylusInputReport.RawStylusInput = rawStylusInput;
                sendRawStylusInput = true;
            }

            var stylusDevice = rawStylusInputReport.StylusDevice.As<PointerStylusDevice>();

            // Now fire the confirmed enter/leave events as necessary.
            var currentTarget = stylusDevice.CurrentVerifiedTarget;
            if (targetPIC != currentTarget)
            {
                if (currentTarget != null)
                {
                    // Fire leave event.  If we never had a plugin for this event then create a temp one.
                    if (originalRSI == null)
                    {
                        GeneralTransformGroup transformTabletToView = new();
                        transformTabletToView.Children.Add(
                            stylusDevice
                                .GetTabletToElementTransform(null)); // this gives matrix in measured units (not device)
                        transformTabletToView.Children.Add(currentTarget
                            .ViewToElement); // Make it relative to the element.
                        transformTabletToView.Freeze(); // Must be frozen for multi-threaded access.
                        originalRSI = new RawStylusInput(rawStylusInputReport, transformTabletToView, currentTarget);
                    }

                    currentTarget.FireEnterLeave(false, originalRSI, true);
                }

                if (targetPIC != null)
                {
                    // Fire Enter event
                    targetPIC.FireEnterLeave(true, rawStylusInputReport.RawStylusInput, true);

                    // Indicate we've used a stylus plugin
                    pointerLogic.Statistics.FeaturesUsed |= StylusTraceLogger.FeatureFlags.StylusPluginsUsed;
                }

                // Update the verified target.
                stylusDevice.CurrentVerifiedTarget = targetPIC;
            }

            // Now fire RawStylusInput if needed to the right plugincollection.
            if (sendRawStylusInput)
            {
                // We are on the pen thread, just call directly.
                targetPIC.FireRawStylusInput(rawStylusInputReport.RawStylusInput);
                updateEventPoints = updateEventPoints || rawStylusInputReport.RawStylusInput.StylusPointsModified;

                // Indicate we've used a stylus plugin
                pointerLogic.Statistics.FeaturesUsed |= StylusTraceLogger.FeatureFlags.StylusPluginsUsed;
            }

            // Now fire PrePreviewCustomData events.
            if (targetPIC != null)
                // Send custom data pre event
                foreach (var customData in rawStylusInputReport.RawStylusInput.CustomDataList)
                    customData.Owner.FireCustomData(customData.Data, rawStylusInputReport.Actions, true);

            // VerifyRawTarget might resend to correct plugins or may have hit the wrong plugincollection.  The StylusPackets
            // may be overriden in those plugins so we need to call UpdateEventStylusPoints to update things.
            if (updateEventPoints)
                rawStylusInputReport.StylusDevice.As<PointerStylusDevice>()
                    .UpdateEventStylusPoints(rawStylusInputReport, true);
        }
    }

    internal StylusPlugInCollection InvokeStylusPluginCollectionForMouse(RawStylusInputReport inputReport,
        IInputElement directlyOver, StylusPlugInCollection currentPlugInCollection)
    {
        StylusPlugInCollection newPlugInCollection = null;

        // Find new target plugin collection
        if (directlyOver != null)
            if (InputElement.GetContainingUIElement(directlyOver as DependencyObject) is UIElement uiElement)
                newPlugInCollection = FindPlugInCollection(uiElement);

        // Fire Leave event to old pluginCollection if we need to.
        if (currentPlugInCollection != null && currentPlugInCollection != newPlugInCollection)
        {
            // NOTE: input report points for mouse are in avalon measured units and not device!
            RawStylusInput tempRawStylusInput =
                new(inputReport, currentPlugInCollection.ViewToElement, currentPlugInCollection);

            currentPlugInCollection.FireEnterLeave(false, tempRawStylusInput, true);

            // Indicate we've used a stylus plugin
            StylusLogic.CurrentStylusLogic.Statistics.FeaturesUsed |= StylusTraceLogger.FeatureFlags.StylusPluginsUsed;
        }

        if (newPlugInCollection != null)
        {
            // NOTE: input report points for mouse are in avalon measured units and not device!
            RawStylusInput rawStylusInput = new(inputReport, newPlugInCollection.ViewToElement, newPlugInCollection);
            inputReport.RawStylusInput = rawStylusInput;

            if (newPlugInCollection != currentPlugInCollection)
                newPlugInCollection.FireEnterLeave(true, rawStylusInput, true);

            // (Comment not applicable until RTI back in) We are on the RTI thread, just call directly.
            newPlugInCollection.FireRawStylusInput(rawStylusInput);

            // Indicate we've used a stylus plugin
            StylusLogic.CurrentStylusLogic.Statistics.FeaturesUsed |= StylusTraceLogger.FeatureFlags.StylusPluginsUsed;

            // Fire custom data events (always confirmed for mouse)
            foreach (var customData in rawStylusInput.CustomDataList)
                customData.Owner.FireCustomData(customData.Data, inputReport.Actions, true);
        }

        return newPlugInCollection;
    }

    internal void InvokeStylusPluginCollection(RawStylusInputReport inputReport)
    {
        // Find PenContexts object for this inputReport.
        StylusPlugInCollection pic = null;

        switch (inputReport.Actions)
        {
            case RawStylusActions.Down:
            case RawStylusActions.Move:
            case RawStylusActions.Up:
                // Figure out current target plugincollection.
                pic = TargetPlugInCollection(inputReport);
                break;

            default:
                return; // Nothing to do unless one of the above events
        }

        var stylusDevice = inputReport.StylusDevice.As<PointerStylusDevice>();

        var currentPic = stylusDevice.CurrentVerifiedTarget;

        // Fire Leave event if we need to.
        if (currentPic != null && currentPic != pic)
        {
            // Create new RawStylusInput to send
            GeneralTransformGroup transformTabletToView = new();
            transformTabletToView.Children.Add(
                new MatrixTransform(
                    GetTabletToViewTransform(stylusDevice
                        .TabletDevice))); // this gives matrix in measured units (not device)
            transformTabletToView.Children.Add(currentPic.ViewToElement); // Make it relative to the element.
            transformTabletToView.Freeze(); // Must be frozen for multi-threaded access.

            RawStylusInput tempRawStylusInput = new(inputReport, transformTabletToView, currentPic);

            currentPic.FireEnterLeave(false, tempRawStylusInput, false);

            // Indicate we've used a stylus plugin
            StylusLogic.CurrentStylusLogic.Statistics.FeaturesUsed |= StylusTraceLogger.FeatureFlags.StylusPluginsUsed;
            stylusDevice.CurrentVerifiedTarget = null;
        }

        if (pic != null)
        {
            // NOTE: Comment not applicable without RTI.  Info will not change (it gets rebuilt instead so keeping ref is fine)
            //    The transformTabletToView matrix and plugincollection rects though can change based 
            //    off of layout events which is why we need to lock this.
            GeneralTransformGroup transformTabletToView = new();
            transformTabletToView.Children.Add(
                new MatrixTransform(
                    GetTabletToViewTransform(stylusDevice
                        .TabletDevice))); // this gives matrix in measured units (not device)
            transformTabletToView.Children.Add(pic.ViewToElement); // Make it relative to the element.
            transformTabletToView.Freeze(); // Must be frozen for multi-threaded access.

            RawStylusInput rawStylusInput = new(inputReport, transformTabletToView, pic);
            inputReport.RawStylusInput = rawStylusInput;

            if (pic != currentPic)
            {
                stylusDevice.CurrentVerifiedTarget = pic;
                pic.FireEnterLeave(true, rawStylusInput, false);
            }

            // Send the input
            pic.FireRawStylusInput(rawStylusInput);

            // Indicate we've used a stylus plugin
            StylusLogic.CurrentStylusLogic.Statistics.FeaturesUsed |= StylusTraceLogger.FeatureFlags.StylusPluginsUsed;
        }
    }

    internal static void InvokePlugInsForMouse(ProcessInputEventArgs e)
    {
        if (!e.StagingItem.Input.Handled)
        {
            // if we see a preview mouse event that is not generated by a stylus
            // then send on to plugin
            if (e.StagingItem.Input.RoutedEvent != Mouse.PreviewMouseDownEvent &&
                e.StagingItem.Input.RoutedEvent != Mouse.PreviewMouseUpEvent &&
                e.StagingItem.Input.RoutedEvent != Mouse.PreviewMouseMoveEvent &&
                e.StagingItem.Input.RoutedEvent != InputManager.InputReportEvent)
                return;

            // record the mouse capture for later reference..
            MouseDevice mouseDevice;
            PresentationSource source;
            bool leftButtonDown;
            bool rightButtonDown;
            var stylusActions = RawStylusActions.None;
            int timestamp;

            // See if we need to deal sending a leave due to this PresentationSource being Deactivated
            // If not then we just return and do nothing.
            if (e.StagingItem.Input.RoutedEvent == InputManager.InputReportEvent)
            {
                if (_activeMousePlugInCollection?.Element == null)
                    return;

                var input = e.StagingItem.Input as InputReportEventArgs;

                if (input.Report.Type != InputType.Mouse)
                    return;

                var mouseInputReport = (RawMouseInputReport)input.Report;

                if ((mouseInputReport.Actions & RawMouseActions.Deactivate) != RawMouseActions.Deactivate)
                    return;

                mouseDevice = InputManager.UnsecureCurrent.PrimaryMouseDevice;

                // Mouse set directly over to null when truly deactivating.
                if (mouseDevice == null || mouseDevice.DirectlyOver != null)
                    return;

                leftButtonDown = mouseDevice.LeftButton == MouseButtonState.Pressed;
                rightButtonDown = mouseDevice.RightButton == MouseButtonState.Pressed;
                timestamp = mouseInputReport.Timestamp;

                // Get presentationsource from element.
                source = PresentationSource.CriticalFromVisual(_activeMousePlugInCollection.Element);
            }
            else
            {
                var mouseEventArgs = e.StagingItem.Input as MouseEventArgs;
                mouseDevice = mouseEventArgs.MouseDevice;
                leftButtonDown = mouseDevice.LeftButton == MouseButtonState.Pressed;
                rightButtonDown = mouseDevice.RightButton == MouseButtonState.Pressed;

                // Only look at mouse input reports that truly come from a mouse (and is not an up or deactivate) and it
                // must be pressed state if a move (we don't fire stylus inair moves currently)
                if (mouseEventArgs.StylusDevice != null &&
                    e.StagingItem.Input.RoutedEvent != Mouse.PreviewMouseUpEvent)
                    return;

                if (e.StagingItem.Input.RoutedEvent == Mouse.PreviewMouseMoveEvent)
                {
                    if (!leftButtonDown)
                        return;
                    stylusActions = RawStylusActions.Move;
                }

                if (e.StagingItem.Input.RoutedEvent == Mouse.PreviewMouseDownEvent)
                {
                    var mouseButtonEventArgs = mouseEventArgs as MouseButtonEventArgs;
                    if (mouseButtonEventArgs.ChangedButton != MouseButton.Left)
                        return;
                    stylusActions = RawStylusActions.Down;
                }

                if (e.StagingItem.Input.RoutedEvent == Mouse.PreviewMouseUpEvent)
                {
                    var mouseButtonEventArgs = mouseEventArgs as MouseButtonEventArgs;
                    if (mouseButtonEventArgs.ChangedButton != MouseButton.Left)
                        return;
                    stylusActions = RawStylusActions.Up;
                }

                timestamp = mouseEventArgs.Timestamp;

                if (mouseDevice.DirectlyOver is not Visual directlyOverVisual) return;

                // 
                // Take the presentation source which is associated to the directly over element.
                source = PresentationSource.CriticalFromVisual(directlyOverVisual);
            }

            if (source != null &&
                source.CompositionTarget != null &&
                !source.CompositionTarget.IsDisposed)
            {
                var directlyOver = mouseDevice.DirectlyOver;
                var packetStatus =
                    (leftButtonDown ? 1 : 0) | (rightButtonDown ? 9 : 0); // pen tip down == 1, barrel = 8
                var ptClient = mouseDevice.GetPosition(source.RootVisual as IInputElement);
                ptClient = source.CompositionTarget.TransformToDevice.Transform(ptClient);

                var buttons = (leftButtonDown ? 1 : 0) | (rightButtonDown ? 3 : 0);
                int[] data = [(int)ptClient.X, (int)ptClient.Y, packetStatus, buttons];
                RawStylusInputReport inputReport = new(
                    InputMode.Foreground,
                    timestamp,
                    source,
                    stylusActions,
                    () => { return MousePointDescription; },
                    0, 0,
                    data);

                var manager =
                    StylusLogic.GetCurrentStylusLogicAs<PointerLogic>()?.GetManagerForSource(source);

                // Avoid re-entrancy due to lock() being used.
                using (Dispatcher.CurrentDispatcher.DisableProcessing())
                {
                    // Call plugins (does enter/leave and FireCustomData as well)
                    _activeMousePlugInCollection =
                        manager?.InvokeStylusPluginCollectionForMouse(inputReport, directlyOver,
                            _activeMousePlugInCollection);
                }
            }
        }
    }
}