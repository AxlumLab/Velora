// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Class that implements BamlTreeMap.

using System.Collections;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Markup.Localizer;
using System.Xml;
using MS.Utility;

namespace MS.Internal.Globalization;

internal sealed class BamlTreeMap
{
    private readonly LocalizableResourceBuilder _localizableResourceBuilder;
    private readonly BamlTree _tree;

    private Dictionary<BamlLocalizableResourceKey, int> _keyToBamlNodeIndexMap;
    private BamlLocalizationDictionary _localizableResources;
    private Dictionary<string, int> _uidToBamlNodeIndexMap;

    internal BamlTreeMap(
        BamlLocalizer localizer,
        BamlTree tree,
        BamlLocalizabilityResolver resolver,
        TextReader comments
    )
    {
        Debug.Assert(tree != null, "Baml Tree is empty");
        Debug.Assert(localizer != null, "BamlLocalizer is null");

        _tree = tree;

        // creates an internal resolver which willd delegate calls to client's resolver intelligently.
        Resolver = new InternalBamlLocalizabilityResolver(localizer, resolver, comments);

        // create a LocalizableResourceBuilder to build localizable resources
        _localizableResourceBuilder = new LocalizableResourceBuilder(Resolver);
    }

    internal BamlLocalizationDictionary LocalizationDictionary
    {
        get
        {
            EnsureMap();
            return _localizableResources;
        }
    }

    internal InternalBamlLocalizabilityResolver Resolver { get; }

    internal BamlTreeNode MapKeyToBamlTreeNode(BamlLocalizableResourceKey key, BamlTree tree)
    {
        if (_keyToBamlNodeIndexMap.TryGetValue(key, out var bamlNodeIndex))
            return tree[bamlNodeIndex];

        return null;
    }

    internal BamlStartElementNode MapUidToBamlTreeElementNode(string uid, BamlTree tree)
    {
        if (_uidToBamlNodeIndexMap.TryGetValue(uid, out var bamlNodeIndex))
            return tree[bamlNodeIndex] as BamlStartElementNode;

        return null;
    }

    // construct the maps for enumeration
    internal void EnsureMap()
    {
        if (_localizableResources != null)
            return; // map is already created.

        // create the table based on the treesize passed in
        // the hashtable is for look-up during update
        Resolver.InitLocalizabilityCache();
        _keyToBamlNodeIndexMap = new Dictionary<BamlLocalizableResourceKey, int>(_tree.Size);
        _uidToBamlNodeIndexMap = new Dictionary<string, int>(_tree.Size / 2);
        _localizableResources = new BamlLocalizationDictionary();

        for (var i = 0; i < _tree.Size; i++)
        {
            var currentNode = _tree[i];

            // a node may be marked as unidentifiable if it or its parent has a duplicate uid.
            if (currentNode.Unidentifiable)
                continue; // skip unidentifiable nodes

            if (currentNode.NodeType == BamlNodeType.StartElement)
            {
                // remember classes encountered in this baml
                var elementNode = (BamlStartElementNode)currentNode;
                Resolver.AddClassAndAssembly(elementNode.TypeFullName, elementNode.AssemblyName);
            }

            // find the Uid of the current node
            var key = GetKey(currentNode);

            if (key != null)
            {
                if (currentNode.NodeType == BamlNodeType.StartElement)
                    // store uid mapping to the corresponding element node
                    if (!_uidToBamlNodeIndexMap.TryAdd(key.Uid, i))
                    {
                        Resolver.RaiseErrorNotifyEvent(
                            new BamlLocalizerErrorNotifyEventArgs(
                                key,
                                BamlLocalizerError.DuplicateUid
                            )
                        );

                        // Mark this element and its properties unidentifiable.
                        currentNode.Unidentifiable = true;
                        if (currentNode.Children != null)
                            foreach (var child in currentNode.Children)
                                if (child.NodeType != BamlNodeType.StartElement)
                                    child.Unidentifiable = true;

                        continue; // skip the duplicate node
                    }

                _keyToBamlNodeIndexMap.Add(key, i);

                if (_localizableResources.RootElementKey == null
                    && currentNode.NodeType == BamlNodeType.StartElement
                    && currentNode.Parent != null
                    && currentNode.Parent.NodeType == BamlNodeType.StartDocument)
                    // remember the key to the root element so that
                    // users can further add modifications to the root that would have a global impact.
                    // such as FlowDirection or CultureInfo
                    _localizableResources.SetRootElementKey(key);

                // create the resource and add to the dictionary
                var resource = _localizableResourceBuilder.BuildFromNode(key, currentNode);

                if (resource != null) _localizableResources.Add(key, resource);
            }
        }

        Resolver.ReleaseLocalizabilityCache();
    }


