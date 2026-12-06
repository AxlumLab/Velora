// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls;

internal class ContainerTracking<T>
{
    internal ContainerTracking(T container)
    {
        Container = container;
    }

    internal T Container { get; }

    internal ContainerTracking<T> Next { get; private set; }

    internal ContainerTracking<T> Previous { get; private set; }

    internal void StartTracking(ref ContainerTracking<T> root)
    {
        // Add the node to the root
        root?.Previous = this;

        Next = root;
        root = this;
    }

    internal void StopTracking(ref ContainerTracking<T> root)
    {
        // Unhook the node from the list
        Previous?.Next = Next;

        Next?.Previous = Previous;

        // Update the root reference
        if (root == this) root = Next;

        // Clear the node's references
        Previous = null;
        Next = null;
    }


    [Conditional("DEBUG")]
    internal void Debug_AssertIsInList(ContainerTracking<T> root)
    {
#if DEBUG
        Debug.Assert(IsInList(root), "This container should be in the tracking list.");
#endif
    }

    [Conditional("DEBUG")]
    internal void Debug_AssertNotInList(ContainerTracking<T> root)
    {
#if DEBUG
        Debug.Assert(!IsInList(root), "This container shouldn't be in our tracking list");
#endif
    }

#if DEBUG
    private bool IsInList(ContainerTracking<T> root)
    {
        var node = root;

        while (node != null)
        {
            if (node == this) return true;

            node = node.Next;
        }

        return false;
    }
#endif
}