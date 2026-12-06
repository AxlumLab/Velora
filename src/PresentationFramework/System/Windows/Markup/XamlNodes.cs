// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
* Purpose:  Xaml Node definition class. Contains the different nodes
*           That can be returned by the XamlReader
*
\***************************************************************************/


using System.Reflection;
using System.Xml;
#if !PBTCOMPILER

#endif


#if PBTCOMPILER
namespace MS.Internal.Markup
#else
namespace System.Windows.Markup;
#endif


internal enum XamlNodeType
{
    Unknown,

    DocumentStart,

    DocumentEnd,

    ElementStart,

    ElementEnd,

    Property,

    PropertyComplexStart,

    PropertyComplexEnd,

    PropertyArrayStart,

    PropertyArrayEnd,

    PropertyIListStart,

    PropertyIListEnd,

    PropertyIDictionaryStart,

    PropertyIDictionaryEnd,

    PropertyWithExtension,

    PropertyWithType,

    LiteralContent,

    Text,

    RoutedEvent,

    ClrEvent,

    XmlnsProperty,

    XmlAttribute,

    ProcessingInstruction,

    Comment,

    DefTag,

    DefAttribute,

    PresentationOptionsAttribute,

    DefKeyTypeAttribute,

    EndAttributes,

    PIMapping,

    UnknownTagStart,

    UnknownTagEnd,

    UnknownAttribute,

    KeyElementStart,

    KeyElementEnd,

    ConstructorParametersStart,

    ConstructorParametersEnd,

    ConstructorParameterType,

    ContentProperty
}

internal class XamlNode
{
    internal static XamlNodeType[] ScopeStartTokens =
    [
        XamlNodeType.DocumentStart,
        XamlNodeType.ElementStart,
        XamlNodeType.PropertyComplexStart,
        XamlNodeType.PropertyArrayStart,
        XamlNodeType.PropertyIListStart,
        XamlNodeType.PropertyIDictionaryStart
    ];

    internal static XamlNodeType[] ScopeEndTokens =
    [
        XamlNodeType.DocumentEnd,
        XamlNodeType.ElementEnd,
        XamlNodeType.PropertyComplexEnd,
        XamlNodeType.PropertyArrayEnd,
        XamlNodeType.PropertyIListEnd,
        XamlNodeType.PropertyIDictionaryEnd
    ];

    internal XamlNode(
        XamlNodeType tokenType,
        int lineNumber,
        int linePosition,
        int depth)
    {
        TokenType = tokenType;
        LineNumber = lineNumber;
        LinePosition = linePosition;
        Depth = depth;
    }

    internal XamlNodeType TokenType { get; }

    internal int LineNumber { get; }

    internal int LinePosition { get; }

    internal int Depth { get; }
}

internal class XamlDocumentStartNode : XamlNode
{
    internal XamlDocumentStartNode(
        int lineNumber,
        int linePosition,
        int depth)
        : base(XamlNodeType.DocumentStart, lineNumber, linePosition, depth)
    {
    }
}

internal class XamlDocumentEndNode : XamlNode
{
    internal XamlDocumentEndNode(
        int lineNumber,
        int linePosition,
        int depth)
        : base(XamlNodeType.DocumentEnd, lineNumber, linePosition, depth)
    {
    }
}

[DebuggerDisplay("Text:{Text}")]
internal class XamlTextNode : XamlNode
{
    internal XamlTextNode(
        int lineNumber,
        int linePosition,
        int depth,
        string textContent,
        Type converterType)
        : base(XamlNodeType.Text, lineNumber, linePosition, depth)
    {
        Text = textContent;
        ConverterType = converterType;
    }

    internal string Text { get; private set; }

    internal Type ConverterType { get; }

    internal void UpdateText(string text)
    {
        Text = text;
    }
}

