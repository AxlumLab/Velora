// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Xml;
using System.Xml.Schema;

#if PBTCOMPILER
namespace MS.Internal.Markup
#elif SYSTEM_XAML
namespace System.Xaml
#else
namespace System.Windows.Markup
#endif
{


internal class XmlWrappingReader : XmlReader, IXmlLineInfo, IXmlNamespaceResolver
{
    //
    // Fields
    //
    protected XmlReader _reader;
    protected IXmlLineInfo _readerAsIXmlLineInfo;
    protected IXmlNamespaceResolver _readerAsResolver;

    //
    // Constructor
    //
    internal XmlWrappingReader(XmlReader baseReader)
    {
        Debug.Assert(baseReader is not null);
        Reader = baseReader;
    }

    //
    // XmlReader implementation
    //
    public override XmlReaderSettings Settings => _reader.Settings;
    public override XmlNodeType NodeType => _reader.NodeType;
    public override string Name => _reader.Name;
    public override string LocalName => _reader.LocalName;
    public override string NamespaceURI => _reader.NamespaceURI;
    public override string Prefix => _reader.Prefix;
    public override bool HasValue => _reader.HasValue;
    public override string Value => _reader.Value;
    public override int Depth => _reader.Depth;
    public override string BaseURI => _reader.BaseURI;
    public override bool IsEmptyElement => _reader.IsEmptyElement;
    public override bool IsDefault => _reader.IsDefault;
    public override char QuoteChar => _reader.QuoteChar;
    public override XmlSpace XmlSpace => _reader.XmlSpace;
    public override string XmlLang => _reader.XmlLang;
    public override IXmlSchemaInfo SchemaInfo => _reader.SchemaInfo;
    public override Type ValueType => _reader.ValueType;
    public override int AttributeCount => _reader.AttributeCount;
    public override string this[int i] => _reader[i];
    public override string this[string name] => _reader[name];
    public override string this[string name, string namespaceURI] => _reader[name, namespaceURI];
    public override bool CanResolveEntity => _reader.CanResolveEntity;
    public override bool EOF => _reader.EOF;
    public override ReadState ReadState => _reader.ReadState;
    public override bool HasAttributes => _reader.HasAttributes;
    public override XmlNameTable NameTable => _reader.NameTable;

    //
    //  Protected methods
    //
    protected XmlReader Reader
    {
        get => _reader;
        set
        {
            _reader = value;
            _readerAsIXmlLineInfo = value as IXmlLineInfo;
            _readerAsResolver = value as IXmlNamespaceResolver;
        }
    }

    //
    // IXmlLineInfo members
    //
    public virtual bool HasLineInfo()
    {
        return _readerAsIXmlLineInfo is null ? false : _readerAsIXmlLineInfo.HasLineInfo();
    }

    public virtual int LineNumber => _readerAsIXmlLineInfo is null ? 0 : _readerAsIXmlLineInfo.LineNumber;

    public virtual int LinePosition => _readerAsIXmlLineInfo is null ? 0 : _readerAsIXmlLineInfo.LinePosition;

    public override string LookupNamespace(string prefix)
    {
        return _reader.LookupNamespace(prefix);
    }

    string IXmlNamespaceResolver.LookupPrefix(string namespaceName)
    {
        return _readerAsResolver?.LookupPrefix(namespaceName);
    }

    IDictionary<string, string> IXmlNamespaceResolver.GetNamespacesInScope(XmlNamespaceScope scope)
    {
        return _readerAsResolver?.GetNamespacesInScope(scope);
    }

    public override string GetAttribute(string name)
    {
        return _reader.GetAttribute(name);
    }

    public override string GetAttribute(string name, string namespaceURI)
    {
        return _reader.GetAttribute(name, namespaceURI);
    }

    public override string GetAttribute(int i)
    {
        return _reader.GetAttribute(i);
    }

    public override bool MoveToAttribute(string name)
    {
        return _reader.MoveToAttribute(name);
    }

    public override bool MoveToAttribute(string name, string ns)
    {
        return _reader.MoveToAttribute(name, ns);
    }

    public override void MoveToAttribute(int i)
    {
        _reader.MoveToAttribute(i);
    }

    public override bool MoveToFirstAttribute()
    {
        return _reader.MoveToFirstAttribute();
    }

    public override bool MoveToNextAttribute()
    {
        return _reader.MoveToNextAttribute();
    }

    public override bool MoveToElement()
    {
        return _reader.MoveToElement();
    }

    public override bool Read()
    {
        return _reader.Read();
    }

    public override void Close()
    {
        _reader.Close();
    }

    public override void Skip()
    {
        _reader.Skip();
    }

    public override void ResolveEntity()
    {
        _reader.ResolveEntity();
    }

    public override bool ReadAttributeValue()
    {
        return _reader.ReadAttributeValue();
    }

    //
    // IDisposable interface
    //
    protected override void Dispose(bool disposing)
    {
        try
        {
            if (disposing) ((IDisposable)_reader).Dispose();
        }
        finally
        {
            base.Dispose(disposing);
        }
    }
}
}