// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using MS.Internal;
using MS.Internal.KnownBoxes;
using MS.Utility;

namespace System.Windows;

public sealed class EventRoute
{
    // Stores the branching nodes in the route
    // that need to be backtracked while 
    // augmenting the route
    private Stack<BranchNode> _branchNodeStack;

    // Stores the routed event handlers to be 
    // invoked for the associated RoutedEvent
    private FrugalStructList<RouteItem> _routeItemList;


    // Stores Source Items for separated trees
    private FrugalStructList<SourceItem> _sourceItemList;

    public EventRoute(RoutedEvent routedEvent)
    {
        ArgumentNullException.ThrowIfNull(routedEvent);

        RoutedEvent = routedEvent;

        // Changed the initialization size to 16 
        // to achieve performance gain based 
        // on standard app behavior
        _routeItemList = new FrugalStructList<RouteItem>(16);
        _sourceItemList = new FrugalStructList<SourceItem>(16);
    }


    // Return associated RoutedEvent
    internal RoutedEvent RoutedEvent { get; set; }


    public void Add(object target, Delegate handler, bool handledEventsToo)
    {
        ArgumentNullException.ThrowIfNull(target);

        ArgumentNullException.ThrowIfNull(handler);

        RouteItem routeItem = new(target, new RoutedEventHandlerInfo(handler, handledEventsToo));

        _routeItemList.Add(routeItem);
    }

    internal void InvokeHandlers(object source, RoutedEventArgs args)
    {
        InvokeHandlersImpl(source, args, false);
    }

    internal void ReInvokeHandlers(object source, RoutedEventArgs args)
    {
        InvokeHandlersImpl(source, args, true);
    }

    private void InvokeHandlersImpl(object source, RoutedEventArgs args, bool reRaised)
    {
        ArgumentNullException.ThrowIfNull(source);

        ArgumentNullException.ThrowIfNull(args);

        if (args.Source == null) throw new ArgumentException(SR.SourceNotSet);

        if (args.RoutedEvent != RoutedEvent) throw new ArgumentException(SR.Mismatched_RoutedEvent);

        // Check RoutingStrategy to know the order of invocation
        if (args.RoutedEvent.RoutingStrategy is RoutingStrategy.Bubble or
            RoutingStrategy.Direct)
        {
            var endSourceChangeIndex = 0;

            // If the RoutingStrategy of the associated is 
            // Bubble the handlers for the last target 
            // added are the last ones invoked
            // Invoke class listeners
            for (var i = 0; i < _routeItemList.Count; i++)
            {
                // Query for new source only if we are 
                // past the range of the previous source change
                if (i >= endSourceChangeIndex)
                {
                    // Get the source at this point in the bubble route and also 
                    // the index at which this source change seizes to apply
                    var newSource = GetBubbleSource(i, out endSourceChangeIndex);

                    // Set appropriate source
                    // The first call to setsource seems redundant 
                    // but is necessary because the source could have 
                    // been modified during BuildRoute call and hence 
                    // may need to be reset to the original source.
                    // Note: we skip this logic if reRaised is set, which is done when we're trying
                    //       to convert MouseDown/Up into a MouseLeft/RightButtonDown/Up
                    if (!reRaised)
                    {
                        if (newSource == null)
                            args.Source = source;
                        else
                            args.Source = newSource;
                    }
                }

                // Invoke listeners

                var traceRoutedEventIsEnabled = TraceRoutedEvent.IsEnabled;
                if (traceRoutedEventIsEnabled)
                    TraceRoutedEvent.Trace(
                        TraceEventType.Start,
                        TraceRoutedEvent.InvokeHandlers,
                        _routeItemList[i].Target, args, BooleanBoxes.Box(args.Handled));

                _routeItemList[i].InvokeHandler(args);

                if (traceRoutedEventIsEnabled)
                    TraceRoutedEvent.Trace(
                        TraceEventType.Stop,
                        TraceRoutedEvent.InvokeHandlers,
                        _routeItemList[i].Target, args, BooleanBoxes.Box(args.Handled));
            }
        }
        else
        {
            var startSourceChangeIndex = _routeItemList.Count;
            var endTargetIndex = _routeItemList.Count - 1;
            int startTargetIndex;

            // If the RoutingStrategy of the associated is 
            // Tunnel the handlers for the last target 
            // added are the first ones invoked
            while (endTargetIndex >= 0)
            {
                // For tunnel events we need to invoke handlers for the last target first. 
                // However the handlers for that individual target must be fired in the right order. 
                // Eg. Class Handlers must be fired before Instance Handlers.
                var currTarget = _routeItemList[endTargetIndex].Target;
                for (startTargetIndex = endTargetIndex; startTargetIndex >= 0; startTargetIndex--)
                    if (_routeItemList[startTargetIndex].Target != currTarget)
                        break;

                for (var i = startTargetIndex + 1; i <= endTargetIndex; i++)
                {
                    // Query for new source only if we are 
                    // past the range of the previous source change
                    if (i < startSourceChangeIndex)
                    {
                        // Get the source at this point in the tunnel route and also 
                        // the index at which this source change seizes to apply
                        var newSource = GetTunnelSource(i, out startSourceChangeIndex);

                        // Set appropriate source
                        // The first call to setsource seems redundant 
                        // but is necessary because the source could have 
                        // been modified during BuildRoute call and hence 
                        // may need to be reset to the original source.
                        if (newSource == null)
                            args.Source = source;
                        else
                            args.Source = newSource;
                    }


                    var traceRoutedEventIsEnabled = TraceRoutedEvent.IsEnabled;
                    if (traceRoutedEventIsEnabled)
                        TraceRoutedEvent.Trace(
                            TraceEventType.Start,
                            TraceRoutedEvent.InvokeHandlers,
                            _routeItemList[i].Target, args, BooleanBoxes.Box(args.Handled));

                    // Invoke listeners
                    _routeItemList[i].InvokeHandler(args);

                    if (traceRoutedEventIsEnabled)
                        TraceRoutedEvent.Trace(
                            TraceEventType.Stop,
                            TraceRoutedEvent.InvokeHandlers,
                            _routeItemList[i].Target, args, BooleanBoxes.Box(args.Handled));
                }

                endTargetIndex = startTargetIndex;
            }
        }
    }

    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public void PushBranchNode(object node, object source)
    {
        BranchNode branchNode = new()
        {
            Node = node,
            Source = source
        };

        (_branchNodeStack ??= new Stack<BranchNode>(1)).Push(branchNode);
    }

    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public object PopBranchNode()
    {
        if (_branchNodeStack is { Count: > 0 } stack) return stack.Pop().Node;

        return null;
    }

    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public object PeekBranchNode()
    {
        if (_branchNodeStack is { Count: > 0 } stack) return stack.Peek().Node;

        return null;
    }

    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public object PeekBranchSource()
    {
        if (_branchNodeStack is { Count: > 0 } stack) return stack.Peek().Source;

        return null;
    }