[DebuggerDisplay("Prop:{TypeFullName}.{PropName}")]
internal class XamlPropertyBaseNode : XamlNode
{
    internal XamlPropertyBaseNode(
        XamlNodeType token,
        int lineNumber,
        int linePosition,
        int depth,
        object propertyMember, // DependencyProperty or MethodInfo or PropertyInfo
        string assemblyName,
        string typeFullName,
        string propertyName)
        : base(token,
            lineNumber,
            linePosition,
            depth)
    {
        if (typeFullName == null) throw new ArgumentNullException(nameof(typeFullName));
        if (propertyName == null) throw new ArgumentNullException(nameof(propertyName));

        PropertyMember = propertyMember;
        AssemblyName = assemblyName;
        TypeFullName = typeFullName;
        PropName = propertyName;
    }

#if PBTCOMPILER
        internal PropertyInfo PropInfo
        {
            get { return _propertyMember as PropertyInfo;}
        }
#endif

    internal string AssemblyName { get; }

    internal string TypeFullName { get; }

    internal string PropName { get; }

    internal Type PropDeclaringType
    {
        get
        {
            // Lazy initialize this to avoid addition reflection if it
            // is not needed.
            if (_declaringType == null && PropertyMember != null)
                _declaringType = XamlTypeMapper.GetDeclaringType(PropertyMember);
            return _declaringType;
        }
    }

    internal Type PropValidType
    {
        get
        {
            // Lazy initialize this to avoid addition reflection if it
            // is not needed.
            if (_validType == null) _validType = XamlTypeMapper.GetPropertyType(PropertyMember);
            return _validType;
        }
    }

    internal object PropertyMember { get; }


    private Type _validType;
    private Type _declaringType;
}

internal class XamlPropertyComplexStartNode : XamlPropertyBaseNode
{
    internal XamlPropertyComplexStartNode(
        int lineNumber,
        int linePosition,
        int depth,
        object propertyMember, // DependencyProperty or MethodInfo or PropertyInfo
        string assemblyName,
        string typeFullName,
        string propertyName)
        : base(XamlNodeType.PropertyComplexStart,
            lineNumber,
            linePosition,
            depth,
            propertyMember,
            assemblyName,
            typeFullName,
            propertyName)
    {
    }

    internal XamlPropertyComplexStartNode(
        XamlNodeType token,
        int lineNumber,
        int linePosition,
        int depth,
        object propertyMember, // DependencyProperty or MethodInfo or PropertyInfo
        string assemblyName,
        string typeFullName,
        string propertyName)
        : base(token,
            lineNumber,
            linePosition,
            depth,
            propertyMember,
            assemblyName,
            typeFullName,
            propertyName)
    {
    }
}

internal class XamlPropertyComplexEndNode : XamlNode
{
    internal XamlPropertyComplexEndNode(
        int lineNumber,
        int linePosition,
        int depth)
        : base(XamlNodeType.PropertyComplexEnd, lineNumber, linePosition, depth)
    {
    }

    internal XamlPropertyComplexEndNode(
        XamlNodeType token,
        int lineNumber,
        int linePosition,
        int depth)
        : base(token, lineNumber, linePosition, depth)
    {
    }
}

internal class XamlPropertyWithExtensionNode : XamlPropertyBaseNode
{
    internal XamlPropertyWithExtensionNode(
        int lineNumber,
        int linePosition,
        int depth,
        object propertyMember, // DependencyProperty, MethodInfo or PropertyInfo
        string assemblyName,
        string typeFullName,
        string propertyName,
        string value,
        short extensionTypeId,
        bool isValueNestedExtension,
        bool isValueTypeExtension) : base(XamlNodeType.PropertyWithExtension,
        lineNumber,
        linePosition,
        depth,
        propertyMember,
        assemblyName,
        typeFullName,
        propertyName)
    {
        Value = value;
        ExtensionTypeId = extensionTypeId;
        IsValueNestedExtension = isValueNestedExtension;
        IsValueTypeExtension = isValueTypeExtension;
        DefaultTargetType = null;
    }

    internal short ExtensionTypeId { get; }

    internal string Value { get; }

    internal bool IsValueNestedExtension { get; }

    internal bool IsValueTypeExtension { get; }

