// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: BamlTreeNode structures 
//

using System.Windows;
using System.Windows.Markup;

namespace MS.Internal.Globalization;

internal sealed class BamlTree
{
    private List<BamlTreeNode> _nodeList; // stores flattened baml tree in depth first order

    private BamlTreeNode _root; // the root of the tree

    internal BamlTree()
    {
    }

    internal BamlTree(BamlTreeNode root, int size)
    {
        Debug.Assert(root != null, "Baml tree root is null!");
        Debug.Assert(size > 0, "Baml tree size is less than 1");

        _root = root;
        _nodeList = new List<BamlTreeNode>(size);
        CreateInternalIndex(ref _root, ref _nodeList, false);
    }

    internal BamlTreeNode Root => _root;

    internal int Size => _nodeList.Count;

    // index into the flattened baml tree
    internal BamlTreeNode this[int i] => _nodeList[i];

    // create a deep copy of the tree
    internal BamlTree Copy()
    {
        // create new root and new list
        var newTreeRoot = _root;
        List<BamlTreeNode> newNodeList = new(Size);

        // create a new copy of the tree.
        CreateInternalIndex(ref newTreeRoot, ref newNodeList, true);

        BamlTree newTree = new()
        {
            _root = newTreeRoot,
            _nodeList = newNodeList
        };

        return newTree;
    }

    // adds a node into the flattened tree node list.
    internal void AddTreeNode(BamlTreeNode node)
    {
        _nodeList.Add(node);
    }

    // travese the tree and store the node in the arraylist in the same order as travesals.
    // it can also create a a new tree by give true to "toCopy"
    private void CreateInternalIndex(ref BamlTreeNode parent, ref List<BamlTreeNode> nodeList, bool toCopy)
    {
        // gets the old children
        var children = parent.Children;

        if (toCopy)
        {
            // creates a copy of the current node
            parent = parent.Copy();
            if (children != null)
                // create an new list if there are children.
                parent.Children = new List<BamlTreeNode>(children.Count);
        }

        // add the node to the flattened list
        nodeList.Add(parent);

        // return if this is the leaf
        if (children == null)
            return;

        // for each child
        for (var i = 0; i < children.Count; i++)
        {
            // get to the child
            var child = children[i];

            // recursively create index
            CreateInternalIndex(ref child, ref nodeList, toCopy);

            if (toCopy)
            {
                // if toCopy, we link the new child and new parent.
                child.Parent = parent;
                parent.Children.Add(child);
            }
        }
    }
}

internal interface ILocalizabilityInheritable
{
    ILocalizabilityInheritable LocalizabilityAncestor { get; }

    LocalizabilityAttribute InheritableAttribute { get; set; }

    bool IsIgnored { get; set; }
}

internal abstract class BamlTreeNode
{
    protected List<BamlTreeNode> _children; // the children list.      

    protected BamlNodeType _nodeType; // node type
    protected BamlTreeNode _parent; // the tree parent of this node 

    private BamlTreeNodeState _state; // the state of this tree node

    internal BamlTreeNode(BamlNodeType type)
    {
        NodeType = type;
    }


    internal BamlNodeType NodeType
    {
        get => _nodeType;
        set => _nodeType = value;
    }

    internal List<BamlTreeNode> Children
    {
        get => _children;
        set => _children = value;
    }


    internal BamlTreeNode Parent
    {
        get => _parent;
        set => _parent = value;
    }


    internal bool Formatted
    {
        get => (_state & BamlTreeNodeState.ContentFormatted) != 0;
        set
        {
            if (value)
                _state |= BamlTreeNodeState.ContentFormatted;
            else
                _state &= ~BamlTreeNodeState.ContentFormatted;
        }
    }


    internal bool Visited
    {
        get => (_state & BamlTreeNodeState.NodeVisited) != 0;
        set
        {
            if (value)
                _state |= BamlTreeNodeState.NodeVisited;
            else
                _state &= ~BamlTreeNodeState.NodeVisited;
        }
    }

