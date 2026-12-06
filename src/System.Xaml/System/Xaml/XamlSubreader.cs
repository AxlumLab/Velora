// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

namespace System.Xaml;

internal class XamlSubreader : XamlReader, IXamlLineInfo
{
    private readonly IXamlLineInfo _lineInfoReader;
    private readonly XamlReader _reader;
    private readonly bool _rootIsStartMember;
    private int _depth;
    private bool _done;
    private bool _firstRead;

    public XamlSubreader(XamlReader reader)
    {
        _reader = reader;
        _lineInfoReader = reader as IXamlLineInfo;
        _done = false;
        _depth = 0;
        _firstRead = true;
        _rootIsStartMember = reader.NodeType == XamlNodeType.StartMember;
    }

    private bool IsEmpty => _done || _firstRead;

    public override XamlNodeType NodeType => IsEmpty ? XamlNodeType.None : _reader.NodeType;

    public override bool IsEof => IsEmpty ? true : _reader.IsEof;

    public override NamespaceDeclaration Namespace => IsEmpty ? null : _reader.Namespace;

    public override XamlType Type => IsEmpty ? null : _reader.Type;

    public override object Value => IsEmpty ? null : _reader.Value;

    public override XamlMember Member => IsEmpty ? null : _reader.Member;

    public override XamlSchemaContext SchemaContext => _reader.SchemaContext;


    public bool HasLineInfo
    {
        get
        {
            if (_lineInfoReader is null) return false;

            return _lineInfoReader.HasLineInfo;
        }
    }

    public int LineNumber
    {
        get
        {
            if (_lineInfoReader is null) return 0;

            return _lineInfoReader.LineNumber;
        }
    }

    public int LinePosition
    {
        get
        {
            if (_lineInfoReader is null) return 0;

            return _lineInfoReader.LinePosition;
        }
    }

    public override bool Read()
    {
        ObjectDisposedException.ThrowIf(IsDisposed,
            typeof(XamlReader)); // Can't say XamlSubreader because its internal.
        if (!_firstRead) return LimitedRead();

        _firstRead = false;
        return true;
    }


    // ----------  Private methods --------------

    private bool LimitedRead()
    {
        if (IsEof) return false;

        var nodeType = _reader.NodeType;

        if (_rootIsStartMember)
        {
            if (nodeType == XamlNodeType.StartMember)
                _depth += 1;
            else if (nodeType == XamlNodeType.EndMember) _depth -= 1;
        }
        else
        {
            if (nodeType is XamlNodeType.StartObject
                or XamlNodeType.GetObject)
                _depth += 1;
            else if (nodeType == XamlNodeType.EndObject) _depth -= 1;
        }

        if (_depth == 0) _done = true;

        _reader.Read();
        return !IsEof;
    }
}