    internal Type DefaultTargetType { get; set; }
}

internal class XamlPropertyNode : XamlPropertyBaseNode
{
    internal XamlPropertyNode(
        int lineNumber,
        int linePosition,
        int depth,
        object propertyMember, // DependencyProperty, MethodInfo or PropertyInfo
        string assemblyName,
        string typeFullName,
        string propertyName,
        string value,
        BamlAttributeUsage attributeUsage,
        bool complexAsSimple) : base(XamlNodeType.Property,
        lineNumber,
        linePosition,
        depth,
        propertyMember,
        assemblyName,
        typeFullName,
        propertyName)
    {
        Value = value;
        AttributeUsage = attributeUsage;
        ComplexAsSimple = complexAsSimple;
    }

    internal XamlPropertyNode(
        int lineNumber,
        int linePosition,
        int depth,
        object propertyMember, // DependencyProperty, MethodInfo or PropertyInfo
        string assemblyName,
        string typeFullName,
        string propertyName,
        string value,
        BamlAttributeUsage attributeUsage,
        bool complexAsSimple,
        bool isDefinitionName) : this(lineNumber,
        linePosition,
        depth,
        propertyMember,
        assemblyName,
        typeFullName,
        propertyName,
        value,
        attributeUsage,
        complexAsSimple)
    {
        _isDefinitionName = isDefinitionName;
    }

#if PBTCOMPILER
        internal bool IsDefinitionName
        {
            get { return _isDefinitionName; }
        }
#endif

    internal string Value { get; private set; }

    internal void SetValue(string value)
    {
        Value = value;
    }

    internal Type ValueDeclaringType
    {
        get
        {
            if (_valueDeclaringType == null) return PropDeclaringType;

            return _valueDeclaringType;
        }
        set => _valueDeclaringType = value;
    }

    internal string ValuePropertyName
    {
        get
        {
            if (_valuePropertyName == null) return PropName;

            return _valuePropertyName;
        }
        set => _valuePropertyName = value;
    }

    internal Type ValuePropertyType
    {
        get
        {
            if (_valuePropertyType == null) return PropValidType;

            return _valuePropertyType;
        }
        set => _valuePropertyType = value;
    }


    internal object ValuePropertyMember
    {
        get
        {
            if (_valuePropertyMember == null) return PropertyMember;

            return _valuePropertyMember;
        }
        set => _valuePropertyMember = value;
    }

    // Indicates if the valueId been explcitly set
    internal bool HasValueId { get; private set; }

    // This is either a known dependency property Id or a 
    // TypeId of the resolved owner type of a DP that is the
    // value of this property node.
    internal short ValueId
    {
        get => _valueId;
        set
        {
            _valueId = value;
            HasValueId = true;
        }
    }

    // If ValueId is a TypeId, this stores the name of the DP.
    internal string MemberName { get; set; }

    // The type to resolve the DP value against if Onwer is not explicitly specified.
    internal Type DefaultTargetType { get; set; }

    internal BamlAttributeUsage AttributeUsage { get; }

    internal bool ComplexAsSimple { get; }

    private bool _isDefinitionName;

    // Variables for holding property info when this property's value is
    // resolved using the attributes of another property.
    private Type _valueDeclaringType;
    private string _valuePropertyName;
    private Type _valuePropertyType;
    private object _valuePropertyMember;
    private short _valueId;
}

internal class XamlPropertyWithTypeNode : XamlPropertyBaseNode
{
    internal XamlPropertyWithTypeNode(
        int lineNumber,
        int linePosition,
        int depth,
        object propertyMember, // DependencyProperty, MethodInfo or PropertyInfo
        string assemblyName,
        string typeFullName,
        string propertyName,
        string valueTypeFullName, // String value of type, in the form Namespace.Typename
        string valueAssemblyName, // Assembly name where type value is defined.
        Type valueElementType, // Actual type of the valueTypeFullname.
        string valueSerializerTypeFullName,
        string valueSerializerTypeAssemblyName) :
        base(XamlNodeType.PropertyWithType,
            lineNumber,
            linePosition,
            depth,
            propertyMember,
            assemblyName,
            typeFullName,
            propertyName)
    {
        ValueTypeFullName = valueTypeFullName;
        ValueTypeAssemblyName = valueAssemblyName;
        ValueElementType = valueElementType;
        ValueSerializerTypeFullName = valueSerializerTypeFullName;
        ValueSerializerTypeAssemblyName = valueSerializerTypeAssemblyName;
    }