    internal static BamlLocalizableResourceKey GetKey(BamlTreeNode node)
    {
        BamlLocalizableResourceKey key = null;

        switch (node.NodeType)
        {
            case BamlNodeType.StartElement:
            {
                var elementNode = (BamlStartElementNode)node;
                if (elementNode.Uid != null)
                    key = new BamlLocalizableResourceKey(
                        elementNode.Uid,
                        elementNode.TypeFullName,
                        BamlConst.ContentSuffix,
                        elementNode.AssemblyName
                    );
                break;
            }
            case BamlNodeType.Property:
            {
                var propertyNode = (BamlPropertyNode)node;
                var parent = (BamlStartElementNode)propertyNode.Parent;

                if (parent.Uid != null)
                {
                    string uid;
                    if (propertyNode.Index <= 0)
                        uid = parent.Uid;
                    else
                        // This node is auto-numbered. This has to do with the fact that
                        // the compiler may compile duplicated properties into Baml under the same element.
                        uid = string.Create(
                            TypeConverterHelper.InvariantEnglishUS,
                            $"{parent.Uid}.{propertyNode.PropertyName}_{propertyNode.Index}");

                    key = new BamlLocalizableResourceKey(
                        uid,
                        propertyNode.OwnerTypeFullName,
                        propertyNode.PropertyName,
                        propertyNode.AssemblyName
                    );
                }

                break;
            }
            case BamlNodeType.LiteralContent:
            {
                var literalNode = (BamlLiteralContentNode)node;
                var parent = (BamlStartElementNode)node.Parent;

                if (parent.Uid != null)
                    key = new BamlLocalizableResourceKey(
                        parent.Uid,
                        parent.TypeFullName,
                        BamlConst.LiteralContentSuffix,
                        parent.AssemblyName
                    );
                break;
            }
        }

        return key;
    }
}

internal class InternalBamlLocalizabilityResolver : BamlLocalizabilityResolver
{
    private readonly TextReader _commentingText;
    private readonly BamlLocalizabilityResolver _externalResolver;

    private readonly BamlLocalizer _localizer;

    // a list of assemblies encounter in the baml
    private FrugalObjectList<string> _assemblyNames;

    // cached localizablity values
    private Dictionary<string, ElementLocalizability> _classAttributeTable;

    // class name mapped to assembly index in the Frugal list
    private Hashtable _classNameToAssemblyIndex;

    //
    // cached localization comments
    // Normally, we only need to use comments of a single element at one time.
    // In case of formatting inline tags we might be grabing comments of a few more elements.
    // A small cached would be enough
    //
    private ElementComments[] _comments;

    // Localization comment document
    private XmlDocument _commentsDocument;
    private int _commentsIndex;
    private Dictionary<string, LocalizabilityAttribute> _propertyAttributeTable;

    internal InternalBamlLocalizabilityResolver(
        BamlLocalizer localizer,
        BamlLocalizabilityResolver externalResolver,
        TextReader comments
    )
    {
        _localizer = localizer;
        _externalResolver = externalResolver;
        _commentingText = comments;
    }

    private LocalizabilityAttribute DefaultAttribute
    {
        get
        {
            // if the value has no localizability attribute set, we default to all inherit.
            LocalizabilityAttribute attribute = new(LocalizationCategory.Inherit)
            {
                Modifiability = Modifiability.Inherit,
                Readability = Readability.Inherit
            };
            return attribute;
        }
    }


    internal void AddClassAndAssembly(string className, string assemblyName)
    {
        if (assemblyName == null || _classNameToAssemblyIndex.Contains(className))
            return;

        var index = _assemblyNames.IndexOf(assemblyName);

        if (index < 0)
        {
            // add the new assembly
            _assemblyNames.Add(assemblyName);
            index = _assemblyNames.Count - 1;
        }

        _classNameToAssemblyIndex.Add(className, index);
    }

