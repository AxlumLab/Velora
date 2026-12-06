// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

using System.Xaml;

namespace MS.Internal.Xaml.Parser;

internal class XamlScannerFrame
{
    public XamlScannerFrame(XamlType xamlType, string ns)
    {
        XamlType = xamlType;
        TypeNamespace = ns;
    }

    public XamlType XamlType { get; set; }
    public XamlMember XamlProperty { get; set; }
    public bool XmlSpacePreserve { get; set; }
    public bool InContent { get; set; }
    public string TypeNamespace { get; set; }
}

internal class XamlScannerStack
{
    private readonly Stack<XamlScannerFrame> _stack;

    public XamlScannerStack()
    {
        _stack = new Stack<XamlScannerFrame>();
        _stack.Push(new XamlScannerFrame(null, null));
    }

    public int Depth => _stack.Count - 1;

    public XamlType CurrentType => _stack.Count == 0 ? null : _stack.Peek().XamlType;

    public string CurrentTypeNamespace => _stack.Count == 0 ? null : _stack.Peek().TypeNamespace;

    public XamlMember CurrentProperty
    {
        get => _stack.Count == 0 ? null : _stack.Peek().XamlProperty;
        set => _stack.Peek().XamlProperty = value;
    }

    public bool CurrentXmlSpacePreserve
    {
        get => _stack.Count == 0 ? false : _stack.Peek().XmlSpacePreserve;
        set
        {
            Debug.Assert(_stack.Count != 0);
            _stack.Peek().XmlSpacePreserve = value;
        }
    }

    public bool CurrentlyInContent
    {
        get => _stack.Count == 0 ? false : _stack.Peek().InContent;
        set
        {
            Debug.Assert(_stack.Count != 0);
            _stack.Peek().InContent = value;
        }
    }

    public void Push(XamlType type, string ns)
    {
        // Copy the xmlSpacePreserve into each new frame.
        var xmlSpacePreserve = CurrentXmlSpacePreserve;
        _stack.Push(new XamlScannerFrame(type, ns));
        CurrentXmlSpacePreserve = xmlSpacePreserve;
    }

    public void Pop()
    {
        _stack.Pop();
    }
}