    internal string ValueTypeFullName { get; }

    internal string ValueTypeAssemblyName { get; }

    internal Type ValueElementType { get; }

    internal string ValueSerializerTypeFullName { get; }

    internal string ValueSerializerTypeAssemblyName { get; }
}

internal class XamlUnknownAttributeNode : XamlAttributeNode
{
    internal XamlUnknownAttributeNode(
        int lineNumber,
        int linePosition,
        int depth,
        string xmlNamespace,
        string name,
        string value,
        BamlAttributeUsage attributeUsage)
        : base(XamlNodeType.UnknownAttribute, lineNumber, linePosition,
            depth, value)
    {
        XmlNamespace = xmlNamespace;
        Name = name;
        _attributeUsage = attributeUsage;
    }

    internal string XmlNamespace { get; }

    internal string Name { get; }

#if PBTCOMPILER
        internal BamlAttributeUsage AttributeUsage
        {
            get { return _attributeUsage; }
        }

        internal string OwnerTypeFullName
        {
            get { return _ownerTypeFullName; }
            set { _ownerTypeFullName = value; }
        }

        private string _ownerTypeFullName;
#endif

    private BamlAttributeUsage _attributeUsage;
}

[DebuggerDisplay("Elem:{TypeFullName}")]
internal class XamlElementStartNode : XamlNode
{
    internal XamlElementStartNode(
        int lineNumber,
        int linePosition,
        int depth,
        string assemblyName,
        string typeFullName,
        Type elementType,
        Type serializerType)
        : this(XamlNodeType.ElementStart,
            lineNumber,
            linePosition,
            depth,
            assemblyName,
            typeFullName,
            elementType,
            serializerType,
            false /*isEmptyElement*/,
            false /*needsDictionaryKey*/,
            false /*isInjected*/)
    {
    }

    internal XamlElementStartNode(
        XamlNodeType tokenType,
        int lineNumber,
        int linePosition,
        int depth,
        string assemblyName,
        string typeFullName,
        Type elementType,
        Type serializerType,
        bool isEmptyElement,
        bool needsDictionaryKey,
        bool isInjected)
        : base(tokenType, lineNumber, linePosition, depth)

    {
        AssemblyName = assemblyName;
        TypeFullName = typeFullName;
        ElementType = elementType;
        SerializerType = serializerType;
        _isEmptyElement = isEmptyElement;
        _needsDictionaryKey = needsDictionaryKey;
        CreateUsingTypeConverter = false;
        IsInjected = isInjected;
    }


    internal string AssemblyName { get; }

    internal string TypeFullName { get; }

    internal Type ElementType { get; }

    internal Type SerializerType { get; }

    internal string SerializerTypeFullName =>
        SerializerType == null ? string.Empty : SerializerType.FullName;

    internal bool CreateUsingTypeConverter { get; set; }

#if PBTCOMPILER
        // True if this element is the top level element in a dictionary, which
        // means that we have to have a key associated with it.
        internal bool NeedsDictionaryKey
        {
            get { return _needsDictionaryKey; }
        }
#endif

    internal bool IsInjected { get; set; }

    private bool _isEmptyElement;
    private bool _needsDictionaryKey;
}

internal class XamlConstructorParametersStartNode : XamlNode
{
    internal XamlConstructorParametersStartNode(
        int lineNumber,
        int linePosition,
        int depth)
        : base(XamlNodeType.ConstructorParametersStart, lineNumber, linePosition, depth)
    {
    }
}

