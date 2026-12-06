// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Text;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Markup.Localizer;

namespace MS.Internal.Globalization;

internal sealed class LocalizableResourceBuilder
{
    private readonly LocalizabilityAttribute LocalizabilityIgnore = new(LocalizationCategory.Ignore);

    private readonly InternalBamlLocalizabilityResolver _resolver;

    internal LocalizableResourceBuilder(InternalBamlLocalizabilityResolver resolver)
    {
        _resolver = resolver;
    }

    internal BamlLocalizableResource BuildFromNode(BamlLocalizableResourceKey key, BamlTreeNode node)
    {
        if (node.Formatted)
            // the content of the node has been formatted to be part of
            // parents' content, so no need to create a seperate entry for the
            // element
            return null;

        BamlLocalizableResource resource = null;
        LocalizabilityAttribute localizability = null;
        string formattingTag;

        //
        // variable controling what comments gets applied
        //
        BamlStartElementNode commentNode = null; // node containing comment
        string commentTargetName = null; // the target of the comment, e.g. $Content, FontSize, etc.

        //
        // step 1: Get the localizability attribute from the source files
        //
        switch (node.NodeType)
        {
            case BamlNodeType.StartElement:
            {
                // For element
                commentNode = (BamlStartElementNode)node;
                GetLocalizabilityForElementNode(commentNode, out localizability, out formattingTag);
                commentTargetName = BamlConst.ContentSuffix;
                break;
            }
            case BamlNodeType.LiteralContent:
            {
                // For literal content, get the attribute from parent element
                GetLocalizabilityForElementNode((BamlStartElementNode)node.Parent, out localizability,
                    out formattingTag);

                commentNode = (BamlStartElementNode)node.Parent;
                commentTargetName = BamlConst.ContentSuffix;
                break;
            }

            case BamlNodeType.Property:
            {
                var propertyNode = (BamlStartComplexPropertyNode)node;
                if (LocComments.IsLocCommentsProperty(propertyNode.OwnerTypeFullName, propertyNode.PropertyName)
                    || LocComments.IsLocLocalizabilityProperty(propertyNode.OwnerTypeFullName,
                        propertyNode.PropertyName)
                   )
                    // skip Localization.Comments and Localization.Attributes properties. They aren't localizable
                    return null;

                // For property
                GetLocalizabilityForPropertyNode(propertyNode, out localizability);

                commentTargetName = propertyNode.PropertyName;
                commentNode = (BamlStartElementNode)node.Parent;
                break;
            }
            default:
            {
                Invariant.Assert(false); // no localizable resource for such node
                break;
            }
        }

        //
        // Step 2: Find out the inheritance value
        //

        // The node participates in localizability inheritance
        // let's fill things in
        localizability = CombineAndPropagateInheritanceValues(
            node as ILocalizabilityInheritable,
            localizability
        );

        //
        // Step 3: We finalized the localizability values. We now apply.
        //

        if (localizability.Category != LocalizationCategory.NeverLocalize
            && localizability.Category != LocalizationCategory.Ignore
            && TryGetContent(key, node, out var content))
            // we only create one if it is localizable
            resource = new BamlLocalizableResource
            {
                Readable = localizability.Readability == Readability.Readable,
                Modifiable = localizability.Modifiability == Modifiability.Modifiable,
                Category = localizability.Category,
                // continue to fill in content.
                Content = content,
                Comments = _resolver.GetStringComment(commentNode, commentTargetName)
            };

        // return the resource
        return resource;
    }