    internal bool Unidentifiable
    {
        get => (_state & BamlTreeNodeState.Unidentifiable) != 0;
        set
        {
            if (value)
                _state |= BamlTreeNodeState.Unidentifiable;
            else
                _state &= ~BamlTreeNodeState.Unidentifiable;
        }
    }


    internal void AddChild(BamlTreeNode child)
    {
        _children ??= new List<BamlTreeNode>();

        _children.Add(child); // Add the children
        child.Parent = this; // Link to its parent
    }

    internal abstract BamlTreeNode Copy();

    internal abstract void Serialize(BamlWriter writer);

    [Flags]
    private enum BamlTreeNodeState : byte
    {
        None = 0,

        ContentFormatted = 1,

        NodeVisited = 2,

        Unidentifiable = 4
    }
}

internal sealed class BamlStartDocumentNode : BamlTreeNode, ILocalizabilityInheritable
{
    internal BamlStartDocumentNode() : base(BamlNodeType.StartDocument)
    {
    }

    public ILocalizabilityInheritable LocalizabilityAncestor =>
        // return null as StartDocument is the root of the inheritance tree
        null;

    public LocalizabilityAttribute InheritableAttribute
    {
        get
        {
            // return the default attribute as it is at the root of the inheritance
            LocalizabilityAttribute defaultAttribute = new(LocalizationCategory.None)
            {
                Readability = Readability.Readable,
                Modifiability = Modifiability.Modifiable
            };
            return defaultAttribute;
        }
        set { }
    }

    public bool IsIgnored
    {
        get => false;
        set { }
    }

    internal override void Serialize(BamlWriter writer)
    {
        writer.WriteStartDocument();
    }

    internal override BamlTreeNode Copy()
    {
        return new BamlStartDocumentNode();
    }
}

internal sealed class BamlEndDocumentNode : BamlTreeNode
{
    internal BamlEndDocumentNode() : base(BamlNodeType.EndDocument)
    {
    }

    internal override void Serialize(BamlWriter writer)
    {
        writer.WriteEndDocument();
    }

    internal override BamlTreeNode Copy()
    {
        return new BamlEndDocumentNode();
    }
}

internal sealed class BamlConnectionIdNode : BamlTreeNode
{
    private readonly int _connectionId;

    internal BamlConnectionIdNode(int connectionId) : base(BamlNodeType.ConnectionId)
    {
        _connectionId = connectionId;
    }

    internal override void Serialize(BamlWriter writer)
    {
        writer.WriteConnectionId(_connectionId);
    }

    internal override BamlTreeNode Copy()
    {
        return new BamlConnectionIdNode(_connectionId);
    }
}

internal sealed class BamlStartElementNode : BamlTreeNode, ILocalizabilityInheritable
{
    private readonly bool _isInjected;
    private readonly bool _useTypeConverter;
    private LocalizabilityAttribute _inheritableAttribute;
    private ILocalizabilityInheritable _localizabilityAncestor;

    internal BamlStartElementNode(
        string assemblyName,
        string typeFullName,
        bool isInjected,
        bool useTypeConverter
    ) : base(BamlNodeType.StartElement)
    {
        AssemblyName = assemblyName;
        TypeFullName = typeFullName;
        _isInjected = isInjected;
        _useTypeConverter = useTypeConverter;
    }


    internal string AssemblyName { get; }

    internal string TypeFullName { get; }

    internal string Content { get; set; }

    internal string Uid { get; set; }

    public ILocalizabilityInheritable LocalizabilityAncestor
    {
        // Baml element node inherit from parent element
        get
        {
            if (_localizabilityAncestor == null)
                // walk up the tree to find a parent node that is ILocalizabilityInheritable
                for (var parentNode = Parent;
                     _localizabilityAncestor == null && parentNode != null;
                     parentNode = parentNode.Parent)
                    _localizabilityAncestor = parentNode as ILocalizabilityInheritable;

            return _localizabilityAncestor;
        }
    }

