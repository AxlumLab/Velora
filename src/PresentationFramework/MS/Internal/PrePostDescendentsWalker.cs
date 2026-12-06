// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//     A simple subclass of DescendentsWalker which introduces a second callback
//     which is called after a node's children have been visited.
//


using System.Windows;

namespace MS.Internal;

internal class PrePostDescendentsWalker<T> : DescendentsWalker<T>
{
    private readonly VisitedCallback<T> _postCallback;


    public PrePostDescendentsWalker(TreeWalkPriority priority, VisitedCallback<T> preCallback,
        VisitedCallback<T> postCallback, T data) :
        base(priority, preCallback, data)
    {
        _postCallback = postCallback;
    }


    public override void StartWalk(DependencyObject startNode, bool skipStartNode)
    {
        try
        {
            base.StartWalk(startNode, skipStartNode);
        }
        finally
        {
            if (!skipStartNode)
                if (_postCallback != null)
                    // This type checking is done in DescendentsWalker.  Doing it here
                    // keeps us consistent.
                    if (startNode is FrameworkElement or FrameworkContentElement)
                        _postCallback(startNode, Data, _priority == TreeWalkPriority.VisualTree);
        }
    }


    protected override void _VisitNode(DependencyObject d, bool visitedViaVisualTree)
    {
        try
        {
            base._VisitNode(d, visitedViaVisualTree);
        }
        finally
        {
            if (_postCallback != null) _postCallback(d, Data, visitedViaVisualTree);
        }
    }
}