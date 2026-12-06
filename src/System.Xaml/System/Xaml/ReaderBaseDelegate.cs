// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

namespace System.Xaml;

// This is the base class for the simplest implementation of a
// Node based XamlReader.
// It serves up the values of the current node.
// Advancing to the next node with Read() is left to be defined
// in the deriving class.
//
internal abstract class ReaderBaseDelegate : XamlReader, IXamlLineInfo
{
    protected LineInfo _currentLineInfo;
    protected XamlNode _currentNode;
    protected bool _hasLineInfo;
    protected XamlSchemaContext _schemaContext;

    protected ReaderBaseDelegate(XamlSchemaContext schemaContext)
    {
        _schemaContext = schemaContext ?? throw new ArgumentNullException(nameof(schemaContext));
    }

    public override XamlNodeType NodeType => _currentNode.NodeType;

    public override bool IsEof => _currentNode.IsEof;

    public override NamespaceDeclaration Namespace => _currentNode.NamespaceDeclaration;

    public override XamlType Type => _currentNode.XamlType;

    public override object Value => _currentNode.Value;

    public override XamlMember Member => _currentNode.Member;

    public override XamlSchemaContext SchemaContext => _schemaContext;


    public bool HasLineInfo
    {
        get => _hasLineInfo;
        set => _hasLineInfo = value;
    }

    public int LineNumber
    {
        get
        {
            if (_currentLineInfo is not null) return _currentLineInfo.LineNumber;

            return 0;
        }
    }

    public int LinePosition
    {
        get
        {
            if (_currentLineInfo is not null) return _currentLineInfo.LinePosition;

            return 0;
        }
    }
}