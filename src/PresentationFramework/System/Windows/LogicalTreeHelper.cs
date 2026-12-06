// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: The LogicalTreeHelper class contains static methods that are
//  useful for performing common tasks with logical tree nodes.  There's nothing
//  here that the end user can't do themselves - but we do it for them and
//  gather them up here.
//
//

using System.Collections;
using MS.Internal.Controls;

// In order to use IEnumerator

namespace System.Windows;

/*
    public delegate bool ParentTraversalCallback(FrameworkElement parentFE, FrameworkContentElement parentFCE, object data);
    public delegate bool ChildTraversalCallback(FrameworkElement childFE, FrameworkContentElement childFCE, object child, object data);
*/

public static class LogicalTreeHelper
{
    // None


    public static DependencyObject FindLogicalNode(DependencyObject logicalTreeNode, string elementName)
    {
        ArgumentNullException.ThrowIfNull(logicalTreeNode);
        ArgumentException.ThrowIfNullOrEmpty(elementName);

        DependencyObject namedElement = null;
        DependencyObject childNode = null;

        // Check given node against named element.
        if (logicalTreeNode is IFrameworkInputElement selfNode)
            if (selfNode.Name == elementName)
                namedElement = logicalTreeNode;

        if (namedElement == null)
        {
            // Nope, the given node isn't it.  See if we can check children.
            IEnumerator childEnumerator = null;

            childEnumerator = GetLogicalChildren(logicalTreeNode);

            // If we can enumerate, check the children.
            if (childEnumerator != null)
            {
                childEnumerator.Reset();
                while (namedElement == null &&
                       childEnumerator.MoveNext())
                {
                    childNode = childEnumerator.Current as DependencyObject;

                    if (childNode != null) namedElement = FindLogicalNode(childNode, elementName);
                }
            }
        }

        // Return what we can find - may be null.
        return namedElement;
    }

    public static DependencyObject GetParent(DependencyObject current)
    {
        ArgumentNullException.ThrowIfNull(current);

        if (current is FrameworkElement fe) return fe.Parent;

        if (current is FrameworkContentElement fce) return fce.Parent;

        return null;
    }

    public static IEnumerable GetChildren(DependencyObject current)
    {
        ArgumentNullException.ThrowIfNull(current);

        if (current is FrameworkElement fe) return new EnumeratorWrapper(fe.LogicalChildren);

        if (current is FrameworkContentElement fce) return new EnumeratorWrapper(fce.LogicalChildren);

        return EnumeratorWrapper.Empty;
    }

    public static IEnumerable GetChildren(FrameworkElement current)
    {
        ArgumentNullException.ThrowIfNull(current);

        return new EnumeratorWrapper(current.LogicalChildren);
    }

    public static IEnumerable GetChildren(FrameworkContentElement current)
    {
        ArgumentNullException.ThrowIfNull(current);

        return new EnumeratorWrapper(current.LogicalChildren);
    }

    public static void BringIntoView(DependencyObject current)
    {
        ArgumentNullException.ThrowIfNull(current);

        var fe = current as FrameworkElement;
        fe?.BringIntoView();

        var fce = current as FrameworkContentElement;
        fce?.BringIntoView();
    }