internal class XamlConstructorParametersEndNode : XamlNode
{
    internal XamlConstructorParametersEndNode(
        int lineNumber,
        int linePosition,
        int depth)
        : base(XamlNodeType.ConstructorParametersEnd, lineNumber, linePosition, depth)
    {
    }
}

#if PBTCOMPILER
    internal class XamlConstructorParameterTypeNode : XamlNode
    {
        internal XamlConstructorParameterTypeNode(
            int lineNumber,
            int linePosition,
            int depth,
            string   valueTypeFullName,  // String value of type, in the form Namespace.Typename
            string   valueAssemblyName,  // Assembly name where type value is defined.
            Type     valueElementType)   // Actual type of the valueTypeFullname.
            : base (XamlNodeType.ConstructorParameterType,lineNumber,linePosition,depth)
        {
            _valueTypeFullname = valueTypeFullName;
            _valueTypeAssemblyName = valueAssemblyName;
            _valueElementType = valueElementType;
        }

        internal string ValueTypeFullName
        {
            get { return _valueTypeFullname;}
        }
        
        internal string ValueTypeAssemblyName
        {
            get { return _valueTypeAssemblyName;}
        }
        
        internal Type ValueElementType
        {
            get { return _valueElementType;}
        }

        private string    _valueTypeFullname;
        private string    _valueTypeAssemblyName;
        private Type      _valueElementType;
    }
#endif

internal class XamlElementEndNode : XamlNode
{
    internal XamlElementEndNode(
        int lineNumber,
        int linePosition,
        int depth)
        : this(XamlNodeType.ElementEnd, lineNumber, linePosition, depth)
    {
    }

    internal XamlElementEndNode(
        XamlNodeType tokenType,
        int lineNumber,
        int linePosition,
        int depth)
        : base(tokenType, lineNumber, linePosition, depth)
    {
    }
}

[DebuggerDisplay("Cont:{Content}")]
internal class XamlLiteralContentNode : XamlNode
{
    internal XamlLiteralContentNode(
        int lineNumber,
        int linePosition,
        int depth,
        string content)
        : base(XamlNodeType.LiteralContent, lineNumber, linePosition, depth)
    {
        Content = content;
    }

    internal string Content { get; }
}

[DebuggerDisplay("Attr:{Value}")]
internal class XamlAttributeNode : XamlNode
{
    internal XamlAttributeNode(
        XamlNodeType tokenType,
        int lineNumber,
        int linePosition,
        int depth,
        string value)
        : base(tokenType, lineNumber, linePosition, depth)
    {
        Value = value;
    }

    internal string Value { get; }
}

internal class XamlUnknownTagStartNode : XamlAttributeNode
{
    internal XamlUnknownTagStartNode(
        int lineNumber,
        int linePosition,
        int depth,
        string xmlNamespace,
        string value)
        : base(XamlNodeType.UnknownTagStart, lineNumber, linePosition, depth,
            value)
    {
        XmlNamespace = xmlNamespace;
    }

    internal string XmlNamespace { get; }
}

internal class XamlUnknownTagEndNode : XamlNode
{
    internal XamlUnknownTagEndNode(
        int lineNumber,
        int linePosition,
        int depth,
        string localName,
        string xmlNamespace)
        : base(XamlNodeType.UnknownTagEnd, lineNumber, linePosition, depth)
    {
        _localName = localName;
        _xmlNamespace = xmlNamespace;
    }

#if PBTCOMPILER
        internal string LocalName
        {
            get { return _localName; }
        }

        internal string XmlNamespace
        {
            get { return _xmlNamespace; }
        }

#endif // PBTCOMPILER

    private string _localName;
    private string _xmlNamespace;
}

#if !PBTCOMPILER
internal class XamlRoutedEventNode : XamlAttributeNode
{
    internal XamlRoutedEventNode(
        int lineNumber,
        int linePosition,
        int depth,
        RoutedEvent routedEvent,
        string assemblyName,
        string typeFullName,
        string routedEventName,
        string value)
        : base(XamlNodeType.RoutedEvent, lineNumber, linePosition, depth, value)
    {
        Event = routedEvent;
        AssemblyName = assemblyName;
        TypeFullName = typeFullName;
        EventName = routedEventName;
    }

