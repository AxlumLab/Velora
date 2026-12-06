// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

namespace System.Xaml;

// Provides a FIFO buffer for writing nodes and reading them back.
// This is used in XamlReader wrappers.   Nodes are in a Queue and
// thus are "consumed" from the queue when read.
// If you want a replay-able list see XamlNodeList.

public class XamlNodeQueue
{
    private readonly XamlNode _endOfStreamNode;
    private readonly Queue<XamlNode> _nodeQueue;
    private bool _hasLineInfo;

    private ReaderDelegate _reader;

    public XamlNodeQueue(XamlSchemaContext schemaContext)
    {
        ArgumentNullException.ThrowIfNull(schemaContext);
        _nodeQueue = new Queue<XamlNode>();
        _endOfStreamNode = new XamlNode(XamlNode.InternalNodeType.EndOfStream);
        Writer = new WriterDelegate(Add, AddLineInfo, schemaContext);
    }

    public XamlReader Reader
    {
        get
        {
            _reader ??= new ReaderDelegate(Writer.SchemaContext, Next, _hasLineInfo);

            return _reader;
        }
    }

    public XamlWriter Writer { get; }

    public bool IsEmpty => _nodeQueue.Count == 0;

    public int Count => _nodeQueue.Count;


    private void Add(XamlNodeType nodeType, object data)
    {
        if (nodeType != XamlNodeType.None)
        {
            XamlNode node = new(nodeType, data);
            _nodeQueue.Enqueue(node);
            return;
        }

        Debug.Assert(XamlNode.IsEof_Helper(nodeType, data));
        _nodeQueue.Enqueue(_endOfStreamNode);
    }

    private void AddLineInfo(int lineNumber, int linePosition)
    {
        LineInfo lineInfo = new(lineNumber, linePosition);
        XamlNode node = new(lineInfo);
        _nodeQueue.Enqueue(node);
        if (!_hasLineInfo) _hasLineInfo = true;

        if (_reader is not null && !_reader.HasLineInfo) _reader.HasLineInfo = true;
    }

    private XamlNode Next()
    {
        XamlNode node;
        if (_nodeQueue.Count > 0)
            node = _nodeQueue.Dequeue();
        else
            node = _endOfStreamNode;

        return node;
    }
}