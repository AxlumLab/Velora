// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Globalization;
using System.Windows.Controls;
using MS.Internal.Documents;

//
// Description:
//      FlowPosition represents a navigational position in a document's content flow.
//

namespace System.Windows.Documents;

internal sealed class FlowPosition : IComparable
{
    private int _offset; // offset into flow

    internal FlowPosition(FixedTextContainer container, FlowNode node, int offset)
    {
        Debug.Assert(!FlowNode.IsNull(node));
        TextContainer = container;
        FlowNode = node;
        _offset = offset;
    }


    internal FixedTextContainer TextContainer { get; }

    internal bool IsBoundary => FlowNode.Type == FlowNodeType.Boundary;

    internal bool IsStart => FlowNode.Type == FlowNodeType.Start;

    internal bool IsEnd => FlowNode.Type == FlowNodeType.End;

    // If th_Is position _Is symbol
    internal bool IsSymbol
    {
        get
        {
            var t = FlowNode.Type;
            return t is FlowNodeType.Start or FlowNodeType.End or FlowNodeType.Object;
        }
    }


    // If the FlowNode has run length
    internal bool IsRun => FlowNode.Type == FlowNodeType.Run;

    // If the FlowNode has run length
    internal bool IsObject => FlowNode.Type == FlowNodeType.Object;

    internal FlowNode FlowNode { get; private set; }


    // Get length of this node structure
    private int _NodeLength
    {
        get
        {
            if (IsRun) return (int)FlowNode.Cookie;

            return 1;
        }
    }


    private FixedTextBuilder _FixedTextBuilder => TextContainer.FixedTextBuilder;

    private FixedFlowMap _FixedFlowMap => TextContainer.FixedTextBuilder.FixedFlowMap;


    // Compare two FixedTextPointer based on their flow order and offset
    public int CompareTo(object o)
    {
        ArgumentNullException.ThrowIfNull(o);

        if (o is not FlowPosition flow)
            throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, o.GetType(), typeof(FlowPosition)),
                nameof(o));

        return _OverlapAwareCompare(flow);
    }


    public object Clone()
    {
        return new FlowPosition(TextContainer, FlowNode, _offset);
    }


    public override int GetHashCode()
    {
        return FlowNode.GetHashCode() ^ _offset.GetHashCode();
    }


#if DEBUG
    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture, $"FP[{FlowNode}+{_offset}]");
    }