    public LocalizabilityAttribute InheritableAttribute
    {
        get => _inheritableAttribute;
        set
        {
            Debug.Assert(value.Category is not LocalizationCategory.Ignore and not LocalizationCategory.Inherit);
            _inheritableAttribute = value;
        }
    }

    public bool IsIgnored { get; set; }

    internal override void Serialize(BamlWriter writer)
    {
        writer.WriteStartElement(AssemblyName, TypeFullName, _isInjected, _useTypeConverter);
    }

    internal override BamlTreeNode Copy()
    {
        BamlStartElementNode node = new(AssemblyName, TypeFullName, _isInjected, _useTypeConverter)
        {
            Content = Content,
            Uid = Uid,
            _inheritableAttribute = _inheritableAttribute
        };
        return node;
    }

    internal void InsertProperty(BamlTreeNode child)
    {
        if (_children == null)
        {
            AddChild(child);
        }
        else
        {
            var lastProperty = 0;
            for (var i = 0; i < _children.Count; i++)
                if (_children[i].NodeType == BamlNodeType.Property)
                    lastProperty = i;

            _children.Insert(lastProperty, child);
            child.Parent = this;
        }
    }
}

internal sealed class BamlEndElementNode : BamlTreeNode
{
    internal BamlEndElementNode() : base(BamlNodeType.EndElement)
    {
    }

    internal override void Serialize(BamlWriter writer)
    {
        writer.WriteEndElement();
    }

    internal override BamlTreeNode Copy()
    {
        return new BamlEndElementNode();
    }
}

internal sealed class BamlXmlnsPropertyNode : BamlTreeNode
{
    private readonly string _prefix;
    private readonly string _xmlns;

    internal BamlXmlnsPropertyNode(
        string prefix,
        string xmlns
    ) : base(BamlNodeType.XmlnsProperty)
    {
        _prefix = prefix;
        _xmlns = xmlns;
    }

    internal override void Serialize(BamlWriter writer)
    {
        writer.WriteXmlnsProperty(_prefix, _xmlns);
    }

    internal override BamlTreeNode Copy()
    {
        return new BamlXmlnsPropertyNode(_prefix, _xmlns);
    }
}

internal class BamlStartComplexPropertyNode : BamlTreeNode, ILocalizabilityInheritable
{
    protected string _assemblyName;
    private LocalizabilityAttribute _inheritableAttribute;

    protected string _ownerTypeFullName;
    protected string _propertyName;

    internal BamlStartComplexPropertyNode(
        string assemblyName,
        string ownerTypeFullName,
        string propertyName
    ) : base(BamlNodeType.StartComplexProperty)
    {
        _assemblyName = assemblyName;
        _ownerTypeFullName = ownerTypeFullName;
        _propertyName = propertyName;
    }

    internal string AssemblyName => _assemblyName;

    internal string PropertyName => _propertyName;

    internal string OwnerTypeFullName => _ownerTypeFullName;

    public ILocalizabilityInheritable LocalizabilityAncestor { get; set; }

    public LocalizabilityAttribute InheritableAttribute
    {
        get => _inheritableAttribute;
        set
        {
            Debug.Assert(value.Category is not LocalizationCategory.Ignore and not LocalizationCategory.Inherit);
            _inheritableAttribute = value;
        }
    }

    public bool IsIgnored { get; set; }

    internal override void Serialize(BamlWriter writer)
    {
        writer.WriteStartComplexProperty(
            _assemblyName,
            _ownerTypeFullName,
            _propertyName
        );
    }

    internal override BamlTreeNode Copy()
    {
        return new BamlStartComplexPropertyNode(
            _assemblyName,
            _ownerTypeFullName,
            _propertyName
        );
    }
}

internal sealed class BamlEndComplexPropertyNode : BamlTreeNode
{
    internal BamlEndComplexPropertyNode() : base(BamlNodeType.EndComplexProperty)
    {
    }