    internal RoutedEvent Event { get; }

    internal string AssemblyName { get; }

    internal string TypeFullName { get; }

    internal string EventName { get; }
}

#endif

[DebuggerDisplay("Xmlns:{_prefix)={_xmlNamespace}")]
internal class XamlXmlnsPropertyNode : XamlNode
{
    internal XamlXmlnsPropertyNode(
        int lineNumber,
        int linePosition,
        int depth,
        string prefix,
        string xmlNamespace)
        : base(XamlNodeType.XmlnsProperty, lineNumber, linePosition, depth)
    {
        Prefix = prefix;
        XmlNamespace = xmlNamespace;
    }

    internal string Prefix { get; }

    internal string XmlNamespace { get; }
}

[DebuggerDisplay("PIMap:{XmlNamespace}={ClrNamespace};{_assy}")]
internal class XamlPIMappingNode : XamlNode
{
    private readonly string _assy;

    internal XamlPIMappingNode(
        int lineNumber,
        int linePosition,
        int depth,
        string xmlNamespace,
        string clrNamespace,
        string assemblyName)
        : base(XamlNodeType.PIMapping, lineNumber, linePosition, depth)
    {
        XmlNamespace = xmlNamespace;
        ClrNamespace = clrNamespace;
        _assy = assemblyName;
    }

    internal string XmlNamespace { get; }

    internal string ClrNamespace { get; }

    internal string AssemblyName
    {
        get { return _assy; }
#if PBTCOMPILER
            set { _assy = value;}
#endif
    }
}

internal class XamlClrEventNode : XamlAttributeNode
{
    internal XamlClrEventNode(
        int lineNumber,
        int linePosition,
        int depth,
        string eventName,
        MemberInfo eventMember, // Could either be an eventinfo or a methodinfo for the Add<EventName>Handler method
        string value)
        : base(XamlNodeType.ClrEvent, lineNumber, linePosition, depth, value)
    {
#if PBTCOMPILER
            _eventName = eventName;
            _eventMember = eventMember;
#if HANDLEDEVENTSTOO
            _handledEventsToo = false;
#endif
#endif
    }

#if PBTCOMPILER
        internal string EventName
        {
            get { return _eventName;}
        }

        internal MemberInfo EventMember
        {
            get { return _eventMember; }
        }

        //
        // The type of the listener.  This is relevant for
        // attached events, where the type of the listener is
        // different from the type of the event.  This is used
        // by the markup compiler.
        //
        internal Type ListenerType
        {
            get { return _listenerType; }
            set { _listenerType = value; }
        }


#if HANDLEDEVENTSTOO
        internal bool HandledEventsToo
        {
            get { return _handledEventsToo; }
            set { _handledEventsToo = value; }
        }
#endif
        internal bool IsStyleSetterEvent
        {
            get { return _isStyleSetterEvent; }
            set { _isStyleSetterEvent = value; }
        }
        
        internal bool IsTemplateEvent
        {
            get { return _isTemplateEvent; }
            set { _isTemplateEvent = value; }
        }
        
        internal bool IsOriginatingEvent
        {
            get { return _isOriginatingEvent; }
            set { _isOriginatingEvent = value; }
        }
        
        internal bool IsSameScope
        {
            get { return _isSameScope; }
            set { _isSameScope = value; }
        }
        
        internal string LocalAssemblyName
        {
            get { return _localAssemblyName; }
            set { _localAssemblyName = value; }
        }
        
        internal Int32 ConnectionId
        {
            get { return _connectionId; }
            set { _connectionId = value; }
        }

#if HANDLEDEVENTSTOO
        bool _handledEventsToo;
#endif

        private Type _listenerType;
        private bool _isStyleSetterEvent;
        private bool _isTemplateEvent;
        private bool _isOriginatingEvent = true;
        private bool _isSameScope;
        private string _localAssemblyName;
        private Int32 _connectionId;
        private string _eventName;
        private MemberInfo _eventMember;
#endif
}

