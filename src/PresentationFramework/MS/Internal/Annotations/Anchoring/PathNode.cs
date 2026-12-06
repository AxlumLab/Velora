// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Windows;
using System.Windows.Annotations;
using System.Windows.Media;

namespace MS.Internal.Annotations.Anchoring;

internal sealed class PathNode
{
    internal static readonly DependencyProperty HiddenParentProperty =
        DependencyProperty.RegisterAttached("HiddenParent", typeof(DependencyObject), typeof(PathNode));


    // The element pointed to by this PathNode

    // The array of children of this PathNode
    private ArrayList _children = new(1);


    internal PathNode(DependencyObject node)
    {
        ArgumentNullException.ThrowIfNull(node);

        Node = node;
    }


    public DependencyObject Node { get; }

    public IList Children => _children;


    public override bool Equals(object obj)
    {
        if (obj is not PathNode otherNode)
            return false;

        return Node.Equals(otherNode.Node);
    }

    public override int GetHashCode()
    {
        if (Node == null)
            return base.GetHashCode();

        return Node.GetHashCode();
    }


    internal static PathNode BuildPathForElements(ICollection nodes)
    {
        ArgumentNullException.ThrowIfNull(nodes);

        PathNode firstPathNode = null;
        foreach (DependencyObject node in nodes)
        {
            var branch = BuildPathForElement(node);
            if (firstPathNode == null)
                firstPathNode = branch;
            else
                AddBranchToPath(firstPathNode, branch);
        }

        // make all the children readonly so we do not need to 
        // lock the PathNode when getting the children
        firstPathNode?.FreezeChildren();

        return firstPathNode;
    }


    internal static DependencyObject GetParent(DependencyObject node)
    {
        Debug.Assert(node != null, "node can not be null");

        var current = node;
        DependencyObject parent;

        while (true)
        {
            // Try for hidden parent first above all others
            parent = (DependencyObject)current.GetValue(HiddenParentProperty);

            if (parent == null)
                // Try for Visual parent
                if (current is Visual visual)
                    // This is a Visual node, get parent
                    parent = VisualTreeHelper.GetParent(visual);

            // Try for Model parent
            parent ??= LogicalTreeHelper.GetParent(current);

            // Check if located a parent, if so, check if it's the correct type
            if (parent is null
                or FrameworkElement
                or FrameworkContentElement)
                break;

            // Parent found but not of correct type, continue
            current = parent;
        }

        return parent;
    }

    private static PathNode BuildPathForElement(DependencyObject node)
    {
        Debug.Assert(node != null, "node can not be null");

        PathNode childNode = null;
        while (node != null)
        {
            PathNode pathNode = new(node);

            if (childNode != null)
                pathNode.AddChild(childNode);

            childNode = pathNode;

            // If we find a node that has the service set on it, we should stop 
            // after processing it.  For cases without a service like unit tests,
            // this node won't be found and we'll continue to the root.
            if (node.ReadLocalValue(AnnotationService.ServiceProperty) != DependencyProperty.UnsetValue)
                break;

            node = GetParent(node);
        }

        return childNode;
    }

    private static PathNode AddBranchToPath(PathNode path, PathNode branch)
    {
        Debug.Assert(path != null, "path can not be null");
        Debug.Assert(branch != null, "branch can not be null");

        // The paths must be in the same tree and therefore have the
        // same root.  
        Debug.Assert(path.Node.Equals(branch.Node), "path.Node is not equal to branch.Node");

        var fp = path;
        var sp = branch;

        // Continue down
        while (fp.Node.Equals(sp.Node) && sp._children.Count > 0)
        {
            // if the firstpath component equals the second path component
            // then we try to find the second path child component
            // inside the first path children
            var found = false;
            var branchNode = (PathNode)sp._children[0];

            foreach (PathNode fpn in fp._children)
                if (fpn.Equals(branchNode))
                {
                    // if we found one we keep moving along both the first path and the second path
                    found = true;
                    sp = branchNode;
                    fp = fpn;
                    break;
                }

            if (found)
                continue;

            // if we can not find the second path child in the first
            // path child, we then just add the second path child
            // to the set of first path children
            fp.AddChild(branchNode);
            break;
        }

        return path;
    }

    private void AddChild(object child)
    {
        _children.Add(child);
    }

    private void FreezeChildren()
    {
        foreach (PathNode node in _children) node.FreezeChildren();
        _children = ArrayList.ReadOnly(_children);
    }
}