    internal override void Serialize(BamlWriter writer)
    {
        writer.WriteEndComplexProperty();
    }

    internal override BamlTreeNode Copy()
    {
        return new BamlEndComplexPropertyNode();
    }
}

internal sealed class BamlPropertyNode : BamlStartComplexPropertyNode
{
    private readonly BamlAttributeUsage _attributeUsage;

    internal BamlPropertyNode(
        string assemblyName,
        string ownerTypeFullName,
        string propertyName,
        string value,
        BamlAttributeUsage usage
    ) : base(assemblyName, ownerTypeFullName, propertyName)
    {
        Value = value;
        _attributeUsage = usage;
        _nodeType = BamlNodeType.Property;
    }

    internal string Value { get; set; }

    internal int Index { get; set; }

    internal override void Serialize(BamlWriter writer)
    {
        // skip seralizing Localization.Comments and Localization.Attributes properties
        if (!LocComments.IsLocCommentsProperty(_ownerTypeFullName, _propertyName)
            && !LocComments.IsLocLocalizabilityProperty(_ownerTypeFullName, _propertyName))
            writer.WriteProperty(
                _assemblyName,
                _ownerTypeFullName,
                _propertyName,
                Value,
                _attributeUsage
            );
    }

    internal override BamlTreeNode Copy()
    {
        return new BamlPropertyNode(
            _assemblyName,
            _ownerTypeFullName,
            _propertyName,
            Value,
            _attributeUsage
        );
    }
}

internal sealed class BamlLiteralContentNode : BamlTreeNode
{
    internal BamlLiteralContentNode(string literalContent) : base(BamlNodeType.LiteralContent)
    {
        Content = literalContent;
    }

    internal string Content { get; set; }

    internal override void Serialize(BamlWriter writer)
    {
        writer.WriteLiteralContent(Content);
    }

    internal override BamlTreeNode Copy()
    {
        return new BamlLiteralContentNode(Content);
    }
}

internal sealed class BamlTextNode : BamlTreeNode
{
    private readonly string _typeConverterAssemblyName;
    private readonly string _typeConverterName;

    internal BamlTextNode(string text) : this(text, null, null)
    {
    }

    internal BamlTextNode(
        string text,
        string typeConverterAssemblyName,
        string typeConverterName
    ) : base(BamlNodeType.Text)
    {
        Content = text;
        _typeConverterAssemblyName = typeConverterAssemblyName;
        _typeConverterName = typeConverterName;
    }

    internal string Content { get; }

    internal override void Serialize(BamlWriter writer)
    {
        writer.WriteText(Content, _typeConverterAssemblyName, _typeConverterName);
    }

    internal override BamlTreeNode Copy()
    {
        return new BamlTextNode(Content, _typeConverterAssemblyName, _typeConverterName);
    }
}

internal sealed class BamlRoutedEventNode : BamlTreeNode
{
    private readonly string _assemblyName;
    private readonly string _eventIdName;
    private readonly string _handlerName;
    private readonly string _ownerTypeFullName;

    internal BamlRoutedEventNode(
        string assemblyName,
        string ownerTypeFullName,
        string eventIdName,
        string handlerName
    ) : base(BamlNodeType.RoutedEvent)
    {
        _assemblyName = assemblyName;
        _ownerTypeFullName = ownerTypeFullName;
        _eventIdName = eventIdName;
        _handlerName = handlerName;
    }

    internal override void Serialize(BamlWriter writer)
    {
        writer.WriteRoutedEvent(
            _assemblyName,
            _ownerTypeFullName,
            _eventIdName,
            _handlerName
        );
    }

    internal override BamlTreeNode Copy()
    {
        return new BamlRoutedEventNode(
            _assemblyName,
            _ownerTypeFullName,
            _eventIdName,
            _handlerName
        );
    }
}

internal sealed class BamlEventNode : BamlTreeNode
{
    private readonly string _eventName;
    private readonly string _handlerName;