    // Add the given source to the source item list
    // indicating what the source will be this point 
    // onwards in the route
    internal void AddSource(object source)
    {
        var startIndex = _routeItemList.Count;
        _sourceItemList.Add(new SourceItem(startIndex, source));
    }

    // Determine what the RoutedEventArgs.Source should be, at this
    // point in the bubble. Also the endIndex output parameter tells 
    // you the exact index of the handlersList at which this source 
    // change ceases to apply
    private object GetBubbleSource(int index, out int endIndex)
    {
        // If the Source never changes during the route execution,
        // then we're done (just return null).
        if (_sourceItemList.Count == 0)
        {
            endIndex = _routeItemList.Count;
            return null;
        }

        // Similarly, if we're not to the point of the route of the first Source
        // change, simply return null.
        if (index < _sourceItemList[0].StartIndex)
        {
            endIndex = _sourceItemList[0].StartIndex;
            return null;
        }

        // See if we should be using one of the intermediate
        // sources
        for (var i = 0; i < _sourceItemList.Count - 1; i++)
            if (index >= _sourceItemList[i].StartIndex &&
                index < _sourceItemList[i + 1].StartIndex)
            {
                endIndex = _sourceItemList[i + 1].StartIndex;
                return _sourceItemList[i].Source;
            }

        // If we get here, we're on the last one,
        // so return that.            
        endIndex = _routeItemList.Count;
        return _sourceItemList[^1].Source;
    }

    // Determine what the RoutedEventArgs.Source should be, at this
    // point in the tunnel. Also the startIndex output parameter tells 
    // you the exact index of the handlersList at which this source 
    // change starts to apply
    private object GetTunnelSource(int index, out int startIndex)
    {
        // If the Source never changes during the route execution,
        // then we're done (just return null).
        if (_sourceItemList.Count == 0)
        {
            startIndex = 0;
            return null;
        }

        // Similarly, if we're past the point of the route of the first Source
        // change, simply return null.
        if (index < _sourceItemList[0].StartIndex)
        {
            startIndex = 0;
            return null;
        }

        // See if we should be using one of the intermediate
        // sources
        for (var i = 0; i < _sourceItemList.Count - 1; i++)
            if (index >= _sourceItemList[i].StartIndex &&
                index < _sourceItemList[i + 1].StartIndex)
            {
                startIndex = _sourceItemList[i].StartIndex;
                return _sourceItemList[i].Source;
            }

        // If we get here, we're on the last one, so return that.            
        startIndex = _sourceItemList[^1].StartIndex;
        return _sourceItemList[^1].Source;
    }

    internal void Clear()
    {
        RoutedEvent = null;

        _routeItemList.Clear();

        _branchNodeStack?.Clear();

        _sourceItemList.Clear();
    }

    // A BranchNode indicates a point in the tree where the logical and
    // visual structure might diverge.  When building a route, we store
    // this branch node for every logical link we find.  Along with the
    // node where the possible divergence occurred, we store the source
    // that the event should use.  This is so that the source of an
    // event will always be in the logical tree of the element handling
    // the event.
    private struct BranchNode
    {
        public object Node;
        public object Source;
    }
}