    internal void InitLocalizabilityCache()
    {
        _assemblyNames = new FrugalObjectList<string>();
        _classNameToAssemblyIndex = new Hashtable(8);

        _classAttributeTable = new Dictionary<string, ElementLocalizability>(8);
        _propertyAttributeTable = new Dictionary<string, LocalizabilityAttribute>(8);

        // 8 cached values for comments. Slots are reused in round-robin fashion
        _comments = new ElementComments[8];
        _commentsIndex = 0;

        XmlDocument doc = null;
        if (_commentingText != null)
        {
            doc = new XmlDocument();

            try
            {
                doc.Load(_commentingText);
            }
            catch (XmlException)
            {
                RaiseErrorNotifyEvent(
                    new BamlLocalizerErrorNotifyEventArgs(
                        new BamlLocalizableResourceKey(string.Empty, string.Empty, string.Empty),
                        BamlLocalizerError.InvalidCommentingXml
                    )
                );

                doc = null;
            }
        }

        _commentsDocument = doc;
    }

    internal void ReleaseLocalizabilityCache()
    {
        // release cached that is not needed for baml genearation
        _propertyAttributeTable = null;
        _comments = null;
        _commentsIndex = 0;
        _commentsDocument = null;
    }

    // Grab the comments on a BamlTreeNode for the value.
    internal LocalizabilityGroup GetLocalizabilityComment(
        BamlStartElementNode node,
        string localName
    )
    {
        // get all the comments declares on this node
        var comment = LookupCommentForElement(node);

        for (var i = 0; i < comment.LocalizationAttributes.Length; i++)
            if (comment.LocalizationAttributes[i].PropertyName == localName)
                return (LocalizabilityGroup)comment.LocalizationAttributes[i].Value;

        return null;
    }

    internal string GetStringComment(
        BamlStartElementNode node,
        string localName
    )
    {
        // get all the comments declares on this node
        var comment = LookupCommentForElement(node);
        for (var i = 0; i < comment.LocalizationComments.Length; i++)
            if (comment.LocalizationComments[i].PropertyName == localName)
                return (string)comment.LocalizationComments[i].Value;

        return null;
    }

    internal void RaiseErrorNotifyEvent(BamlLocalizerErrorNotifyEventArgs e)
    {
        _localizer.RaiseErrorNotifyEvent(e);
    }

    public override ElementLocalizability GetElementLocalizability(string assembly, string className)
    {
        if (_externalResolver == null
            || assembly == null || assembly.Length == 0
            || className == null || className.Length == 0)
            // return the default value
            return new ElementLocalizability(
                null,
                DefaultAttribute
            );


        if (_classAttributeTable.ContainsKey(className))
            // return cached value
            return _classAttributeTable[className];

        var loc = _externalResolver.GetElementLocalizability(assembly, className);
        if (loc == null || loc.Attribute == null)
            loc = new ElementLocalizability(
                null,
                DefaultAttribute
            );
        _classAttributeTable[className] = loc;
        return loc;
    }

    public override LocalizabilityAttribute GetPropertyLocalizability(string assembly, string className,
        string property)
    {
        if (_externalResolver == null
            || assembly == null || assembly.Length == 0
            || className == null || className.Length == 0
            || property == null || property.Length == 0)
            return DefaultAttribute;

        var fullName = $"{className}:{property}";
        if (_propertyAttributeTable.ContainsKey(fullName))
            // return cached value
            return _propertyAttributeTable[fullName];

        var loc = _externalResolver.GetPropertyLocalizability(assembly, className, property);
        loc ??= DefaultAttribute;

        _propertyAttributeTable[fullName] = loc;
        return loc;
    }

    public override string ResolveFormattingTagToClass(string formattingTag)
    {
        // go through the cache to find the mapping
        foreach (var pair in _classAttributeTable)
            if (pair.Value.FormattingTag == formattingTag)
                return pair.Key;

        string className = null;
        if (_externalResolver != null)
        {
            // it is a formatting tag not resolved before. need to ask for client's help
            className = _externalResolver.ResolveFormattingTagToClass(formattingTag);
            if (!string.IsNullOrEmpty(className))
            {
                // cache the result
                if (_classAttributeTable.ContainsKey(className))
                    _classAttributeTable[className].FormattingTag = formattingTag;
                else
                    _classAttributeTable[className] = new ElementLocalizability(formattingTag, null);
            }
        }

        return className;
    }

    public override string ResolveAssemblyFromClass(string className)
    {
        if (className == null || className.Length == 0) return string.Empty;

        // go through class encountered in this baml first
        // if we saw this class before, we return the corresponding assembly
        if (_classNameToAssemblyIndex.Contains(className))
            return _assemblyNames[(int)_classNameToAssemblyIndex[className]];

        string assemblyName = null;
        if (_externalResolver != null)
        {
            // it is a class not resolved before. need to ask for client's help
            assemblyName = _externalResolver.ResolveAssemblyFromClass(className);
            AddClassAndAssembly(className, assemblyName);
        }

        return assemblyName;
    }