#endif


    // Returns the count of symbols between pos1 and pos2
    internal int GetDistance(FlowPosition flow)
    {
        Debug.Assert(flow != null);
        // if both clings to the same flow node, simply
        // compare the offset
        if (FlowNode.Equals(flow.FlowNode)) return flow._offset - _offset;

        // otherwise scan to find out distance
        // Make sure scanning from low to high flow order
        var np = _OverlapAwareCompare(flow);
        FlowPosition flowScan, flowEnd;
        if (np == -1)
        {
            // scan forward
            flowScan = (FlowPosition)Clone();
            flowEnd = flow;
        }
        else
        {
            // scan backward
            flowScan = (FlowPosition)flow.Clone();
            flowEnd = this;
        }

        // scan from low to high and accumulate counts
        // devirtualize the node as it scans
        var distance = 0;
        while (!flowScan._IsSamePosition(flowEnd))
        {
            if (flowScan.FlowNode.Equals(flowEnd.FlowNode))
            {
                distance += flowEnd._offset - flowScan._offset;
                break;
            }

            var scan = flowScan._vScan(LogicalDirection.Forward, -1);

            distance += scan;
        }

        return np * -1 * distance;
    }


    // Returns TextPointerContext.None if query is Backward at TextContainer.Start or Forward at TetContainer.End
    internal TextPointerContext GetPointerContext(LogicalDirection dir)
    {
        Debug.Assert(dir is LogicalDirection.Forward or LogicalDirection.Backward);
        return _vGetSymbolType(dir);
    }


    // returns remaining text length on dir
    internal int GetTextRunLength(LogicalDirection dir)
    {
        Debug.Assert(GetPointerContext(dir) == TextPointerContext.Text);
        var flow = GetClingPosition(dir);

        if (dir == LogicalDirection.Forward) return flow._NodeLength - flow._offset;

        return flow._offset;
    }


    // Get Text until end-of-run or maxLength/limit is hit.
    internal int GetTextInRun(LogicalDirection dir, int maxLength, char[] chars, int startIndex)
    {
        Debug.Assert(GetPointerContext(dir) == TextPointerContext.Text);

        // make sure the position is clinged to text run
        var flow = GetClingPosition(dir);

        var runLength = flow._NodeLength;
        int remainingLength;
        if (dir == LogicalDirection.Forward)
            remainingLength = runLength - flow._offset;
        else
            remainingLength = flow._offset;
        maxLength = Math.Min(maxLength, remainingLength);

        //
        // THIS IS VERY INEFFICIENT!
        // We need to add a function in FixedTextBuilder that
        // allows copying segement of the flow node text run directly.
        //

        var text = TextContainer.FixedTextBuilder.GetFlowText(flow.FlowNode);
        if (dir == LogicalDirection.Forward)
            Array.Copy(text.ToCharArray(flow._offset, maxLength), 0, chars, startIndex, maxLength);
        else
            Array.Copy(text.ToCharArray(flow._offset - maxLength, maxLength), 0, chars, startIndex, maxLength);
        return maxLength;
    }


    // Get Embedeed Object instance
    internal object GetAdjacentElement(LogicalDirection dir)
    {
        var flow = GetClingPosition(dir);
        var type = flow.FlowNode.Type;
        Debug.Assert(type is FlowNodeType.Object or FlowNodeType.Noop or FlowNodeType.Start or FlowNodeType.End);

        if (type == FlowNodeType.Noop) return string.Empty;

        var obj = ((FixedElement)flow.FlowNode.Cookie).GetObject();
        if (type == FlowNodeType.Object && obj is Image image)
        {
            //Set width and height properties by looking at corresponding SOMImage
            var elements = flow.FlowNode.FixedSOMElements;
            if (elements != null && elements.Length > 0)
                if (elements[0] is FixedSOMImage somImage)
                {
                    image.Width = somImage.BoundingRect.Width;
                    image.Height = somImage.BoundingRect.Height;
                }
        }

        return obj;
    }

    // return FixedElement on the direction
    internal FixedElement GetElement(LogicalDirection dir)
    {
        var flow = GetClingPosition(dir);
        return (FixedElement)flow.FlowNode.Cookie;
    }


    // Immediate scoping element. If no element scops the position,
    // returns the container element.
    internal FixedElement GetScopingElement()
    {
        var flowScan = (FlowPosition)Clone();
        var nestedElement = 0;
        TextPointerContext tst;

        while (flowScan.FlowNode.Fp > 0 &&
               !IsVirtual(_FixedFlowMap[flowScan.FlowNode.Fp - 1]) && // do not de-virtualize nodes
               (tst = flowScan.GetPointerContext(LogicalDirection.Backward)) != TextPointerContext.None)
        {
            if (tst == TextPointerContext.ElementStart)
            {
                if (nestedElement == 0)
                {
                    var flowEnd = flowScan.GetClingPosition(LogicalDirection.Backward);
                    return (FixedElement)flowEnd.FlowNode.Cookie;
                }

                nestedElement--;
            }
            else if (tst == TextPointerContext.ElementEnd)
            {
                nestedElement++;
            }

            flowScan.Move(LogicalDirection.Backward);
        }

        return TextContainer.ContainerElement;
    }


    // return false if distance exceeds the size of the document
    internal bool Move(int distance)
    {
        var dir = distance >= 0 ? LogicalDirection.Forward : LogicalDirection.Backward;
        distance = Math.Abs(distance);
        var startNode = FlowNode; // save state
        var startOffset = _offset;
        // keep moving until we hit distance
        while (distance > 0)
        {
            var scan = _vScan(dir, distance);
            if (scan == 0)
            {
                //restore state and return false
                FlowNode = startNode;
                _offset = startOffset;
                return false;
            }

            distance -= scan;
        }

        return true;
    }


    // Skip current symbol or run
    internal bool Move(LogicalDirection dir)
    {
        if (_vScan(dir, -1) > 0) return true;

        return false;
    }

    // Move to next FlowPosition
    internal void MoveTo(FlowPosition flow)
    {
        FlowNode = flow.FlowNode;
        _offset = flow._offset;
    }


    internal void AttachElement(FixedElement e)
    {
        FlowNode.AttachElement(e);
    }

    internal void GetFlowNode(LogicalDirection direction, out FlowNode flowNode, out int offsetStart)
    {
        var fp = GetClingPosition(direction);

        offsetStart = fp._offset;
        flowNode = fp.FlowNode;
    }

    // return FlowNode within this range
    internal void GetFlowNodes(FlowPosition pEnd, out FlowNode[] flowNodes, out int offsetStart, out int offsetEnd)
    {
        Debug.Assert(_OverlapAwareCompare(pEnd) < 0);
        flowNodes = null;
        offsetStart = 0;
        offsetEnd = 0;

        var flowScan = GetClingPosition(LogicalDirection.Forward);
        offsetStart = flowScan._offset;

        ArrayList ar = new();
        var distance = GetDistance(pEnd);
        // keep moving until we hit distance
        while (distance > 0)
        {
            var scan = flowScan._vScan(LogicalDirection.Forward, distance);

            distance -= scan;
            if (flowScan.IsRun || flowScan.IsObject)
            {
                ar.Add(flowScan.FlowNode);
                offsetEnd = flowScan._offset;
            }
        }

        flowNodes = (FlowNode[])ar.ToArray(typeof(FlowNode));
    }

    // A canonical position is one that clings to a FlowNode
    internal FlowPosition GetClingPosition(LogicalDirection dir)
    {
        var flow = (FlowPosition)Clone();
        FlowNode fn;

        if (dir == LogicalDirection.Forward)
        {
            if (_offset == _NodeLength)
            {
                // This position is at right side of a FlowNode
                // look for next run
                fn = _xGetNextFlowNode();
                if (!FlowNode.IsNull(fn))
                {
                    flow.FlowNode = fn;
                    flow._offset = 0;
                }
#if DEBUG
                else
                {
                    DocumentsTrace.FixedTextOM.FlowPosition.Trace("GetClingPosition: Next FlowNode is null");
                }
#endif
            }
        }
        else
        {
            Debug.Assert(dir == LogicalDirection.Backward);
            if (_offset == 0)
            {
                // This position is at left side of a FlowNode
                // look for previous run
                fn = _xGetPreviousFlowNode();
                if (!FlowNode.IsNull(fn))
                {
                    flow.FlowNode = fn;
                    flow._offset = flow._NodeLength;
                }
#if DEBUG
                else
                {
                    DocumentsTrace.FixedTextOM.FlowPosition.Trace("GetClingPosition: Next FlowNode is null");
                }
#endif
            }
        }

        return flow;
    }


    internal bool IsVirtual(FlowNode flowNode)
    {
        return flowNode.Type == FlowNodeType.Virtual;
    }


    // scan one node forward, return characters/symbols passed
    // limit < 0 means scan entire node.
    private int _vScan(LogicalDirection dir, int limit)
    {
        if (limit == 0) return 0;

        var flowNode = FlowNode;
        var scanned = 0;
        if (dir == LogicalDirection.Forward)
        {
            if (_offset == _NodeLength || flowNode.Type == FlowNodeType.Boundary)
            {
                // This position is at right side of a FlowNode
                flowNode = _xGetNextFlowNode();
                if (FlowNode.IsNull(flowNode)) return scanned;
                FlowNode = flowNode;
                scanned = _NodeLength;
            }
            else
            {
                scanned = _NodeLength - _offset;
            }

            _offset = _NodeLength;
            if (limit > 0 && scanned > limit)
            {
                var back = scanned - limit;
                scanned = limit;
                _offset -= back;
            }
        }
        else
        {
            Debug.Assert(dir == LogicalDirection.Backward);
            if (_offset == 0 || flowNode.Type == FlowNodeType.Boundary)
            {
                // This position is at left side of a FlowNode
                // look for previous run
                flowNode = _xGetPreviousFlowNode();
                if (FlowNode.IsNull(flowNode)) return scanned;

                FlowNode = flowNode;
                scanned = _NodeLength;
            }
            else
            {
                scanned = _offset;
            }

            _offset = 0;
            if (limit > 0 && scanned > limit)
            {
                var back = scanned - limit;
                scanned = limit;
                _offset += back;
            }
        }

        return scanned;
    }


    private TextPointerContext _vGetSymbolType(LogicalDirection dir)
    {
        var flowNode = FlowNode;
        if (dir == LogicalDirection.Forward)
        {
            if (_offset == _NodeLength)
                // This position is at right side of a FlowNode
                // look for next run
                flowNode = _xGetNextFlowNode();

            if (!FlowNode.IsNull(flowNode)) return _FlowNodeTypeToTextSymbol(flowNode.Type);
        }
        else
        {
            Debug.Assert(dir == LogicalDirection.Backward);
            if (_offset == 0)
                // This position is at left side of a FlowNode
                // look for previous run
                flowNode = _xGetPreviousFlowNode();

            if (!FlowNode.IsNull(flowNode)) return _FlowNodeTypeToTextSymbol(flowNode.Type);
        }

        return TextPointerContext.None;
    }


    // return null if no previous node
    private FlowNode _xGetPreviousFlowNode()
    {
        if (FlowNode.Fp > 1)
        {
            var flow = _FixedFlowMap[FlowNode.Fp - 1];

            // devirtualize the backing store
            if (IsVirtual(flow))
            {
                _FixedTextBuilder.EnsureTextOMForPage((int)flow.Cookie);
                flow = _FixedFlowMap[FlowNode.Fp - 1];
            }

            // filter out boundary node
            if (flow.Type != FlowNodeType.Boundary) return flow;
        }

        return null;
    }


    // return null if no next node
    private FlowNode _xGetNextFlowNode()
    {
        if (FlowNode.Fp < _FixedFlowMap.FlowCount - 1)
        {
            var flow = _FixedFlowMap[FlowNode.Fp + 1];

            // devirtualize the backing store
            if (IsVirtual(flow))
            {
                _FixedTextBuilder.EnsureTextOMForPage((int)flow.Cookie);
                flow = _FixedFlowMap[FlowNode.Fp + 1];
            }

            // filter out boundary node
            if (flow.Type != FlowNodeType.Boundary) return flow;
        }

        return null;
    }


    // see if the two FlowPosition are indeed same position
    private bool _IsSamePosition(FlowPosition flow)
    {
        if (flow == null) return false;

        return _OverlapAwareCompare(flow) == 0;
    }


    // intelligent compare routine that understands position overlap
    private int _OverlapAwareCompare(FlowPosition flow)
    {
        Debug.Assert(flow != null);
        if (this == flow) return 0;

        var comp = FlowNode.CompareTo(flow.FlowNode);
        if (comp < 0)
        {
            // Check overlap positions
            // Positions are the same if they are at end of previous run or begin of next run
            if (FlowNode.Fp == flow.FlowNode.Fp - 1 && _offset == _NodeLength && flow._offset == 0) return 0;
        }
        else if (comp > 0)
        {
            // Check overlap positions
            // Positions are the same if they are at end of previous run or begin of next run
            if (flow.FlowNode.Fp == FlowNode.Fp - 1 && flow._offset == flow._NodeLength && _offset == 0) return 0;
        }
        else
        {
            // compare offset only
            Debug.Assert(FlowNode.Equals(flow.FlowNode));
            comp = _offset.CompareTo(flow._offset);
        }

        return comp;
    }


    // Convert Flow Node Type to TextPointerContext
    private TextPointerContext _FlowNodeTypeToTextSymbol(FlowNodeType t)
    {
        return t switch
        {
            FlowNodeType.Start => TextPointerContext.ElementStart,
            FlowNodeType.End => TextPointerContext.ElementEnd,
            FlowNodeType.Run => TextPointerContext.Text,
            FlowNodeType.Object or FlowNodeType.Noop => TextPointerContext.EmbeddedElement,
            _ => TextPointerContext.None
        };
    }
}