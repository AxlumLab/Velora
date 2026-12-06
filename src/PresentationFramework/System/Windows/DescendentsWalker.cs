// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace System.Windows;

internal class DescendentsWalker<T> : DescendentsWalkerBase
{
    private readonly VisitedCallback<T> _callback;

    public DescendentsWalker(TreeWalkPriority priority, VisitedCallback<T> callback) :
        this(priority, callback, default)
    {
        // Forwarding
    }

    public DescendentsWalker(TreeWalkPriority priority, VisitedCallback<T> callback, T data)
        : base(priority)
    {
        _callback = callback;
        Data = data;
    }

    protected T Data { get; }


    public void StartWalk(DependencyObject startNode)
    {
        // Don't skip starting node
        StartWalk(startNode, false);
    }

    public virtual void StartWalk(DependencyObject startNode, bool skipStartNode)
    {
        _startNode = startNode;
        var continueWalk = true;

        if (!skipStartNode)
            if (_startNode is FrameworkElement
                or FrameworkContentElement)
                // Callback for the root of the subtree
                continueWalk = _callback(_startNode, Data, _priority == TreeWalkPriority.VisualTree);

        if (continueWalk)
            // Iterate through the children of the root
            IterateChildren(_startNode);
    }

    private void IterateChildren(DependencyObject d)
    {
        _recursionDepth++;

        if (d is FrameworkElement fe)
        {
            var hasLogicalChildren = fe.HasLogicalChildren;

            // FrameworkElement have both a visual and a logical tree.
            //  Sometimes we want to hit Visual first, sometimes Logical.

            if (_priority == TreeWalkPriority.VisualTree)
                WalkFrameworkElementVisualThenLogicalChildren(fe, hasLogicalChildren);
            else if (_priority == TreeWalkPriority.LogicalTree)
                WalkFrameworkElementLogicalThenVisualChildren(fe, hasLogicalChildren);
            else
                Debug.Assert(false,
                    "Tree walk priority should be Visual first or Logical first - but this instance of DescendentsWalker has an invalid priority setting that's neither of the two.");
        }
        else if (d is FrameworkContentElement fce)
        {
            // FrameworkContentElement only has a logical tree, so we
            // Walk logical children
            if (fce.HasLogicalChildren) WalkLogicalChildren(null, fce, fce.LogicalChildren);
        }
        else
        {
            // Neither a FrameworkElement nor FrameworkContentElement.  See
            //  if it's a Visual and if so walk the Visual collection
            if (d is Visual v)
                WalkVisualChildren(v);
            else if (d is Visual3D v3D) WalkVisualChildren(v3D);
        }

        _recursionDepth--;
    }

    private void WalkVisualChildren(Visual v)
    {
        v.IsVisualChildrenIterationInProgress = true;

        try
        {
            var count = v.InternalVisual2DOr3DChildrenCount;
            for (var i = 0; i < count; i++)
            {
                var childVisual = v.InternalGet2DOr3DVisualChild(i);
                if (childVisual != null)
                {
                    var visitedViaVisualTree = true;
                    VisitNode(childVisual, visitedViaVisualTree);
                }
            }
        }
        finally
        {
            v.IsVisualChildrenIterationInProgress = false;
        }
    }

    private void WalkVisualChildren(Visual3D v)
    {
        v.IsVisualChildrenIterationInProgress = true;

        try
        {
            var count = v.InternalVisual2DOr3DChildrenCount;
            for (var i = 0; i < count; i++)
            {
                var childVisual = v.InternalGet2DOr3DVisualChild(i);
                if (childVisual != null)
                {
                    var visitedViaVisualTree = true;
                    VisitNode(childVisual, visitedViaVisualTree);
                }
            }
        }
        finally
        {
            v.IsVisualChildrenIterationInProgress = false;
        }
    }

    private void WalkLogicalChildren(
        FrameworkElement feParent,
        FrameworkContentElement fceParent,
        IEnumerator logicalChildren)
    {
        if (feParent != null)
            feParent.IsLogicalChildrenIterationInProgress = true;
        else
            fceParent.IsLogicalChildrenIterationInProgress = true;

        try
        {
            if (logicalChildren != null)
                while (logicalChildren.MoveNext())
                    if (logicalChildren.Current is DependencyObject child)
                    {
                        var visitedViaVisualTree = false;
                        VisitNode(child, visitedViaVisualTree);
                    }
        }
        finally
        {
            if (feParent != null)
                feParent.IsLogicalChildrenIterationInProgress = false;
            else
                fceParent.IsLogicalChildrenIterationInProgress = false;
        }
    }