    internal bool TryGetContent(BamlLocalizableResourceKey key, BamlTreeNode currentNode, out string content)
    {
        content = string.Empty;

        switch (currentNode.NodeType)
        {
            case BamlNodeType.Property:
            {
                var isValidContent = true;
                var propertyNode = (BamlPropertyNode)currentNode;
                content = BamlResourceContentUtil.EscapeString(propertyNode.Value);

                //
                // Markup extensions are not localizable values, e.g. {x:Type SolidColorBrush}.
                // So if the string can be parsed as Markup extensions, we will exclude it unless
                // the user sets localization comments explicitly to localize this value.
                //
                var tempContent = content;
                if (MarkupExtensionParser.GetMarkupExtensionTypeAndArgs(ref tempContent, out var typeName,
                        out var args))
                {
                    // See if this value has been marked as localizable explicitly in comments
                    var localizability = _resolver.GetLocalizabilityComment(
                        propertyNode.Parent as BamlStartElementNode,
                        propertyNode.PropertyName
                    );

                    isValidContent = localizability != null && localizability.Readability == Readability.Readable;
                }

                return isValidContent;
            }
            case BamlNodeType.LiteralContent:
            {
                content = BamlResourceContentUtil.EscapeString(
                    ((BamlLiteralContentNode)currentNode).Content
                );
                return true; // succeed
            }
            case BamlNodeType.StartElement:
            {
                var elementNode = (BamlStartElementNode)currentNode;
                if (elementNode.Content == null)
                {
                    StringBuilder contentBuilder = new();
                    foreach (var child in elementNode.Children)
                        // we only format element and text inline
                        // other nodes like property node we don't put them into the content of the element
                        switch (child.NodeType)
                        {
                            case BamlNodeType.StartElement:
                            {
                                if (TryFormatElementContent(key, (BamlStartElementNode)child, out var childContent))
                                    contentBuilder.Append(childContent);
                                else
                                    return false; // failed to get content for children element

                                break;
                            }
                            case BamlNodeType.Text:
                            {
                                contentBuilder.Append(BamlResourceContentUtil.EscapeString(
                                    ((BamlTextNode)child).Content)
                                );
                                break;
                            }
                        }

                    elementNode.Content = contentBuilder.ToString();
                }

                content = elementNode.Content;
                return true;
            }
            default:
                return true;
        }
    }

    private bool TryFormatElementContent(
        BamlLocalizableResourceKey key,
        BamlStartElementNode node,
        out string content
    )
    {
        content = string.Empty;

        GetLocalizabilityForElementNode(node, out var attribute, out var formattingTag);
        attribute = CombineAndPropagateInheritanceValues(node, attribute);

        if (formattingTag != null
            && attribute.Category != LocalizationCategory.NeverLocalize
            && attribute.Category != LocalizationCategory.Ignore
            && attribute.Modifiability == Modifiability.Modifiable
            && attribute.Readability == Readability.Readable
           )
        {
            // this node should be formatted inline
            StringBuilder contentBuilder = new();

            // write opening tag
            if (node.Uid != null)
                contentBuilder.Append(
                    TypeConverterHelper.InvariantEnglishUS,
                    $"<{formattingTag} {XamlReaderHelper.DefinitionUid}=\"{BamlResourceContentUtil.EscapeString(node.Uid)}\">"
                );
            else
                contentBuilder.Append(TypeConverterHelper.InvariantEnglishUS, $"<{formattingTag}>");

            // recurisively call down to format the content
            var succeed = TryGetContent(key, node, out var childContent);

            if (succeed)
            {
                contentBuilder.Append(childContent);

                // write closing tag
                contentBuilder.Append(TypeConverterHelper.InvariantEnglishUS, $"</{formattingTag}>");

                // remeber that we format this element so that we don't format the value again.
                // e.g. <Text x:Uid="t"> <Bold x:Uid="b"> ... </Bold> </Text>
                // if <Bold> is already inlined in Text element's contennt, we don't need to
                // have a seperate entry for <Bold> anymore
                node.Formatted = true;
                content = contentBuilder.ToString();
            }

            return succeed;
        }
        else
        {
            // this node should be represented by place holder.
            var succeed = true;

            if (node.Uid != null)
            {
                content = string.Create(
                    TypeConverterHelper.InvariantEnglishUS,
                    $"{BamlConst.ChildStart}{BamlResourceContentUtil.EscapeString(node.Uid)}{BamlConst.ChildEnd}");
            }
            else
            {
                // we want to enforce the rule that all children element
                // must have UID defined.
                _resolver.RaiseErrorNotifyEvent(
                    new BamlLocalizerErrorNotifyEventArgs(
                        key,
                        BamlLocalizerError.UidMissingOnChildElement
                    )
                );
                succeed = false; // failed
            }

            return succeed;
        }
    }


