// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace MS.Internal;

internal sealed class SizeLimitedCache<K, V>
{
    // the _begin and _end nodes are empty nodes marking the begin and
    // end of the list.
    private readonly Node _begin;
    private readonly Node _end;

    // the maximum nonpermanent items allowed

    // the hashtable mapping keys to nodes
    private readonly Dictionary<K, Node> _nodeLookup;


    // need to keep a separate counter for permanent items
    private int _permanentCount;

    public SizeLimitedCache(int maximumItems)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumItems);

        MaximumItems = maximumItems;
        _permanentCount = 0;

        // set up an empty list.
        // the _begin and _end nodes are empty nodes marking the begin and end of the list.
        _begin = new Node(default, default, false);
        _end = new Node(default, default, false);

        _begin.Next = _end;
        _end.Previous = _begin;

        _nodeLookup = new Dictionary<K, Node>();
    }


    public int MaximumItems { get; }


    public void Add(K key, V resource, bool isPermanent)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(resource);

        // Lookup first
        if (!_nodeLookup.TryGetValue(key, out var node))
        {
            node = new Node(key, resource, isPermanent);
            if (!isPermanent)
            {
                if (IsFull()) RemoveOldest();
                InsertAtEnd(node);
            }
            else
            {
                _permanentCount++;
            }

            _nodeLookup[key] = node;
        }
        else
        {
            if (!node.IsPermanent) RemoveFromList(node);

            if (!node.IsPermanent && isPermanent)
            {
                _permanentCount++;
            }
            else if (node.IsPermanent && !isPermanent)
            {
                _permanentCount--;
                if (IsFull()) RemoveOldest();
            }

            node.IsPermanent = isPermanent;
            node.Resource = resource;
            if (!isPermanent) InsertAtEnd(node);
        }
    }

    public void Remove(K key)
    {
        ArgumentNullException.ThrowIfNull(key);

        if (!_nodeLookup.Remove(key, out var node))
            return;

        if (!node.IsPermanent)
            RemoveFromList(node);
        else
            _permanentCount--;
    }

    public V Get(K key)
    {
        ArgumentNullException.ThrowIfNull(key);

        if (!_nodeLookup.TryGetValue(key, out var node))
            return default;

        if (!node.IsPermanent)
        {
            RemoveFromList(node);
            InsertAtEnd(node);
        }

        return node.Resource;
    }


    private void RemoveOldest()
    {
        var node = _begin.Next;

        _nodeLookup.Remove(node.Key);

        RemoveFromList(node);
    }

    private void InsertAtEnd(Node node)
    {
        node.Next = _end;
        node.Previous = _end.Previous;

        node.Previous.Next = node;
        _end.Previous = node;
    }

    private static void RemoveFromList(Node node)
    {
        node.Previous.Next = node.Next;
        node.Next.Previous = node.Previous;
    }

    private bool IsFull()
    {
        return _nodeLookup.Count - _permanentCount >= MaximumItems;
    }

    private sealed class Node
    {
        public Node(K key, V resource, bool isPermanent)
        {
            Key = key;
            Resource = resource;
            IsPermanent = isPermanent;
        }

        public K Key { get; }

        public V Resource { get; set; }

        public bool IsPermanent { get; set; }

        public Node Next { get; set; }

        public Node Previous { get; set; }
    }
}