    private void WalkFrameworkElementVisualThenLogicalChildren(
        FrameworkElement feParent, bool hasLogicalChildren)
    {
        WalkVisualChildren(feParent);

        //
        // If a popup is attached to the framework element visit each popup node.
        //
        var registeredPopups = Popup.RegisteredPopupsField.GetValue(feParent);

        if (registeredPopups != null)
            foreach (var p in registeredPopups)
            {
                var visitedViaVisualTree = false;
                VisitNode(p, visitedViaVisualTree);
            }

        feParent.IsLogicalChildrenIterationInProgress = true;


        try
        {
            // Optimized variant of WalkLogicalChildren
            if (hasLogicalChildren)
            {
                var logicalChildren = feParent.LogicalChildren;
                if (logicalChildren != null)
                    while (logicalChildren.MoveNext())
                    {
                        var current = logicalChildren.Current;
                        if (current is FrameworkElement fe)
                        {
                            // For the case that both parents are identical, this node should
                            // have already been visited when walking through visual
                            // children, hence we short-circuit here
                            if (VisualTreeHelper.GetParent(fe) != fe.Parent)
                            {
                                var visitedViaVisualTree = false;
                                VisitNode(fe, visitedViaVisualTree);
                            }
                        }
                        else
                        {
                            if (current is FrameworkContentElement fce)
                            {
                                var visitedViaVisualTree = false;
                                VisitNode(fce, visitedViaVisualTree);
                            }
                        }
                    }
            }
        }
        finally
        {
            feParent.IsLogicalChildrenIterationInProgress = false;
        }
    }

    private void WalkFrameworkElementLogicalThenVisualChildren(
        FrameworkElement feParent, bool hasLogicalChildren)
    {
        if (hasLogicalChildren) WalkLogicalChildren(feParent, null, feParent.LogicalChildren);

        feParent.IsVisualChildrenIterationInProgress = true;

        try
        {
            // Optimized variant of WalkVisualChildren
            var count = feParent.InternalVisualChildrenCount;

            for (var i = 0; i < count; i++)
            {
                var child = feParent.InternalGetVisualChild(i);
                if (child is not null and FrameworkElement fe)
                    // For the case that both parents are identical, this node should
                    // have already been visited when walking through logical
                    // children, hence we short-circuit here
                    if (VisualTreeHelper.GetParent(child) != fe.Parent)
                    {
                        var visitedViaVisualTree = true;
                        VisitNode(child, visitedViaVisualTree);
                    }
            }
        }
        finally
        {
            feParent.IsVisualChildrenIterationInProgress = false;
        }

        //
        // If a popup is attached to the framework element visit each popup node.
        //
        var registeredPopups = Popup.RegisteredPopupsField.GetValue(feParent);

        if (registeredPopups != null)
            foreach (var p in registeredPopups)
            {
                var visitedViaVisualTree = false;
                VisitNode(p, visitedViaVisualTree);
            }
    }

    private void VisitNode(FrameworkElement fe, bool visitedViaVisualTree)
    {
        if (_recursionDepth <= ContextLayoutManager.s_LayoutRecursionLimit)
        {
            // For the case when the collection contains the node
            // being visted, we do not need to visit it again. Also
            // this node will not be visited another time because
            // any node can be reached at most two times, once
            // via its visual parent and once via its logical parent

            var index = _nodes.IndexOf(fe);

            // If index is not -1, then fe was in the list, remove it
            if (index != -1)
            {
                _nodes.RemoveAt(index);
            }
            else
            {
                // A node will be visited a second time only if it has
                // different non-null logical and visual parents.
                // Hence that is the only case that we need to
                // remember this node, to avoid duplicate callback for it

                var dependencyObjectParent = VisualTreeHelper.GetParent(fe);
                var logicalParent = fe.Parent;
                if (dependencyObjectParent != null && logicalParent != null && dependencyObjectParent != logicalParent)
                    _nodes.Add(fe);

                _VisitNode(fe, visitedViaVisualTree);
            }
        }
        else
        {
            // We suspect a loop here because the recursion
            // depth has exceeded the MAX_TREE_DEPTH expected
            throw new InvalidOperationException(SR.LogicalTreeLoop);
        }
    }

    private void VisitNode(DependencyObject d, bool visitedViaVisualTree)
    {
        if (_recursionDepth <= ContextLayoutManager.s_LayoutRecursionLimit)
        {
            if (d is FrameworkElement fe)
                VisitNode(fe, visitedViaVisualTree);
            else if (d is FrameworkContentElement)
                _VisitNode(d, visitedViaVisualTree);
            else
                // Iterate through the children of this node
                IterateChildren(d);
        }
        else
        {
            // We suspect a loop here because the recursion
            // depth has exceeded the MAX_TREE_DEPTH expected
            throw new InvalidOperationException(SR.LogicalTreeLoop);
        }
    }

    protected virtual void _VisitNode(DependencyObject d, bool visitedViaVisualTree)
    {
        // Callback for this node of the subtree
        var continueWalk = _callback(d, Data, visitedViaVisualTree);
        if (continueWalk)
            // Iterate through the children of this node
            IterateChildren(d);
    }
}

internal delegate bool VisitedCallback<T>(DependencyObject d, T data, bool visitedViaVisualTree);