internal class XamlPropertyArrayStartNode : XamlPropertyComplexStartNode
{
    internal XamlPropertyArrayStartNode(
        int lineNumber,
        int linePosition,
        int depth,
        object propertyMember, // DependencyProperty, MethodInfo or PropertyInfo
        string assemblyName,
        string typeFullName,
        string propertyName) : base(XamlNodeType.PropertyArrayStart,
        lineNumber,
        linePosition,
        depth,
        propertyMember,
        assemblyName,
        typeFullName,
        propertyName)
    {
    }
}

internal class XamlPropertyIListStartNode : XamlPropertyComplexStartNode
{
    internal XamlPropertyIListStartNode(
        int lineNumber,
        int linePosition,
        int depth,
        object propertyMember, // DependencyProperty, MethodInfo or PropertyInfo
        string assemblyName,
        string typeFullName,
        string propertyName) : base(XamlNodeType.PropertyIListStart,
        lineNumber,
        linePosition,
        depth,
        propertyMember,
        assemblyName,
        typeFullName,
        propertyName)
    {
    }
}

internal class XamlPropertyIDictionaryStartNode : XamlPropertyComplexStartNode
{
    internal XamlPropertyIDictionaryStartNode(
        int lineNumber,
        int linePosition,
        int depth,
        object propertyMember, // DependencyProperty, MethodInfo or PropertyInfo
        string assemblyName,
        string typeFullName,
        string propertyName) : base(XamlNodeType.PropertyIDictionaryStart,
        lineNumber,
        linePosition,
        depth,
        propertyMember,
        assemblyName,
        typeFullName,
        propertyName)
    {
    }
}

internal class XamlPropertyArrayEndNode : XamlPropertyComplexEndNode
{
    internal XamlPropertyArrayEndNode(
        int lineNumber,
        int linePosition,
        int depth)
        : base(XamlNodeType.PropertyArrayEnd, lineNumber, linePosition, depth)
    {
    }
}

internal class XamlPropertyIListEndNode : XamlPropertyComplexEndNode
{
    internal XamlPropertyIListEndNode(
        int lineNumber,
        int linePosition,
        int depth)
        : base(XamlNodeType.PropertyIListEnd, lineNumber, linePosition, depth)
    {
    }
}

internal class XamlPropertyIDictionaryEndNode : XamlPropertyComplexEndNode
{
    internal XamlPropertyIDictionaryEndNode(int lineNumber, int linePosition, int depth)
        : base(XamlNodeType.PropertyIDictionaryEnd, lineNumber, linePosition, depth)
    {
    }
}

internal class XamlEndAttributesNode : XamlNode
{
    internal XamlEndAttributesNode(
        int lineNumber,
        int linePosition,
        int depth,
        bool compact)
        : base(XamlNodeType.EndAttributes, lineNumber, linePosition, depth)
    {
        IsCompact = compact;
    }

    internal bool IsCompact { get; }
}

internal class XamlDefTagNode : XamlAttributeNode
{
    internal XamlDefTagNode(
        int lineNumber,
        int linePosition,
        int depth,
        bool isEmptyElement,
        XmlReader xmlReader,
        string defTagName)
        : base(XamlNodeType.DefTag, lineNumber, linePosition, depth, defTagName)
    {
#if PBTCOMPILER
            _xmlReader = xmlReader;
            _isEmptyElement = isEmptyElement;
#endif
    }

#if PBTCOMPILER
        internal XmlReader XmlReader
        {
            get { return _xmlReader; }
        }

        internal bool IsEmptyElement
        {
            get { return _isEmptyElement; }
        }

        private XmlReader _xmlReader;
        private bool _isEmptyElement;
#endif
}

internal class XamlDefAttributeNode : XamlAttributeNode
{
#if !PBTCOMPILER
    internal XamlDefAttributeNode(
        int lineNumber,
        int linePosition,
        int depth,
        string name,
        string value)
        : base(XamlNodeType.DefAttribute, lineNumber, linePosition, depth, value)
    {
        AttributeUsage = BamlAttributeUsage.Default;
        Name = name;
    }
#endif