    private ElementComments LookupCommentForElement(BamlStartElementNode node)
    {
        Debug.Assert(node.NodeType == BamlNodeType.StartElement);

        if (node.Uid == null) return new ElementComments(); // return empty comments for null Uid

        for (var i = 0; i < _comments.Length; i++)
            if (_comments[i] != null && _comments[i].ElementId == node.Uid)
                return _comments[i];

        ElementComments comment = new()
        {
            ElementId = node.Uid
        };

        if (_commentsDocument != null)
        {
            // select the xmlNode containing the comments
            var element = FindElementByID(_commentsDocument, node.Uid);

            if (element != null)
            {
                // parse the comments
                var locAttribute = element.GetAttribute(LocComments.LocLocalizabilityAttribute);
                SetLocalizationAttributes(node, comment, locAttribute);

                locAttribute = element.GetAttribute(LocComments.LocCommentsAttribute);
                SetLocalizationComments(node, comment, locAttribute);
            }
        }

        if (node.Children != null)
            //
            // The baml itself might contain comments too
            // Grab the missing comments from Baml if there is any.
            //
            for (var i = 0;
                 i < node.Children.Count && (comment.LocalizationComments.Length == 0 ||
                                             comment.LocalizationAttributes.Length == 0);
                 i++)
            {
                var child = node.Children[i];
                if (child.NodeType == BamlNodeType.Property)
                {
                    var propertyNode = (BamlPropertyNode)child;

                    if (LocComments.IsLocCommentsProperty(propertyNode.OwnerTypeFullName, propertyNode.PropertyName)
                        && comment.LocalizationComments.Length == 0)
                        // grab comments from Baml
                        SetLocalizationComments(node, comment, propertyNode.Value);
                    else if (LocComments.IsLocLocalizabilityProperty(propertyNode.OwnerTypeFullName,
                                 propertyNode.PropertyName)
                             && comment.LocalizationAttributes.Length == 0)
                        // grab comments from Baml
                        SetLocalizationAttributes(node, comment, propertyNode.Value);
                }
            }

        // cached it
        _comments[_commentsIndex] = comment;
        _commentsIndex = (_commentsIndex + 1) % _comments.Length;

        return comment;
    }

    private static XmlElement FindElementByID(XmlDocument doc, string uid)
    {
        // Have considered using XPATH. However, XPATH doesn't have a way to escape single quote within
        // single quotes, here we iterate through the document by ourselves
        if (doc != null && doc.DocumentElement != null)
            foreach (XmlNode node in doc.DocumentElement.ChildNodes)
                if (node.NodeType == XmlNodeType.Element)
                {
                    var element = (XmlElement)node;
                    if (element.Name == LocComments.LocCommentsElement
                        && element.GetAttribute(LocComments.LocCommentIDAttribute) == uid)
                        return element;
                }

        return null;
    }

    private void SetLocalizationAttributes(
        BamlStartElementNode node,
        ElementComments comments,
        string attributes
    )
    {
        if (!string.IsNullOrEmpty(attributes))
            try
            {
                comments.LocalizationAttributes = LocComments.ParsePropertyLocalizabilityAttributes(attributes);
            }
            catch (FormatException)
            {
                RaiseErrorNotifyEvent(
                    new BamlLocalizerErrorNotifyEventArgs(
                        BamlTreeMap.GetKey(node),
                        BamlLocalizerError.InvalidLocalizationAttributes
                    )
                );
            }
    }

    private void SetLocalizationComments(
        BamlStartElementNode node,
        ElementComments comments,
        string stringComment
    )
    {
        if (!string.IsNullOrEmpty(stringComment))
            try
            {
                comments.LocalizationComments = LocComments.ParsePropertyComments(stringComment);
            }
            catch (FormatException)
            {
                RaiseErrorNotifyEvent(
                    new BamlLocalizerErrorNotifyEventArgs(
                        BamlTreeMap.GetKey(node),
                        BamlLocalizerError.InvalidLocalizationComments
                    )
                );
            }
    }

    private class ElementComments
    {
        internal string ElementId; // element's uid
        internal PropertyComment[] LocalizationAttributes; // Localization.Attributes
        internal PropertyComment[] LocalizationComments; // Localization.Comments

        internal ElementComments()
        {
            ElementId = null;
            LocalizationAttributes = [];
            LocalizationComments = [];
        }
    }
}