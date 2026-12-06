// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.PresentationFramework;

// SafeSecurityHelper

namespace System.Windows;

internal static class BroadcastEventHelper
{
    private static readonly VisitedCallback<BroadcastEventData> BroadcastDelegate = OnBroadcastCallback;

    internal static void AddLoadedCallback(DependencyObject d, DependencyObject logicalParent)
    {
        Debug.Assert(d is FrameworkElement or FrameworkContentElement);

        DispatcherOperationCallback loadedCallback = BroadcastLoadedEvent;

        // Add the pending loaded event information to the MediaContext's pending
        // LoadedOrUnloadedCallbacks list so these can be called pre render
        var loadedOp = MediaContext.From(d.Dispatcher).AddLoadedOrUnloadedCallback(loadedCallback, d);

        // Post to the dispatcher queue as a backup to fire the broadcast
        // event in case the tree change never triggers a Layout
        var operation = d.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, loadedCallback, d);

        // Set the LoadedPending property
        d.SetValue(FrameworkElement.LoadedPendingPropertyKey, new object[] { loadedOp, operation, logicalParent });
    }

    internal static void RemoveLoadedCallback(DependencyObject d, object[] loadedPending)
    {
        Debug.Assert(d is FrameworkElement or FrameworkContentElement);

        if (loadedPending != null)
        {
            Debug.Assert(loadedPending.Length == 3);

            // Clear the LoadedPending property
            d.ClearValue(FrameworkElement.LoadedPendingPropertyKey);

            // If the dispatcher operation is pending abort it
            var operation = (DispatcherOperation)loadedPending[1];
            if (operation.Status == DispatcherOperationStatus.Pending) operation.Abort();

            // Remove the pending loaded information from the MediaContext's pending
            // LoadedOrUnloadedCallbacks list
            MediaContext.From(d.Dispatcher).RemoveLoadedOrUnloadedCallback((LoadedOrUnloadedOperation)loadedPending[0]);
        }
    }

    internal static void AddUnloadedCallback(DependencyObject d, DependencyObject logicalParent)
    {
        Debug.Assert(d is FrameworkElement or FrameworkContentElement);

        DispatcherOperationCallback unloadedCallback = BroadcastUnloadedEvent;

        // Add the pending unloaded event information to the MediaContext's pending
        // LoadedOrUnloadedCallbacks list so these can be called pre render
        var unloadedOp = MediaContext.From(d.Dispatcher).AddLoadedOrUnloadedCallback(unloadedCallback, d);

        // Post to the dispatcher queue as a backup to fire the broadcast
        // event in case the tree change never triggers a Layout
        var operation = d.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, unloadedCallback, d);

        // Set the UnloadedPending property
        d.SetValue(FrameworkElement.UnloadedPendingPropertyKey, new object[] { unloadedOp, operation, logicalParent });
    }

    internal static void RemoveUnloadedCallback(DependencyObject d, object[] unloadedPending)
    {
        Debug.Assert(d is FrameworkElement or FrameworkContentElement);

        if (unloadedPending != null)
        {
            Debug.Assert(unloadedPending.Length == 3);

            // Clear the UnloadedPending property
            d.ClearValue(FrameworkElement.UnloadedPendingPropertyKey);

            // If the dispatcher operation is pending abort it
            var operation = (DispatcherOperation)unloadedPending[1];
            if (operation.Status == DispatcherOperationStatus.Pending) operation.Abort();

            // Remove the pending unloaded information from the MediaContext's pending
            // LoadedOrUnloadedCallbacks list
            MediaContext.From(d.Dispatcher)
                .RemoveLoadedOrUnloadedCallback((LoadedOrUnloadedOperation)unloadedPending[0]);
        }
    }

    internal static void BroadcastLoadedOrUnloadedEvent(
        DependencyObject d,
        DependencyObject oldParent,
        DependencyObject newParent)
    {
        // Added to a tree
        if (oldParent == null && newParent != null)
        {
            if (IsLoadedHelper(newParent))
                // Broadcast Loaded event if your new parent is loaded
                // Note that this broadcast will take place when you are
                // attached to your loaded visual parent
                FireLoadedOnDescendentsHelper(d);
        }
        // Removed from a tree
        else if (oldParent != null && newParent == null)
        {
            if (IsLoadedHelper(oldParent))
                // Broadcast Unloaded event if your old parent was loaded
                // Note that this broadcast will take place when you are
                // detached from your loaded visual parent
                FireUnloadedOnDescendentsHelper(d);
        }
    }

    internal static object BroadcastLoadedEvent(object root)
    {
        var rootDO = (DependencyObject)root;

        var loadedPending = (object[])rootDO.GetValue(FrameworkElement.LoadedPendingProperty);

        // The LoadedPendingProperty must be set if we have reached this far
        Debug.Assert(loadedPending != null && loadedPending.Length == 3,
            "The LoadedPendingProperty must be set if we have reached this far");

        var isLoaded = IsLoadedHelper(rootDO);

        // Remove the Loaded callback from the MediaContext's queue
        RemoveLoadedCallback(rootDO, loadedPending);

        BroadcastLoadedSynchronously(rootDO, isLoaded);

        return null;
    }

    internal static void BroadcastLoadedSynchronously(DependencyObject rootDO, bool isLoaded)
    {
        // It is possible that the loaded broadcast for a parent caused you to be loaded before
        // your broadcast item got dequeued. In that case simply ignore the operation
        if (!isLoaded)
            // Broadcast the Loaded event
            BroadcastEvent(rootDO, FrameworkElement.LoadedEvent);
    }

    internal static object BroadcastUnloadedEvent(object root)
    {
        var rootDO = (DependencyObject)root;

        var unloadedPending = (object[])rootDO.GetValue(FrameworkElement.UnloadedPendingProperty);

        // The UnloadedPendingProperty must be set if we have reached this far
        Debug.Assert(unloadedPending != null && unloadedPending.Length == 3,
            "The UnloadedPendingProperty must be set if we have reached this far");

        var isLoaded = IsLoadedHelper(rootDO);

        // Remove the Unloaded callback from the MediaContext's queue
        RemoveUnloadedCallback(rootDO, unloadedPending);

        BroadcastUnloadedSynchronously(rootDO, isLoaded);

        return null;
    }

    internal static void BroadcastUnloadedSynchronously(DependencyObject rootDO, bool isLoaded)
    {
        // It is possible that the unloaded broadcast for a parent caused you to be unloaded before
        // your broadcast item got dequeued. In that case simply ignore the operation
        if (isLoaded)
            // Broadcast the Unloaded event
            BroadcastEvent(rootDO, FrameworkElement.UnloadedEvent);
    }

    private static void BroadcastEvent(DependencyObject root, RoutedEvent routedEvent)
    {
        // Broadcast to the tree and collect the set of nodes
        // on which we need fire the Loaded event
        List<DependencyObject> eventRoute = new();

        // Create a DescendentsWalker for the broadcast
        DescendentsWalker<BroadcastEventData> walker = new(
            TreeWalkPriority.VisualTree, BroadcastDelegate, new BroadcastEventData(root, routedEvent, eventRoute));

        // Start the walk down
        walker.StartWalk(root);

        // Iterate and raise the event on each of the nodes in the tree
        for (var i = 0; i < eventRoute.Count; i++)
        {
            var d = eventRoute[i];
            RoutedEventArgs args = new(routedEvent, d);
            FrameworkObject fo = new(d, true /*throwIfNeither*/);

            if (routedEvent == FrameworkElement.LoadedEvent)
                fo.OnLoaded(args);
            else
                fo.OnUnloaded(args);
        }
    }

    // Callback on visiting each node in the descendency during a broadcast event
    private static bool OnBroadcastCallback(DependencyObject d, BroadcastEventData data, bool visitedViaVisualTree)
    {
        var root = data.Root;
        var routedEvent = data.RoutedEvent;
        var eventRoute = data.EventRoute;

        // If this is a FrameworkElement            
        if (d is FrameworkElement fe)
        {
            if (fe != root && routedEvent == FrameworkElement.LoadedEvent && fe.UnloadedPending != null)
            {
                // If there is a pending Unloaded event wait till we've broadcast 
                // that event before we can fire the new Loaded event.

                fe.FireLoadedOnDescendentsInternal();
            }
            else if (fe != root && routedEvent == FrameworkElement.UnloadedEvent && fe.LoadedPending != null)
            {
                // If there is a pending Loaded event abort it because we are now 
                // being Unloaded.

                RemoveLoadedCallback(fe, fe.LoadedPending);
            }
            else
            {
                if (fe != root)
                {
                    if (routedEvent == FrameworkElement.LoadedEvent && fe.LoadedPending != null)
                        // If there is a pending Loaded event abort it because we are now 
                        // being Loaded.
                        RemoveLoadedCallback(fe, fe.LoadedPending);
                    else if (routedEvent == FrameworkElement.UnloadedEvent && fe.UnloadedPending != null)
                        // If there is a pending Unloaded event abort it because we are now 
                        // being Unloaded.
                        RemoveUnloadedCallback(fe, fe.UnloadedPending);
                }

                // If element has handlers fire the event and continue to walk down the tree
                if (fe.SubtreeHasLoadedChangeHandler)
                {
                    // We cannot assert this condition here for the following reason.
                    // If the [Un]LoadedHandler is added to the current node after the parent
                    // for this node has been [Un]Loaded but before the current node has been [Un]Loaded
                    // (example: within the [Un]Loaded handler for the parent), then the IsLoaded
                    // cache on the current node has been updated to match that of the parent,
                    // and this Assert will be violated. See BroadcastEventHelper.UpdateHasHandlerFlag
                    // for further description.
                    // Debug.Assert(IsLoaded == [false/true],
                    //     "Element should have been [Un]loaded before it is [Un]Loaded back again");

                    fe.IsLoadedCache = routedEvent == FrameworkElement.LoadedEvent;

                    eventRoute.Add(fe);

                    // Continue walk down subtree
                    return true;
                }
            }
        }
        else
        {
            // If this is a FrameworkContentElement
            var fce = (FrameworkContentElement)d;

            if (fce != root && routedEvent == FrameworkElement.LoadedEvent && fce.UnloadedPending != null)
            {
                // If there is a pending Unloaded event wait till we've broadcast 
                // that event before we can fire the new Loaded event.

                fce.FireLoadedOnDescendentsInternal();
            }
            else if (fce != root && routedEvent == FrameworkElement.UnloadedEvent && fce.LoadedPending != null)
            {
                // If there is a pending Loaded event abort it because we are now 
                // being Unloaded.

                RemoveLoadedCallback(fce, fce.LoadedPending);
            }
            else
            {
                if (fce != root)
                {
                    if (routedEvent == FrameworkElement.LoadedEvent && fce.LoadedPending != null)
                        // If there is a pending Loaded event abort it because we are now 
                        // being Loaded.
                        RemoveLoadedCallback(fce, fce.LoadedPending);
                    else if (routedEvent == FrameworkElement.UnloadedEvent && fce.UnloadedPending != null)
                        // If there is a pending Unloaded event abort it because we are now 
                        // being Unloaded.
                        RemoveUnloadedCallback(fce, fce.UnloadedPending);
                }

                // If element has handlers fire the event and continue to walk down the tree
                if (fce.SubtreeHasLoadedChangeHandler)
                {
                    // We cannot assert this condition here for the following reason.
                    // If the [Un]LoadedHandler is added to the current node after the parent
                    // for this node has been [Un]Loaded but before the current node has been [Un]Loaded
                    // (example: within the [Un]Loaded handler for the parent), then the IsLoaded
                    // cache on the current node has been updated to match that of the parent,
                    // and this Assert will be violated. See BroadcastEventHelper.UpdateHasHandlerFlag
                    // for further description.
                    // Debug.Assert(IsLoaded == [false/true],
                    //     "Element should have been [Un]loaded before it is [Un]Loaded back again");

                    fce.IsLoadedCache = routedEvent == FrameworkElement.LoadedEvent;

                    eventRoute.Add(fce);

                    // Continue walk down subtree
                    return true;
                }
            }
        }

        // Stop walk down subtree
        return false;
    }

    private static bool SubtreeHasLoadedChangeHandlerHelper(DependencyObject d)
    {
        if (d is FrameworkElement fe) return fe.SubtreeHasLoadedChangeHandler;

        if (d is FrameworkContentElement fce) return fce.SubtreeHasLoadedChangeHandler;
        return false;
    }

    private static void FireLoadedOnDescendentsHelper(DependencyObject d)
    {
        if (d is FrameworkElement fe)
            fe.FireLoadedOnDescendentsInternal();
        else
            ((FrameworkContentElement)d).FireLoadedOnDescendentsInternal();
    }

    private static void FireUnloadedOnDescendentsHelper(DependencyObject d)
    {
        if (d is FrameworkElement fe)
            fe.FireUnloadedOnDescendentsInternal();
        else
            ((FrameworkContentElement)d).FireUnloadedOnDescendentsInternal();
    }

    private static bool IsLoadedHelper(DependencyObject d)
    {
        FrameworkObject fo = new(d);
        return fo.IsLoaded;
    }

    // Helper method that recursively queries the parents to see if they are loaded.
    // This method is invoked only when the loaded cache on the given node isn't valid.
    internal static bool IsParentLoaded(DependencyObject d)
    {
        FrameworkObject fo = new(d);
        var parent = fo.EffectiveParent;

        if (parent != null) return IsLoadedHelper(parent);

        if (d is Visual visual)
            // If parent is null then this is the root element
            return SafeSecurityHelper.IsConnectedToPresentationSource(visual);

        if (d is Visual3D visual3D)
        {
            // IsConnectedToPresentationSource could also be modified to take
            // a DO - instead though we'll just get the containing visual2D for
            // this 3D object.
            visual = VisualTreeHelper.GetContainingVisual2D(visual3D);
            if (visual != null) return SafeSecurityHelper.IsConnectedToPresentationSource(visual);

            return false;
        }

        return false;
    }


    internal static FrameworkElementFactory GetFEFTreeRoot(DependencyObject templatedParent)
    {
        FrameworkObject fo = new(templatedParent, true);

        Debug.Assert(fo.IsFE);

        var templatedParentTemplate = fo.FE.TemplateInternal;
        var fefTree = templatedParentTemplate.VisualTree;

        return fefTree;
    }

    internal static void AddOrRemoveHasLoadedChangeHandlerFlag(
        DependencyObject d,
        DependencyObject oldParent,
        DependencyObject newParent)
    {
        var hasLoadChangedHandler = SubtreeHasLoadedChangeHandlerHelper(d);

        if (hasLoadChangedHandler)
        {
            // Attaching to a Parent
            if (oldParent == null && newParent != null)
                // Subtree with a handler got added
                AddHasLoadedChangeHandlerFlagInAncestry(newParent);

            // Detaching from a Parent
            else if (oldParent != null && newParent == null)
                // Subtree with a handler got removed
                RemoveHasLoadedChangeHandlerFlagInAncestry(oldParent);
        }
    }

    internal static void AddHasLoadedChangeHandlerFlagInAncestry(DependencyObject d)
    {
        UpdateHasLoadedChangeHandlerFlagInAncestry(d, true);
    }

    internal static void RemoveHasLoadedChangeHandlerFlagInAncestry(DependencyObject d)
    {
        UpdateHasLoadedChangeHandlerFlagInAncestry(d, false);
    }

    private static bool AreThereLoadedChangeHandlersInSubtree(ref FrameworkObject fo)
    {
        // HasHandler flag can be evaluated only for a FE/FCE.
        if (!fo.IsValid)
            return false;

        if (fo.ThisHasLoadedChangeEventHandler)
            return true;

        if (fo.IsFE)
        {
            // Check if any of your visual children have the flag set
            var v = (Visual)fo.FE;
            var count = VisualTreeHelper.GetChildrenCount(v);

            for (var i = 0; i < count; i++)
                if (VisualTreeHelper.GetChild(v, i) is FrameworkElement child && child.SubtreeHasLoadedChangeHandler)
                    return true;
        }

        // Check if any of your logical children have the flag set
        foreach (var o in LogicalTreeHelper.GetChildren(fo.DO))
            if (o is DependencyObject child && SubtreeHasLoadedChangeHandlerHelper(child))
                return true;

        return false;
    }

    private static void UpdateHasLoadedChangeHandlerFlagInAncestry(DependencyObject d, bool addHandler)
    {
        FrameworkObject fo = new(d);

        if (!addHandler)
            if (AreThereLoadedChangeHandlersInSubtree(ref fo))
                return; // done

        if (fo.IsValid)
        {
            if (fo.SubtreeHasLoadedChangeHandler != addHandler)
            {
                var coreParent = fo.IsFE ? VisualTreeHelper.GetParent(fo.FE) : null;
                var logicalParent = fo.Parent;
                DependencyObject parent = null;

                fo.SubtreeHasLoadedChangeHandler = addHandler;

                // Propagate the change to your visual ancestry
                if (coreParent != null)
                {
                    UpdateHasLoadedChangeHandlerFlagInAncestry(coreParent, addHandler);
                    parent = coreParent;
                }

                // Propagate the change to your logical ancestry
                if (logicalParent != null && logicalParent != coreParent)
                {
                    UpdateHasLoadedChangeHandlerFlagInAncestry(logicalParent, addHandler);
                    if (fo.IsFCE)
                        parent = logicalParent;
                }

                // Propagate the change to your mentor, if any
                if (logicalParent == null && coreParent == null)
                {
                    parent = Helper.FindMentor(fo.DO.InheritanceContext);
                    if (parent != null) fo.ChangeSubtreeHasLoadedChangedHandler(parent);
                }

                if (addHandler)
                {
                    // The HasLoadedChangeHandler flag is used for two purposes.
                    // 1. To indicate that the sub-tree starting at the current node has
                    //    handlers for Loaded / Unloaded event.  So broadcast logic
                    //    can walk down that path to fire the events.
                    // 2. To indicate that the IsLoaded cache on the node is valid.

                    // If we are adding a handler:
                    // On the POP side of the recursion, as we come back down from the root,
                    // pull the value of IsLoadedCache from the parent in to the child.
                    if (fo.IsFE)
                        UpdateIsLoadedCache(fo.FE, parent);
                    else
                        UpdateIsLoadedCache(fo.FCE, parent);
                }
            }
        }
        else // neither a FE or an FCE
        {
            DependencyObject coreParent = null;

            // This is neither an FE nor and FCE
            // Propagate the change to your visual ancestry
            if (d is Visual v)
                coreParent = VisualTreeHelper.GetParent(v);
            else if (d is ContentElement ce)
                coreParent = ContentOperations.GetParent(ce);
            else if (d is Visual3D v3D) coreParent = VisualTreeHelper.GetParent(v3D);

            if (coreParent != null) UpdateHasLoadedChangeHandlerFlagInAncestry(coreParent, addHandler);
        }
    }

    private static void UpdateIsLoadedCache(
        FrameworkElement fe,
        DependencyObject parent)
    {
        if (fe.GetValue(FrameworkElement.LoadedPendingProperty) == null)
        {
            // Propagate the change to your visual ancestry
            if (parent != null)
                fe.IsLoadedCache = IsLoadedHelper(parent);

            // This is the root visual.
            else if (SafeSecurityHelper.IsConnectedToPresentationSource(fe))
                fe.IsLoadedCache = true;
            else
                fe.IsLoadedCache = false;
        }
        else
        {
            // Clear the cache if Loaded is pending
            fe.IsLoadedCache = false;
        }
    }

    private static void UpdateIsLoadedCache(
        FrameworkContentElement fce,
        DependencyObject parent)
    {
        if (fce.GetValue(FrameworkElement.LoadedPendingProperty) == null)
            // Propagate the change to your logical ancestry
            fce.IsLoadedCache = IsLoadedHelper(parent);
        else
            // Clear the cache if Loaded is pending
            fce.IsLoadedCache = false;
    }

    private struct BroadcastEventData
    {
        internal BroadcastEventData(DependencyObject root, RoutedEvent routedEvent, List<DependencyObject> eventRoute)
        {
            Root = root;
            RoutedEvent = routedEvent;
            EventRoute = eventRoute;
        }

        internal readonly DependencyObject Root;
        internal readonly RoutedEvent RoutedEvent;
        internal readonly List<DependencyObject> EventRoute;
    }
}