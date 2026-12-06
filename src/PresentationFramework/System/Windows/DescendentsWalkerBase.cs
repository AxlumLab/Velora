// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Media;
using MS.Utility;

namespace System.Windows;

internal class DescendentsWalkerBase
{
    internal FrugalStructList<DependencyObject> _nodes;
    internal TreeWalkPriority _priority;
    internal int _recursionDepth;


    internal DependencyObject _startNode;

    protected DescendentsWalkerBase(TreeWalkPriority priority)
    {
        _startNode = null;
        _priority = priority;
        _recursionDepth = 0;
        _nodes = new FrugalStructList<DependencyObject>();
    }


    internal bool WasVisited(DependencyObject d)
    {
        var ancestor = d;

        while (ancestor != _startNode && ancestor != null)
        {
            DependencyObject logicalParent;

            if (ancestor is FrameworkElement fe)
            {
                logicalParent = fe.Parent;
                // FrameworkElement
                var dependencyObjectParent = VisualTreeHelper.GetParent(fe);
                if (dependencyObjectParent != null && logicalParent != null && dependencyObjectParent != logicalParent)
                    return _nodes.Contains(ancestor);

                // Follow visual tree if not null otherwise we follow logical tree
                if (dependencyObjectParent != null)
                {
                    ancestor = dependencyObjectParent;
                    continue;
                }
            }
            else
            {
                // FrameworkContentElement
                var ancestorFCE = ancestor as FrameworkContentElement;
                logicalParent = ancestorFCE?.Parent;
            }

            ancestor = logicalParent;
        }

        return ancestor != null;
    }
}

internal enum TreeWalkPriority
{
    LogicalTree,

    VisualTree
}