    private void GetLocalizabilityForElementNode(
        BamlStartElementNode node,
        out LocalizabilityAttribute localizability,
        out string formattingTag
    )
    {
        localizability = null;
        formattingTag = null;

        // get the names we need
        var assemblyName = node.AssemblyName;
        var className = node.TypeFullName;

        // query the resolver
        var result = _resolver.GetElementLocalizability(
            assemblyName,
            className
        );

        LocalizabilityGroup comment = null;
        comment = _resolver.GetLocalizabilityComment(node, BamlConst.ContentSuffix);

        if (comment != null)
            localizability = comment.Override(result.Attribute);
        else
            localizability = result.Attribute;

        formattingTag = result.FormattingTag;
    }


    private void GetLocalizabilityForPropertyNode(
        BamlStartComplexPropertyNode node,
        out LocalizabilityAttribute localizability
    )
    {
        localizability = null;

        var assemblyName = node.AssemblyName;
        var className = node.OwnerTypeFullName;
        var propertyLocalName = node.PropertyName;

        if (className == null || className.Length == 0)
        {
            // class name can be empty or null. For example, <Set PropertyPath="...">
            // We will use the parent node's value.
            GetLocalizabilityForElementNode((BamlStartElementNode)node.Parent, out localizability,
                out var formattingTag);
            return;
        }

        var comment = _resolver.GetLocalizabilityComment(
            (BamlStartElementNode)node.Parent,
            node.PropertyName
        );

        localizability = _resolver.GetPropertyLocalizability(
            assemblyName,
            className,
            propertyLocalName
        );

        if (comment != null) localizability = comment.Override(localizability);
    }

    private LocalizabilityAttribute CombineAndPropagateInheritanceValues(
        ILocalizabilityInheritable node,
        LocalizabilityAttribute localizabilityFromSource
    )
    {
        if (node == null) return localizabilityFromSource;

        // If this node's inheritable localizability has been constructed, we can skip it
        // This can happen when recursively format the content
        if (node.InheritableAttribute != null)
            return !node.IsIgnored ? node.InheritableAttribute : LocalizabilityIgnore;

        // To test wether the current node needs to inherit values from parents.
        // It inherits values if:
        // o This node is set to Ignore, in which case it propagates parent values.
        // o Some of its attributes set to Inherit.
        if (localizabilityFromSource.Category != LocalizationCategory.Ignore
            && localizabilityFromSource.Category != LocalizationCategory.Inherit
            && localizabilityFromSource.Readability != Readability.Inherit
            && localizabilityFromSource.Modifiability != Modifiability.Inherit)
        {
            // just return the same one because no value is inherited
            node.InheritableAttribute = localizabilityFromSource;
            return node.InheritableAttribute;
        }

        // find the ancestor to inherit values now.
        var ancestor = node.LocalizabilityAncestor;

        // find out the attribute that is inheritable from above
        var inheritableAttribute = ancestor.InheritableAttribute;

        if (inheritableAttribute == null)
        {
            // if ancestor's inheritable value isn't resolved yet, we recursively
            // resolve it here.
            if (ancestor is BamlStartElementNode elementNode)
            {
                GetLocalizabilityForElementNode(elementNode, out inheritableAttribute, out var formattingTag);
            }
            else
            {
                var propertyNode = ancestor as BamlStartComplexPropertyNode;
                GetLocalizabilityForPropertyNode(propertyNode, out inheritableAttribute);
            }

            CombineAndPropagateInheritanceValues(ancestor, inheritableAttribute);

            inheritableAttribute = ancestor.InheritableAttribute;
            Debug.Assert(inheritableAttribute != null);
        }

        // if this item is set to ignore
        if (localizabilityFromSource.Category == LocalizationCategory.Ignore)
        {
            // It propagates ancestor's inheritable localizability, but it will use
            // its own value declared in source.
            // We also mark this node as being "Ignored" in the inheritance tree to signal that
            // this node is not using the inheritance value.
            node.InheritableAttribute = inheritableAttribute;
            node.IsIgnored = true;
            return LocalizabilityIgnore;
        }

        // the item is not set to ignore, so we process the inheritable values
        var treeNode = (BamlTreeNode)node;
        switch (treeNode.NodeType)
        {
            case BamlNodeType.StartElement:
            case BamlNodeType.LiteralContent:
            {
                // if everything set to inherit, we just return the inheritable localizability
                if (localizabilityFromSource.Category == LocalizationCategory.Inherit
                    && localizabilityFromSource.Readability == Readability.Inherit
                    && localizabilityFromSource.Modifiability == Modifiability.Inherit)
                    // just propagate the ancestor's localizability.
                    node.InheritableAttribute = inheritableAttribute;
                else
                    // set new inherited values
                    node.InheritableAttribute = CreateInheritedLocalizability(
                        localizabilityFromSource,
                        inheritableAttribute
                    );
                break;
            }
            case BamlNodeType.Property:
            case BamlNodeType.StartComplexProperty:
            {
                var parent = (ILocalizabilityInheritable)treeNode.Parent;

                // Find the mininum localizability of the containing class and
                // parent property. Parent property means the proeprty from parent node that
                // has the same name.
                var inheritedAttribute = CombineMinimumLocalizability(
                    inheritableAttribute,
                    parent.InheritableAttribute
                );

                node.InheritableAttribute = CreateInheritedLocalizability(
                    localizabilityFromSource,
                    inheritedAttribute
                );

                if (parent.IsIgnored && localizabilityFromSource.Category == LocalizationCategory.Inherit)
                {
                    // If the parent node is Ignore and this property is set to inherit, then
                    // this property node is to be ignore as well. We set the the "Ignore" flag so that
                    // the node will always be ignored without looking at the source localizability again.
                    node.IsIgnored = true;
                    return LocalizabilityIgnore;
                }

                break;
            }
            default:
            {
                Debug.Fail(
                    "Can't process localizability attribute on nodes other than Element, Property and LiteralContent.");
                break;
            }
        }

        return node.InheritableAttribute;
    }

