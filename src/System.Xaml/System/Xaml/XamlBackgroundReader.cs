// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

using System.Threading;

namespace System.Xaml;

// XamlNode Double Buffering object that multi-threaded access
//  ONE reader and ONE writer.
// This is the bridge used to Parse on one thread and Build on a second.

public class XamlBackgroundReader : XamlReader, IXamlLineInfo
{
    private Exception _caughtException;
    private XamlNode _currentNode;
    private EventWaitHandle _dataReceivedEvent;
    private int _inIdx;
    private XamlNode[] _incoming;
    private XamlReader _internalReader;
    private int _outIdx;
    private int _outValid;
    private XamlNode[] _outgoing;
    private EventWaitHandle _providerFullEvent;

    private Thread _thread;

    private XamlReader _wrappedReader;

    private XamlWriter _writer;

    public XamlBackgroundReader(XamlReader wrappedReader)
    {
        ArgumentNullException.ThrowIfNull(wrappedReader);
        Initialize(wrappedReader, 64);
    }

    internal bool IncomingFull => _inIdx >= _incoming.Length;

    internal bool OutgoingEmpty => _outIdx >= _outValid;

    public override XamlNodeType NodeType => _internalReader.NodeType;

    public override bool IsEof => _internalReader.IsEof;

    public override NamespaceDeclaration Namespace => _internalReader.Namespace;

    public override XamlType Type => _internalReader.Type;

    public override object Value => _internalReader.Value;

    public override XamlMember Member => _internalReader.Member;

    public override XamlSchemaContext SchemaContext => _internalReader.SchemaContext;


    public bool HasLineInfo { get; private set; }

    public int LineNumber { get; private set; }

    public int LinePosition { get; private set; }

    private void Initialize(XamlReader wrappedReader, int bufferSize)
    {
        _providerFullEvent = new EventWaitHandle(false, EventResetMode.AutoReset);
        _dataReceivedEvent = new EventWaitHandle(false, EventResetMode.AutoReset);

        _incoming = new XamlNode[bufferSize];
        _outgoing = new XamlNode[bufferSize];

        _wrappedReader = wrappedReader;
        HasLineInfo = ((IXamlLineInfo)_wrappedReader).HasLineInfo;

        var xamlNodeAddDelegate = new XamlNodeAddDelegate(Add);
        XamlLineInfoAddDelegate lineInfoAddDelegate = null;
        if (HasLineInfo) lineInfoAddDelegate = AddLineInfo;

        _writer = new WriterDelegate(xamlNodeAddDelegate, lineInfoAddDelegate, _wrappedReader.SchemaContext);

        XamlNodeNextDelegate xamlNodeNextDelegate;
        if (HasLineInfo)
            xamlNodeNextDelegate = Next_ProcessLineInfo;
        else
            xamlNodeNextDelegate = Next;

        _internalReader = new ReaderDelegate(_wrappedReader.SchemaContext, xamlNodeNextDelegate, HasLineInfo);

        // Standin so it won't start null
        _currentNode = new XamlNode(XamlNode.InternalNodeType.StartOfStream);
    }

    public void StartThread()
    {
        StartThread("XAML reader thread");
    }

    public void StartThread(string threadName)
    {
        if (_thread is not null) throw new InvalidOperationException(SR.ThreadAlreadyStarted);

        ParameterizedThreadStart start = XamlReaderThreadStart;
        _thread = new Thread(start)
        {
            Name = threadName
        };
        _thread.Start();
    }

    // The "ThreadStart" function
    private void XamlReaderThreadStart(object none)
    {
        try
        {
            InterruptableTransform(_wrappedReader, _writer, true);
        }
        catch (Exception ex)
        {
            _writer.Close();
            _caughtException = ex;
        }
    }

    private void SwapBuffers()
    {
        var tmp = _incoming;
        _incoming = _outgoing;
        _outgoing = tmp;

        _outIdx = 0;
        _outValid = _inIdx; // in the EOF case the buffer can be short.
        _inIdx = 0;
    }

    private void AddToBuffer(XamlNode node)
    {
        _incoming[_inIdx] = node;
        _inIdx += 1;
        if (IncomingFull)
        {
            _providerFullEvent.Set(); // Reader is Full
            _dataReceivedEvent.WaitOne(); // Wait for data to be picked up.
        }
    }

    private void Add(XamlNodeType nodeType, object data)
    {
        if (IsDisposed) return;

        if (nodeType != XamlNodeType.None)
        {
            AddToBuffer(new XamlNode(nodeType, data));
            return;
        }

        Debug.Assert(XamlNode.IsEof_Helper(nodeType, data));
        AddToBuffer(new XamlNode(XamlNode.InternalNodeType.EndOfStream));
        _providerFullEvent.Set();
    }

    private void AddLineInfo(int lineNumber, int linePosition)
    {
        if (IsDisposed) return;

        LineInfo lineInfo = new(lineNumber, linePosition);
        XamlNode node = new(lineInfo);
        AddToBuffer(node);
    }

    private XamlNode Next()
    {
        ObjectDisposedException.ThrowIf(IsDisposed, typeof(XamlBackgroundReader));
        if (OutgoingEmpty)
        {
            // This is for users that read PAST the EOF record.
            // Don't let them hang on WaitOne() return EOF Again!
            if (_currentNode.IsEof) return _currentNode;

            _providerFullEvent.WaitOne(); // Wait for provider to fill up.
            SwapBuffers();
            _dataReceivedEvent.Set(); // Let the Reader run.
        }

        _currentNode = _outgoing[_outIdx++];

        if (_currentNode.IsEof)
            if (_thread is not null)
            {
                // If the input ended due to an (caught) exception on the background thread,
                // then at the end of reading the input re-throw the exception on the
                // foreground thread.
                _thread.Join();
                if (_caughtException is not null)
                {
                    var ex = _caughtException;
                    _caughtException = null;
                    throw ex;
                }
            }

        return _currentNode;
    }

    private XamlNode Next_ProcessLineInfo()
    {
        var done = false;
        while (!done)
        {
            Next();
            if (_currentNode.IsLineInfo)
            {
                LineNumber = _currentNode.LineInfo.LineNumber;
                LinePosition = _currentNode.LineInfo.LinePosition;
            }
            else
            {
                done = true;
            }
        }

        return _currentNode;
    }

    private void InterruptableTransform(XamlReader reader, XamlWriter writer, bool closeWriter)
    {
        var xamlLineInfo = reader as IXamlLineInfo;
        var xamlLineInfoConsumer = writer as IXamlLineInfoConsumer;
        var shouldPassLineNumberInfo = false;
        if (xamlLineInfo is not null && xamlLineInfo.HasLineInfo
                                     && xamlLineInfoConsumer is not null && xamlLineInfoConsumer.ShouldProvideLineInfo)
            shouldPassLineNumberInfo = true;

        while (reader.Read())
        {
            if (IsDisposed) break;

            if (shouldPassLineNumberInfo)
                if (xamlLineInfo.LineNumber != 0)
                    xamlLineInfoConsumer.SetLineInfo(xamlLineInfo.LineNumber, xamlLineInfo.LinePosition);

            writer.WriteNode(reader);
        }

        if (closeWriter) writer.Close();
    }


    public override bool Read()
    {
        return _internalReader.Read();
    }


    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _dataReceivedEvent.Set(); // Release any blocked writers.
        ((IDisposable)_dataReceivedEvent).Dispose();
        ((IDisposable)_internalReader).Dispose();
        ((IDisposable)_providerFullEvent).Dispose();
        ((IDisposable)_writer).Dispose();
    }
}