    internal BamlEventNode(
        string eventName,
        string handlerName
    ) : base(BamlNodeType.Event)
    {
        _eventName = eventName;
        _handlerName = handlerName;
    }

    internal override void Serialize(BamlWriter writer)
    {
        writer.WriteEvent(
            _eventName,
            _handlerName
        );
    }

    internal override BamlTreeNode Copy()
    {
        return new BamlEventNode(_eventName, _handlerName);
    }
}

internal sealed class BamlDefAttributeNode : BamlTreeNode
{
    private readonly string _name;
    private readonly string _value;

    internal BamlDefAttributeNode(string name, string value) : base(BamlNodeType.DefAttribute)
    {
        _name = name;
        _value = value;
    }

    internal override void Serialize(BamlWriter writer)
    {
        writer.WriteDefAttribute(_name, _value);
    }

    internal override BamlTreeNode Copy()
    {
        return new BamlDefAttributeNode(_name, _value);
    }
}

internal sealed class BamlPIMappingNode : BamlTreeNode
{
    private readonly string _assemblyName;
    private readonly string _clrNamespace;

    private readonly string _xmlNamespace;

    internal BamlPIMappingNode(
        string xmlNamespace,
        string clrNamespace,
        string assemblyName
    ) : base(BamlNodeType.PIMapping)
    {
        _xmlNamespace = xmlNamespace;
        _clrNamespace = clrNamespace;
        _assemblyName = assemblyName;
    }

    internal override void Serialize(BamlWriter writer)
    {
        writer.WritePIMapping(
            _xmlNamespace,
            _clrNamespace,
            _assemblyName
        );
    }

    internal override BamlTreeNode Copy()
    {
        return new BamlPIMappingNode(
            _xmlNamespace,
            _clrNamespace,
            _assemblyName
        );
    }
}

internal sealed class BamlStartConstructorNode : BamlTreeNode
{
    internal BamlStartConstructorNode() : base(BamlNodeType.StartConstructor)
    {
    }

    internal override void Serialize(BamlWriter writer)
    {
        writer.WriteStartConstructor();
    }

    internal override BamlTreeNode Copy()
    {
        return new BamlStartConstructorNode();
    }
}

internal sealed class BamlEndConstructorNode : BamlTreeNode
{
    internal BamlEndConstructorNode() : base(BamlNodeType.EndConstructor)
    {
    }

    internal override void Serialize(BamlWriter writer)
    {
        writer.WriteEndConstructor();
    }

    internal override BamlTreeNode Copy()
    {
        return new BamlEndConstructorNode();
    }
}

internal sealed class BamlContentPropertyNode : BamlTreeNode
{
    private readonly string _assemblyName;
    private readonly string _propertyName;
    private readonly string _typeFullName;

    internal BamlContentPropertyNode(
        string assemblyName,
        string typeFullName,
        string propertyName
    ) : base(BamlNodeType.ContentProperty)
    {
        _assemblyName = assemblyName;
        _typeFullName = typeFullName;
        _propertyName = propertyName;
    }

    internal override void Serialize(BamlWriter writer)
    {
        writer.WriteContentProperty(
            _assemblyName,
            _typeFullName,
            _propertyName
        );
    }

    internal override BamlTreeNode Copy()
    {
        return new BamlContentPropertyNode(
            _assemblyName,
            _typeFullName,
            _propertyName
        );
    }
}

internal sealed class BamlPresentationOptionsAttributeNode : BamlTreeNode
{
    private readonly string _name;
    private readonly string _value;

    internal BamlPresentationOptionsAttributeNode(string name, string value)
        : base(BamlNodeType.PresentationOptionsAttribute)
    {
        _name = name;
        _value = value;
    }

    internal override void Serialize(BamlWriter writer)
    {
        writer.WritePresentationOptionsAttribute(_name, _value);
    }

    internal override BamlTreeNode Copy()
    {
        return new BamlPresentationOptionsAttributeNode(_name, _value);
    }
}