    internal XamlDefAttributeNode(
        int lineNumber,
        int linePosition,
        int depth,
        string name,
        string value,
        BamlAttributeUsage bamlAttributeUsage)
        : base(XamlNodeType.DefAttribute, lineNumber, linePosition, depth, value)
    {
        AttributeUsage = bamlAttributeUsage;
        Name = name;
    }

    internal string Name { get; }

    internal BamlAttributeUsage AttributeUsage { get; }
}

internal class XamlDefAttributeKeyTypeNode : XamlAttributeNode
{
    internal XamlDefAttributeKeyTypeNode(
        int lineNumber,
        int linePosition,
        int depth,
        string value, // Full type name of the type
        string assemblyName, // Full assembly name where the value type is defined
        Type valueType) // Actual Type, if known.
        : base(XamlNodeType.DefKeyTypeAttribute, lineNumber, linePosition, depth, value)
    {
        AssemblyName = assemblyName;
        ValueType = valueType;
    }

    internal string AssemblyName { get; }

    internal Type ValueType { get; }
}

internal class XamlPresentationOptionsAttributeNode : XamlAttributeNode
{
    //internal BamlAttributeUsage AttributeUsage
    //{
    //    get { return BamlAttributeUsage.Default; }
    //}

    internal XamlPresentationOptionsAttributeNode(
        int lineNumber,
        int linePosition,
        int depth,
        string name,
        string value)
        : base(XamlNodeType.PresentationOptionsAttribute, lineNumber, linePosition, depth, value)
    {
        Name = name;
    }

    internal string Name { get; }
}

internal class XamlKeyElementStartNode : XamlElementStartNode
{
    internal XamlKeyElementStartNode(
        int lineNumber,
        int linePosition,
        int depth,
        string assemblyName,
        string typeFullName,
        Type elementType,
        Type serializerType)
        : base(XamlNodeType.KeyElementStart,
            lineNumber,
            linePosition,
            depth,
            assemblyName,
            typeFullName,
            elementType,
            serializerType,
            false,
            false,
            false)
    {
    }
}

internal class XamlKeyElementEndNode : XamlElementEndNode
{
    internal XamlKeyElementEndNode(
        int lineNumber,
        int linePosition,
        int depth)
        : base(XamlNodeType.KeyElementEnd, lineNumber, linePosition, depth)
    {
    }
}

internal class XamlContentPropertyNode : XamlNode
{
    private readonly object _propertyMember;

    private Type _declaringType;
    private Type _validType;

    internal XamlContentPropertyNode(
        int lineNumber,
        int linePosition,
        int depth,
        object propertyMember, // DependencyProperty or MethodInfo or PropertyInfo
        string assemblyName,
        string typeFullName,
        string propertyName)
        : base(XamlNodeType.ContentProperty,
            lineNumber,
            linePosition,
            depth)
    {
        if (typeFullName == null) throw new ArgumentNullException(nameof(typeFullName));
        if (propertyName == null) throw new ArgumentNullException(nameof(propertyName));

        _propertyMember = propertyMember;
        AssemblyName = assemblyName;
        TypeFullName = typeFullName;
        PropName = propertyName;
    }

    internal string AssemblyName { get; }

    internal string TypeFullName { get; }

    internal string PropName { get; }

    internal Type PropDeclaringType
    {
        get
        {
            // Lazy initialize this to avoid addition reflection if it
            // is not needed.
            if (_declaringType == null && _propertyMember != null)
                _declaringType = XamlTypeMapper.GetDeclaringType(_propertyMember);
            return _declaringType;
        }
    }

    internal Type PropValidType
    {
        get
        {
            // Lazy initialize this to avoid addition reflection if it
            // is not needed.
            if (_validType == null) _validType = XamlTypeMapper.GetPropertyType(_propertyMember);
            return _validType;
        }
    }
}