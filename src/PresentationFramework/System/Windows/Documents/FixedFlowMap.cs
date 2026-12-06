// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;

//
// Description: Implements Fixed/Flow structural mapping
//

namespace System.Windows.Documents;

// Indicate the node type
internal enum FlowNodeType : byte
{
    Boundary = 0x0, // container boundary, cookie = FixedElement
    Start = 0x01, // this signals start of a scope, cookie = FixedElement
    Run = 0x02, // this is a run within a scope, cookie = int (run length)
    End = 0x04, // this signals end of a scope, cookie = FixedElement
    Object = 0x08, // this is a non-scoped object, cookie = FixedElement
    Virtual = 0x10, // this node is virtualized, cookie = int (page index)
    Noop = 0x20 // this is a run within a scope, cookie = int (page index)
}

internal sealed class FixedFlowMap
{
    // special values for fixed order
    internal const int FixedOrderStartPage = int.MinValue;
    internal const int FixedOrderEndPage = int.MaxValue;
    internal const int FixedOrderStartVisual = int.MinValue;
    internal const int FixedOrderEndVisual = int.MaxValue;

    // special vaules for flow order
    internal const int FlowOrderBoundaryScopeId = int.MinValue;
    internal const int FlowOrderVirtualScopeId = -1;
    internal const int FlowOrderScopeIdStart = 0;

    // immutable fixed nodes
    private static readonly FixedNode s_FixedStart =
        FixedNode.Create(FixedOrderStartPage, 1, FixedOrderStartVisual, -1, null);

    private static readonly FixedNode
        s_FixedEnd = FixedNode.Create(FixedOrderEndPage, 1, FixedOrderEndVisual, -1, null);

    private List<FixedSOMElement> _cachedEntry;
    private FixedNode _cachedFixedNode;


    private Hashtable _mapping;


    internal FixedFlowMap()
    {
        _Init();
    }


    // Indexer to quickly get to flow position via flow fp
    internal FlowNode this[int fp]
    {
        get
        {
            Debug.Assert(fp >= 0 && fp < FlowNodes.Count);
            return FlowNodes[fp];
        }
    }


    // Get the FixedNode start object
    internal FixedNode FixedStartEdge => s_FixedStart;


    // Get the FlowNode start object
    internal FlowNode FlowStartEdge { get; private set; }


    // Get the FlowNode end object
    internal FlowNode FlowEndEdge { get; private set; }

    // Get count of flow positions
    internal int FlowCount => FlowNodes.Count;

#if DEBUG
    internal List<FlowNode> FlowNodes { get; private set; }
#endif


    // Replace an existing FlowNode with a new set of FlowNode
    // Each has a mapped FixedNode set. 
    internal void MappingReplace(FlowNode flowOld, List<FlowNode> flowNew)
    {
        Debug.Assert(flowOld.Type == FlowNodeType.Virtual || flowNew != null);

        // Insert a new entry into Flow Order for each new FlowNode
        var index = flowOld.Fp;
        FlowNodes.RemoveAt(index);
        FlowNodes.InsertRange(index, flowNew);
        for (var i = index; i < FlowNodes.Count; i++) FlowNodes[i].SetFp(i);
    }

    internal FixedSOMElement MappingGetFixedSOMElement(FixedNode fixedp, int offset)
    {
        var entry = _GetEntry(fixedp);

        if (entry != null)
            foreach (var element in entry)
                if (offset >= element.StartIndex && offset <= element.EndIndex)
                    return element;

        return null;
    }


#if DEBUG
    // This is only used in our debug fixed node rendering code
    // Get a range of fixednode in fixed order between two fixed nodes, inclusive
    internal FixedNode[] FixedOrderGetRangeNodes(FixedNode start, FixedNode end)
    {
        //Debug.Assert(start <= end);
        if (start == end) return [start];

        ArrayList range = new();

        // will this function be passed boundary nodes??
        var flowNode = _GetEntry(start)[0].FlowNode;

        var foundEnd = false;

        while (!foundEnd)
        {
            if (flowNode.FixedSOMElements != null)
                foreach (var element in flowNode.FixedSOMElements)
                {
                    if (range.Count == 0)
                    {
                        if (element.FixedNode == start) range.Add(start);
                    }
                    else
                    {
                        if (!element.FixedNode.Equals(range[^1])) range.Add(element.FixedNode);
                    }

                    if (element.FixedNode == end)
                    {
                        foundEnd = true;
                        break;
                    }
                }

            flowNode = FlowNodes[flowNode.Fp + 1];
        }

        return (FixedNode[])range.ToArray(typeof(FixedNode));
    }
#endif


    // Insert a FlowNode before a given FlowNode
    // NOTE: FlowNode's Fp will be modified
    internal FlowNode FlowOrderInsertBefore(FlowNode nextFlow, FlowNode newFlow)
    {
        _FlowOrderInsertBefore(nextFlow, newFlow);
        return newFlow;
    }

    internal void AddFixedElement(FixedSOMElement element)
    {
        _AddEntry(element);
    }


    // initialize the maps and edge nodes
    private void _Init()
    {
        // mutable boundary flow nodes
        FlowStartEdge = new FlowNode(FlowOrderBoundaryScopeId, FlowNodeType.Boundary, null);
        FlowEndEdge = new FlowNode(FlowOrderBoundaryScopeId, FlowNodeType.Boundary, null);

        //_fixedOrder   = new List<FixedOrderEntry>();
        FlowNodes = new List<FlowNode>();

        FlowNodes.Add(FlowStartEdge);
        FlowStartEdge.SetFp(0);
        FlowNodes.Add(FlowEndEdge);
        FlowEndEdge.SetFp(1);

        _mapping = new Hashtable();
    }


    // Insert a flow position before a given flow position
    // NOTE: flow fp will be modified
    internal void _FlowOrderInsertBefore(FlowNode nextFlow, FlowNode newFlow)
    {
        newFlow.SetFp(nextFlow.Fp);
        FlowNodes.Insert(newFlow.Fp, newFlow);

        // update all subsequent fps
        for (int i = newFlow.Fp + 1, n = FlowNodes.Count; i < n; i++) FlowNodes[i].IncreaseFp();
    }

    private List<FixedSOMElement> _GetEntry(FixedNode node)
    {
        if (_cachedEntry == null || node != _cachedFixedNode)
        {
            _cachedEntry = (List<FixedSOMElement>)_mapping[node];
            _cachedFixedNode = node;
        }

        return _cachedEntry;
    }

    private void _AddEntry(FixedSOMElement element)
    {
        var fn = element.FixedNode;
        List<FixedSOMElement> entry;
        if (_mapping.ContainsKey(fn))
        {
            entry = (List<FixedSOMElement>)_mapping[fn];
        }
        else
        {
            entry = new List<FixedSOMElement>();
            _mapping.Add(fn, entry);
        }

        entry.Add(element);
    }
}