    private LocalizabilityAttribute CreateInheritedLocalizability(
        LocalizabilityAttribute source,
        LocalizabilityAttribute inheritable
    )
    {
        var category =
            source.Category == LocalizationCategory.Inherit ? inheritable.Category : source.Category;

        var readability =
            source.Readability == Readability.Inherit ? inheritable.Readability : source.Readability;

        var modifiability =
            source.Modifiability == Modifiability.Inherit ? inheritable.Modifiability : source.Modifiability;

        LocalizabilityAttribute attribute = new(category)
        {
            Readability = readability,
            Modifiability = modifiability
        };
        return attribute;
    }


    private LocalizabilityAttribute CombineMinimumLocalizability(
        LocalizabilityAttribute first,
        LocalizabilityAttribute second
    )
    {
        if (first == null || second == null) return first ?? second;

        // min of two readability enum. The less the more restrictive.
        var readability = (Readability)Math.Min(
            (int)first.Readability,
            (int)second.Readability
        );

        // min of two Modifiability enum. The less the more restrictive.
        var modifiability = (Modifiability)Math.Min(
            (int)first.Modifiability,
            (int)second.Modifiability
        );

        // for category, NeverLocalize < Ignore < { all others } < None
        // If both categories belong to { all others }, first.Category wins
        var category = LocalizationCategory.None;

        if (first.Category == LocalizationCategory.NeverLocalize
            || second.Category == LocalizationCategory.NeverLocalize)
            category = LocalizationCategory.NeverLocalize;
        else if (first.Category == LocalizationCategory.Ignore
                 || second.Category == LocalizationCategory.Ignore)
            category = LocalizationCategory.Ignore;
        else
            category = first.Category != LocalizationCategory.None ? first.Category : second.Category;

        LocalizabilityAttribute result = new(category)
        {
            Readability = readability,
            Modifiability = modifiability
        };

        return result;
    }
}