    /*
        // fill this in
        public static bool WalkUpLogicalTree(DependencyObject startNode, ParentTraversalCallback callback, bool skipStart, in out object data)
        {
            FrameworkElement startFE = startNode as FrameworkElement;
            if (startFE != null)
            {
                return WalkUpLogicalTree(startFE, callback, skipStart, in out data);
            }
            else
            {
                FrameworkContentElement startFCE;
                if (startFCE != null)
                {
                    return WalkUpLogicalTree(startFCE, callback, skipStart, in out data);
                }
                else
                {
                    //  throw an exception
                }
            }
            return true;
        }

        //  fill this in
        public static bool WalkUpLogicalTree(FrameworkElement startNode, ParentTraversalCallback callback, bool skipStart, in out object data)
        {
            if (callback == null)
            {
                return false;
            }

            FrameworkContentElement parentFCE;
            FrameworkElement parentFE;
            if (!skipStart)
            {
                parentFE = startNode;
                parentFCE = null;
                if (callback(parentFE, parentFCE, in out data))
                {
                    return true;
                }
            }
            bool hasParent = FrameworkElement.GetFrameworkParent(startNode, out parentFE, out parentFCE);
            while (hasParent)
            {
                if (callback(parentFE, parentFCE, in out data))
                {
                    return true;
                }

                // No boundary or inheritance node found, continue search
                if (parentFE != null)
                {
                    hasParent = GetFrameworkParent(parentFE, out parentFE, out parentFCE);
                }
                else
                {
                    hasParent = GetFrameworkParent(parentFCE, out parentFE, out parentFCE);
                }
            }

            return false;
        }

        //  fill this in
        public static bool WalkUpLogicalTree(FrameworkContentElement startNode, ParentTraversalCallback callback, bool skipStart, in out object data)
        {
            if (callback == null)
            {
                return false;
            }

            FrameworkContentElement parentFCE;
            FrameworkElement parentFE;
            if (!skipStart)
            {
                parentFE = null;
                parentFCE = startNode;
                if (callback(parentFE, parentFCE, in out data))
                {
                    return true;
                }
            }
            bool hasParent = FrameworkElement.GetFrameworkParent(startNode, out parentFE, out parentFCE);
            while (hasParent)
            {
                if (callback(parentFE, parentFCE, in out data))
                {
                    return true;
                }

                // No boundary or inheritance node found, continue search
                if (parentFE != null)
                {
                    hasParent = GetFrameworkParent(parentFE, out parentFE, out parentFCE);
                }
                else
                {
                    hasParent = GetFrameworkParent(parentFCE, out parentFE, out parentFCE);
                }
            }

            return false;
        }

        //  fill this in
        public static bool WalkDownLogicalTree(FrameworkElement startNode, ChildTraversalCallback callback, bool skipStart, object data)
        {
            //  use descendants walker here
        }

        //  fill this in
        public static void WalkDownLogicalTree(FrameworkContentElement startNode, ChildTraversalCallback callback, bool skipStart, object data)
        {
            //  use descendants walker here
        }
    */


    // None


    // None


    // None


    internal static void AddLogicalChild(DependencyObject parent, object child)
    {
        if (child != null && parent != null)
        {
            if (parent is FrameworkElement parentFE)
            {
                parentFE.AddLogicalChild(child);
            }
            else
            {
                var parentFCE = parent as FrameworkContentElement;
                parentFCE?.AddLogicalChild(child);
            }
        }
    }

    internal static void AddLogicalChild(FrameworkElement parentFE, FrameworkContentElement parentFCE, object child)
    {
        if (child != null)
        {
            if (parentFE != null)
                parentFE.AddLogicalChild(child);
            else
                parentFCE?.AddLogicalChild(child);
        }
    }

    internal static void RemoveLogicalChild(DependencyObject parent, object child)
    {
        if (child != null && parent != null)
        {
            if (parent is FrameworkElement parentFE)
            {
                parentFE.RemoveLogicalChild(child);
            }
            else
            {
                var parentFCE = parent as FrameworkContentElement;
                parentFCE?.RemoveLogicalChild(child);
            }
        }
    }

    internal static void RemoveLogicalChild(FrameworkElement parentFE, FrameworkContentElement parentFCE, object child)
    {
        if (child != null)
        {
            Debug.Assert(parentFE != null || parentFCE != null, "Either parentFE or parentFCE should be non-null");
            if (parentFE != null)
                parentFE.RemoveLogicalChild(child);
            else
                parentFCE.RemoveLogicalChild(child);
        }
    }

    internal static IEnumerator GetLogicalChildren(DependencyObject current)
    {
        if (current is FrameworkElement fe) return fe.LogicalChildren;

        if (current is FrameworkContentElement fce) return fce.LogicalChildren;

        return EmptyEnumerator.Instance;
    }


    // None


    private class EnumeratorWrapper : IEnumerable
    {
        private static EnumeratorWrapper _emptyInstance;

        private readonly IEnumerator _enumerator;

        public EnumeratorWrapper(IEnumerator enumerator)
        {
            if (enumerator != null)
                _enumerator = enumerator;
            else
                _enumerator = EmptyEnumerator.Instance;
        }


        internal static EnumeratorWrapper Empty
        {
            get
            {
                _emptyInstance ??= new EnumeratorWrapper(null);

                return _emptyInstance;
            }
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return _enumerator;
        }
    }
}