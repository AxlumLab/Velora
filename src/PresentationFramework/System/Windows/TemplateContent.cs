// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Baml2006;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Diagnostics;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;
using MS.Internal.Xaml.Context;
using MS.Utility;
using XamlNodeType = System.Xaml.XamlNodeType;
using XamlParseException = System.Windows.Markup.XamlParseException;
using XamlReader = System.Xaml.XamlReader;
using XamlWriter = System.Xaml.XamlWriter;

namespace System.Windows;

//TemplateContent is meant to hold any data that is needed during TemplateLoad and TemplateApply.
// _templateLoadData holds all other data.
[XamlDeferLoad(typeof(TemplateContentLoader), typeof(FrameworkElement))]
public class TemplateContent
{
    private static readonly SharedDp _sharedDpInstance = new(null, null, null);

    //_xamlNodeList is the postProcessed list, not the original template nodes.  TemplateContentConverter
    // and TemplateContent do that processing.
    internal XamlNodeList _xamlNodeList;

    internal TemplateContent(XamlReader xamlReader, IXamlObjectWriterFactory factory,
        IServiceProvider context)
    {
        TemplateLoadData = new TemplateLoadData();
        ObjectWriterFactory = factory;
        SchemaContext = xamlReader.SchemaContext;
        ObjectWriterParentSettings = factory.GetParentSettings();

        var accessLevel = ObjectWriterParentSettings.AccessLevel;
        TemplateLoadData.Reader = xamlReader;

        Initialize(context);
    }

    internal XamlType RootType { get; private set; }

    internal FrameworkTemplate OwnerTemplate { get; set; }
    internal IXamlObjectWriterFactory ObjectWriterFactory { get; }
    internal XamlObjectWriterSettings ObjectWriterParentSettings { get; }

    internal XamlSchemaContext SchemaContext { get; }

    private StackOfFrames Stack
    {
        get => TemplateLoadData.Stack;
        set => TemplateLoadData.Stack = value;
    }

    //This will be nulled out when the FrameworkTemplate is sealed.
    internal TemplateLoadData TemplateLoadData { get; set; }

    private void Initialize(IServiceProvider context)
    {
        var settings = Markup.XamlReader.CreateObjectWriterSettings(ObjectWriterParentSettings);
        settings.AfterBeginInitHandler = delegate(object sender, XamlObjectEventArgs args)
        {
            //In several situations this even will happen with Stack == null.
            //If this event was on the XOW, perhaps we could stop listening in some circumstances?
            if (Stack != null && Stack.Depth > 0) Stack.CurrentFrame.Instance = args.Instance;
        };
        settings.SkipProvideValueOnRoot = true;
        TemplateLoadData.ObjectWriter = ObjectWriterFactory.GetXamlObjectWriter(settings);
        TemplateLoadData.ServiceProviderWrapper = new ServiceProviderWrapper(context, SchemaContext);

        if (context.GetService(typeof(IRootObjectProvider)) is IRootObjectProvider irop)
            TemplateLoadData.RootObject = irop.RootObject;
    }

    // This needs to take the XamlReader passed in and sort it into things that
    // can be shared and can't be shared.  Anything that can't be shared
    // needs to be stored away so that we can instantiate at template load time.
    // Shared values need to be stored into the shared value tables.
    internal void ParseXaml()
    {
        Debug.Assert(TemplateLoadData.Reader != null);
        StackOfFrames stack = new();

        TemplateLoadData.ServiceProviderWrapper.Frames = stack;

        OwnerTemplate.StyleConnector = TemplateLoadData.RootObject as IStyleConnector;
        TemplateLoadData.RootObject = null;

        List<PropertyValue> sharedProperties = new();

        var nameNumber = 1;
        ParseTree(stack, sharedProperties, ref nameNumber);

        // Items panel templates have special rules
        if (OwnerTemplate is ItemsPanelTemplate)
        {
            PropertyValue pv = new()
            {
                ValueType = PropertyValueType.Set,
                ChildName = TemplateLoadData.RootName,
                ValueInternal = true,
                Property = Panel.IsItemsHostProperty
            };

            sharedProperties.Add(pv);
        }

        // Add all the shared properties to the special table
        for (var i = 0; i < sharedProperties.Count; i++)
        {
            var value = sharedProperties[i];

            if (value.ValueInternal is TemplateBindingExtension) // Use ValueInternal to avoid creating deferred resource references
            {
                value.ValueType = PropertyValueType.TemplateBinding;
            }
            else if
                (value.ValueInternal is
                 DynamicResourceExtension) // Use ValueInternal to avoid creating deferred resource references
            {
                var dynamicResource = value.Value as DynamicResourceExtension;

                value.ValueType = PropertyValueType.Resource;
                value.ValueInternal = dynamicResource.ResourceKey;
            }
            else
            {
                StyleHelper.SealIfSealable(value.ValueInternal);
            }

            StyleHelper.UpdateTables(ref value, ref OwnerTemplate.ChildRecordFromChildIndex,
                ref OwnerTemplate.TriggerSourceRecordFromChildIndex,
                ref OwnerTemplate.ResourceDependents, ref OwnerTemplate._dataTriggerRecordFromBinding,
                OwnerTemplate.ChildIndexFromChildName, ref OwnerTemplate._hasInstanceValues);
        }

        //We don't need to use this object writer anymore so let's clear it out.
        TemplateLoadData.ObjectWriter = null;
    }

    internal XamlReader PlayXaml()
    {
        return _xamlNodeList.GetReader();
    }

    //Called by FrameworkTemplate.Seal() to let go of the data used for Template Load.
    internal void ResetTemplateLoadData()
    {
        TemplateLoadData = null;
    }

    //+------------------------------------------------------------------------------------------
    //
    //  UpdateSharedList
    //
    //  Update the last items on the shared DependencyProperty list with the
    //  name of the current element.
    //
    //+------------------------------------------------------------------------------------------
    private void UpdateSharedPropertyNames(string name, List<PropertyValue> sharedProperties, XamlType type)
    {
#if DEBUG
        var lastIndex = OwnerTemplate.LastChildIndex;
#endif

        // Generate an index for this name
        var childIndex = StyleHelper.CreateChildIndexFromChildName(name, OwnerTemplate);

        OwnerTemplate.ChildNames.Add(name);
        OwnerTemplate.ChildTypeFromChildIndex.Add(childIndex, type.UnderlyingType);

#if DEBUG
        Debug.Assert(childIndex == lastIndex);
#endif

        // The tail of the _sharedProperties list has the properties for this element,
        // all with no name.  Fill in the name now.

        for (var i = sharedProperties.Count - 1; i >= 0; i--)
        {
            var sdp = sharedProperties[i];

            if (sdp.ChildName == null)
                sdp.ChildName = name;
            else
                break;

            sharedProperties[i] = sdp;
        }
    }

    private void ParseTree(
        StackOfFrames stack,
        List<PropertyValue> sharedProperties,
        ref int nameNumber)
    {
        ParseNodes(stack, sharedProperties, ref nameNumber);
    }

    private void ParseNodes(
        StackOfFrames stack,
        List<PropertyValue> sharedProperties,
        ref int nameNumber)
    {
        _xamlNodeList = new XamlNodeList(SchemaContext);
        var writer = _xamlNodeList.Writer;
        var reader = TemplateLoadData.Reader;

        // Prepare to provide source info if needed
        IXamlLineInfoConsumer lineInfoConsumer = null;
        IXamlLineInfo lineInfo = null;
        if (XamlSourceInfoHelper.IsXamlSourceInfoEnabled)
        {
            lineInfo = reader as IXamlLineInfo;
            if (lineInfo != null) lineInfoConsumer = writer as IXamlLineInfoConsumer;
        }

        while (reader.Read())
        {
            lineInfoConsumer?.SetLineInfo(lineInfo.LineNumber, lineInfo.LinePosition);

            var reProcessOnApply = ParseNode(reader, stack, sharedProperties, ref nameNumber, out var newValue);
            if (reProcessOnApply)
            {
                if (newValue == DependencyProperty.UnsetValue)
                    writer.WriteNode(reader);
                else
                    writer.WriteValue(newValue);
            }
        }

        writer.Close();
        TemplateLoadData.Reader = null;
    }

    // Returns true if the node should be re-processed on template apply. If the value is
    // shareable, the node doesn't need to be reprocessed, so we return false.
    private bool ParseNode(XamlReader xamlReader,
        StackOfFrames stack,
        List<PropertyValue> sharedProperties,
        ref int nameNumber,
        out object newValue)
    {
        newValue = DependencyProperty.UnsetValue;
        switch (xamlReader.NodeType)
        {
            case XamlNodeType.StartObject:
            {
                // Process the load-time binding of StaticResources.
                // SR usage in RD's will be instance Values coming from the BAML reader.
                // SR in node list form are from inline templates.  (or XML text)
                // V3 also hard codes type EQUALITY against StaticResourceExtension
                if (xamlReader.Type.UnderlyingType == typeof(StaticResourceExtension))
                {
                    // Use the shared XamlObjectWriter but clear the state first
                    var writer = TemplateLoadData.ObjectWriter;
                    writer.Clear();
                    WriteNamespaces(writer, stack.InScopeNamespaces, null);

                    // newValue is an out parameter that will change the value in the processed node stream.
                    newValue = LoadTimeBindUnshareableStaticResource(xamlReader, writer);
                    return true;
                }

                // Check to see if the parent object needs to have the name set
                if (stack.Depth > 0 &&
                    !stack.CurrentFrame.NameSet &&
                    stack.CurrentFrame.Type != null &&
                    !stack.CurrentFrame.IsInNameScope &&
                    !stack.CurrentFrame.IsInStyleOrTemplate)
                {
                    // FEs and FCEs need to be added to the name to index map
                    if (typeof(FrameworkElement).IsAssignableFrom(stack.CurrentFrame.Type.UnderlyingType) ||
                        typeof(FrameworkContentElement).IsAssignableFrom(stack.CurrentFrame.Type.UnderlyingType))
                    {
                        // All FEs and FCEs must have a name.  We assign a default if there was no name provided
                        var name = $"{nameNumber++.ToString(CultureInfo.InvariantCulture)}_T";
                        UpdateSharedPropertyNames(name, sharedProperties, stack.CurrentFrame.Type);
                        stack.CurrentFrame.Name = name;
                    }

                    stack.CurrentFrame.NameSet = true;
                }

                if (RootType == null) RootType = xamlReader.Type;
                stack.Push(xamlReader.Type, null);
            }
                break;
            case XamlNodeType.GetObject:
            {
                // Check to see if the parent object needs to have the name set
                if (stack.Depth > 0 &&
                    !stack.CurrentFrame.NameSet &&
                    stack.CurrentFrame.Type != null &&
                    !stack.CurrentFrame.IsInNameScope &&
                    !stack.CurrentFrame.IsInStyleOrTemplate)
                {
                    // FEs and FCEs need to be added to the name to index map
                    if (typeof(FrameworkElement).IsAssignableFrom(stack.CurrentFrame.Type.UnderlyingType) ||
                        typeof(FrameworkContentElement).IsAssignableFrom(stack.CurrentFrame.Type.UnderlyingType))
                    {
                        // All FEs and FCEs must have a name.  We assign a default if there was no name provided
                        var name = $"{nameNumber++.ToString(CultureInfo.InvariantCulture)}_T";
                        UpdateSharedPropertyNames(name, sharedProperties, stack.CurrentFrame.Type);
                        stack.CurrentFrame.Name = name;
                    }

                    stack.CurrentFrame.NameSet = true;
                }

                var type = stack.CurrentFrame.Property.Type;
                if (RootType == null) RootType = type;
                stack.Push(type, null);
            }
                break;
            case XamlNodeType.EndObject:
                if (!stack.CurrentFrame.IsInStyleOrTemplate)
                {
                    if (!stack.CurrentFrame.NameSet && !stack.CurrentFrame.IsInNameScope)
                    {
                        // FEs and FCEs need to be added to the name to index map
                        if (typeof(FrameworkElement).IsAssignableFrom(stack.CurrentFrame.Type.UnderlyingType) ||
                            typeof(FrameworkContentElement).IsAssignableFrom(stack.CurrentFrame.Type.UnderlyingType))
                        {
                            // All FEs and FCEs must have a name.  We assign a default if there was no name provided
                            var name = $"{nameNumber++.ToString(CultureInfo.InvariantCulture)}_T";
                            UpdateSharedPropertyNames(name, sharedProperties, stack.CurrentFrame.Type);
                            stack.CurrentFrame.Name = name;
                        }

                        stack.CurrentFrame.NameSet = true;
                    }

                    if (TemplateLoadData.RootName == null && stack.Depth == 1)
                        TemplateLoadData.RootName = stack.CurrentFrame.Name;

                    // ContentPresenters have special rules for aliasing Content
                    if (typeof(ContentPresenter).IsAssignableFrom(stack.CurrentFrame.Type.UnderlyingType))
                        AutoAliasContentPresenter(
                            OwnerTemplate.TargetTypeInternal,
                            stack.CurrentFrame.ContentSource,
                            stack.CurrentFrame.Name,
                            ref OwnerTemplate.ChildRecordFromChildIndex,
                            ref OwnerTemplate.TriggerSourceRecordFromChildIndex,
                            ref OwnerTemplate.ResourceDependents,
                            ref OwnerTemplate._dataTriggerRecordFromBinding,
                            ref OwnerTemplate._hasInstanceValues,
                            OwnerTemplate.ChildIndexFromChildName,
                            stack.CurrentFrame.ContentSet,
                            stack.CurrentFrame.ContentSourceSet,
                            stack.CurrentFrame.ContentTemplateSet,
                            stack.CurrentFrame.ContentTemplateSelectorSet,
                            stack.CurrentFrame.ContentStringFormatSet
                        );

                    // GridViewRowPresenters have special rules for aliasing Content
                    if (typeof(GridViewRowPresenter).IsAssignableFrom(stack.CurrentFrame.Type.UnderlyingType))
                        AutoAliasGridViewRowPresenter(
                            OwnerTemplate.TargetTypeInternal,
                            stack.CurrentFrame.ContentSource,
                            stack.CurrentFrame.Name,
                            ref OwnerTemplate.ChildRecordFromChildIndex,
                            ref OwnerTemplate.TriggerSourceRecordFromChildIndex,
                            ref OwnerTemplate.ResourceDependents,
                            ref OwnerTemplate._dataTriggerRecordFromBinding,
                            ref OwnerTemplate._hasInstanceValues,
                            OwnerTemplate.ChildIndexFromChildName,
                            stack.CurrentFrame.ContentSet,
                            stack.CurrentFrame.ColumnsSet
                        );
                }

                stack.PopScope();
                break;

            case XamlNodeType.StartMember:
                stack.CurrentFrame.Property = xamlReader.Member;

                if (!stack.CurrentFrame.IsInStyleOrTemplate)
                {
                    // Need to know if these properties are set for
                    // autoaliasing.
                    if (typeof(GridViewRowPresenter).IsAssignableFrom(stack.CurrentFrame.Type.UnderlyingType))
                    {
                        if (xamlReader.Member.Name == "Content")
                            stack.CurrentFrame.ContentSet = true;
                        else if (xamlReader.Member.Name == "Columns")
                            stack.CurrentFrame.ColumnsSet = true;
                    }
                    else if (typeof(ContentPresenter).IsAssignableFrom(stack.CurrentFrame.Type.UnderlyingType))
                    {
                        if (xamlReader.Member.Name == "Content")
                            stack.CurrentFrame.ContentSet = true;
                        else if (xamlReader.Member.Name == "ContentTemplate")
                            stack.CurrentFrame.ContentTemplateSet = true;
                        else if (xamlReader.Member.Name == "ContentTemplateSelector")
                            stack.CurrentFrame.ContentTemplateSelectorSet = true;
                        else if (xamlReader.Member.Name == "ContentStringFormat")
                            stack.CurrentFrame.ContentStringFormatSet = true;
                        else if (xamlReader.Member.Name == "ContentSource")
                            stack.CurrentFrame.ContentSourceSet = true;
                    }

                    if (!stack.CurrentFrame.IsInNameScope && !xamlReader.Member.IsDirective)
                    {
                        // Try to see if the property is shareable
                        PropertyValue? sharedValue;
                        var iReader = xamlReader as IXamlIndexingReader;
                        Debug.Assert(iReader != null, "Template's Reader is not a Indexing Reader");

                        var sharable = false;
                        var savedIdx = iReader.CurrentIndex;

                        try
                        {
                            sharable = TrySharingProperty(xamlReader,
                                stack.CurrentFrame.Type,
                                stack.CurrentFrame.Name,
                                stack.InScopeNamespaces,
                                out sharedValue);
                        }
                        catch
                        {
                            sharable = false;
                            sharedValue = null;
                        }

                        // Property is NOT shareable.
                        // Back-up and add the unsharable section.
                        if (!sharable)
                        {
                            iReader.CurrentIndex = savedIdx;
                            break;
                        }
                        // Value can be shared.
                        // Add it to the shared properties list

                        Debug.Assert(sharedValue != null);
                        sharedProperties.Add(sharedValue.Value);

                        if (typeof(GridViewRowPresenter).IsAssignableFrom(stack.CurrentFrame.Type.UnderlyingType) ||
                            typeof(ContentPresenter).IsAssignableFrom(stack.CurrentFrame.Type.UnderlyingType))
                            if (sharedValue.Value.Property.Name == "ContentSource")
                            {
                                stack.CurrentFrame.ContentSource =
                                    sharedValue.Value.ValueInternal as string;

                                // Consider throwing the exception
                                // ContentSource can only be a String or null.  If it is anything
                                // else, we should fall back to the default by pretending
                                // the property was never set.
                                if (sharedValue.Value.ValueInternal is not string and
                                    not null)
                                    stack.CurrentFrame.ContentSourceSet = false;
                            }

                        return false;
                    }
                }

                break;

            case XamlNodeType.EndMember:
                stack.CurrentFrame.Property = null;
                break;

            case XamlNodeType.Value:
                if (!stack.CurrentFrame.IsInStyleOrTemplate)
                {
                    if (FrameworkTemplate.IsNameProperty(stack.CurrentFrame.Property, stack.CurrentFrame.Type))
                    {
                        var name = xamlReader.Value as string;

                        stack.CurrentFrame.Name = name;
                        stack.CurrentFrame.NameSet = true;

                        if (TemplateLoadData.RootName == null) TemplateLoadData.RootName = name;

                        if (!stack.CurrentFrame.IsInNameScope)
                            // FEs and FCEs need to be added to the name to index map
                            if (typeof(FrameworkElement).IsAssignableFrom(stack.CurrentFrame.Type.UnderlyingType) ||
                                typeof(FrameworkContentElement).IsAssignableFrom(stack.CurrentFrame.Type
                                    .UnderlyingType))
                            {
                                TemplateLoadData.NamedTypes.Add(name, stack.CurrentFrame.Type);

                                // All FEs and FCEs must have a name.  We assign a default if there was no name provided
                                UpdateSharedPropertyNames(name, sharedProperties, stack.CurrentFrame.Type);
                            }
                    }

                    if (typeof(ContentPresenter).IsAssignableFrom(stack.CurrentFrame.Type.UnderlyingType)
                        && stack.CurrentFrame.Property.Name == "ContentSource")
                        stack.CurrentFrame.ContentSource = xamlReader.Value as string;
                }

                var value = xamlReader.Value;
                // Process the load-time binding of StaticResources.
                // If this is a simple inline template then the StaticResources will be StaticResourcesExtensions
                // [They also might be node-lists, see LoadTimeBindUnshareableStaticResource()]
                // and we do a full search for the location of the value and hold a deferred reference to it.
                // If the template was in a Resource Dictionary, the RD would have already replaced the
                // StaticResource with a StaticResourceHolder and we need to do a "live stack only" walk
                // to look for RD's that might be closer, for better values.
                if (value is StaticResourceExtension staticResource)
                {
                    object obj = null;

                    // Inline Template case:
                    if (staticResource.GetType() == typeof(StaticResourceExtension))
                    {
                        obj = staticResource.TryProvideValueInternal(TemplateLoadData.ServiceProviderWrapper,
                            true /*allowDeferredReference*/, true /*mustReturnDeferredResourceReference*/);
                    }

                    // Template in a Resource Dictionary entry case:
                    else if (staticResource.GetType() == typeof(StaticResourceHolder))
                    {
                        obj = staticResource.FindResourceInDeferredContent(TemplateLoadData.ServiceProviderWrapper,
                            true /*allowDeferredReference*/, false /*mustReturnDeferredResourceReference*/);
                        if (obj == DependencyProperty
                                .UnsetValue) obj = null; // value is only interesting if it improves the previous value.
                    }

                    if (obj != null)
                    {
                        var deferredResourceReference = obj as DeferredResourceReference;

                        // newValue is an out parameter that will change the value in the processed node stream.
                        newValue = new StaticResourceHolder(staticResource.ResourceKey, deferredResourceReference);
                    }
                }

                break;

            case XamlNodeType.NamespaceDeclaration:

                // *** This code assumes that NamespaceDeclarations can only come before [Start|Get]Object. ***
                // This needs to be updated in the future to support it before properties & Values.

                if (!stack.CurrentFrame.IsInStyleOrTemplate)
                    // Check to see if the parent object needs to have the name set
                    if (stack.Depth > 0 && !stack.CurrentFrame.NameSet && stack.CurrentFrame.Type != null &&
                        !stack.CurrentFrame.IsInNameScope)
                    {
                        // FEs and FCEs need to be added to the name to index map
                        if (typeof(FrameworkElement).IsAssignableFrom(stack.CurrentFrame.Type.UnderlyingType) ||
                            typeof(FrameworkContentElement).IsAssignableFrom(stack.CurrentFrame.Type.UnderlyingType))
                        {
                            // All FEs and FCEs must have a name.  We assign a default if there was no name provided
                            var name = $"{nameNumber++.ToString(CultureInfo.InvariantCulture)}_T";
                            UpdateSharedPropertyNames(name, sharedProperties, stack.CurrentFrame.Type);
                            stack.CurrentFrame.Name = name;
                        }

                        stack.CurrentFrame.NameSet = true;
                    }

                stack.AddNamespace(xamlReader.Namespace);
                break;
            case XamlNodeType.None:
                break;
        }

        return true;
    }

    private StaticResourceExtension LoadTimeBindUnshareableStaticResource(XamlReader xamlReader,
        XamlObjectWriter writer)
    {
        Debug.Assert(xamlReader.NodeType == XamlNodeType.StartObject);
        Debug.Assert(xamlReader.Type.UnderlyingType == typeof(StaticResourceExtension));

        // Loop through the nodes and create the StaticResource.  Since objects could be nested inside the SRE, we need to keep
        // track of the number of start and end objects.
        var elementDepth = 0;
        do
        {
            writer.WriteNode(xamlReader);
            switch (xamlReader.NodeType)
            {
                case XamlNodeType.StartObject:
                case XamlNodeType.GetObject:
                    elementDepth++;
                    break;
                case XamlNodeType.EndObject:
                    elementDepth--;
                    break;
            }
        } while (elementDepth > 0 && xamlReader.Read());

        var resource = writer.Result as StaticResourceExtension;
        Debug.Assert(resource != null);

        // If the StaicResource was in NodeList form then it would not have been pre-resolved.
        // So do a full walk now, not a Live-Stack only.
        // Resolve the StaticResource value including lookup to the app and the theme
        var value = (DeferredResourceReference)resource.TryProvideValueInternal(TemplateLoadData.ServiceProviderWrapper,
            true /*allowDeferredReference*/, true /*mustReturnDeferredResourceReference*/);

        // Return the value that will be written out the unshareable node list;
        return new StaticResourceHolder(resource.ResourceKey, value);
    }

    // Tries to see if the property can be shared.  Returns true property is shared.
    // Caller is responsible for bookmarking.
    //
    // Only property values can be shared.  We try to share anything that is a Freezable,
    // ME, Style, Template.  However, if the parent type is named, we can't share anything.
    // However, TemplateBindingExtension are ALWAYS shared
    private bool TrySharingProperty(XamlReader xamlReader,
        XamlType parentType,
        string parentName,
        FrugalObjectList<NamespaceDeclaration> previousNamespaces,
        out PropertyValue? sharedValue)
    {
        Debug.Assert(xamlReader.NodeType == XamlNodeType.StartMember);
        // All DependencyPropertys are wrapped in WpfXamlMembers.  If it's not a WpfXamlMember, it's not a DependencyProperty
        var xamlProperty = xamlReader.Member as WpfXamlMember;
        if (xamlProperty == null)
        {
            sharedValue = null;
            return false;
        }

        var property = xamlProperty.DependencyProperty;

        // We can only share DPs.  Return the node pipe with just the SP in it
        if (property == null)
        {
            sharedValue = null;
            return false;
        }

        // Also, we cannot share the name property
        if (xamlReader.Member == parentType.GetAliasedProperty(XamlLanguage.Name))
        {
            sharedValue = null;
            return false;
        }

        // We can only share properties on FEs and FCEs
        if (!typeof(FrameworkElement).IsAssignableFrom(parentType.UnderlyingType) &&
            !typeof(FrameworkContentElement).IsAssignableFrom(parentType.UnderlyingType))
        {
            sharedValue = null;
            return false;
        }

        // Check if the value is shareable.
        // We are in a StartMember so we assume there is another node to read.
        xamlReader.Read();

        // Check if the value is shareable.
        if (xamlReader.NodeType == XamlNodeType.Value)
        {
            // Null would be shareable but when 4.0 shipped a null Value caused
            // an exception to be thrown here.
            //    xamlReader.Value.GetType();
            // Throwning an exceptions will mark item as unshareable.  So for compability,
            // Null is not shareable.
            // But the much more common case of a NullExtension object is sharable.
            if (xamlReader.Value == null)
            {
                sharedValue = null;
                return false;
            }

            var typeofValue = xamlReader.Value.GetType();
            if (!CheckSpecialCasesShareable(typeofValue, property))
            {
                sharedValue = null;
                return false;
            }

            if (xamlReader.Value is not string)
                return TrySharingValue(property, xamlReader.Value,
                    parentName, xamlReader, true, out sharedValue);

            var value = xamlReader.Value;

            TypeConverter converter = null;
            if (xamlProperty.TypeConverter != null)
                converter = xamlProperty.TypeConverter.ConverterInstance;
            else if (xamlProperty.Type.TypeConverter != null)
                converter = xamlProperty.Type.TypeConverter.ConverterInstance;

            if (converter != null)
                value = converter.ConvertFrom(TemplateLoadData.ServiceProviderWrapper, CultureInfo.InvariantCulture,
                    value);

            return TrySharingValue(property, value, parentName, xamlReader, true, out sharedValue);
        }

        if (xamlReader.NodeType is XamlNodeType.StartObject
            or XamlNodeType.NamespaceDeclaration)
        {
            FrugalObjectList<NamespaceDeclaration> localNamespaces = null;
            if (xamlReader.NodeType == XamlNodeType.NamespaceDeclaration)
            {
                localNamespaces = new FrugalObjectList<NamespaceDeclaration>();
                while (xamlReader.NodeType == XamlNodeType.NamespaceDeclaration)
                {
                    localNamespaces.Add(xamlReader.Namespace);
                    xamlReader.Read();
                }
            }

            Debug.Assert(xamlReader.NodeType == XamlNodeType.StartObject);

            var typeofValue = xamlReader.Type.UnderlyingType;
            if (!CheckSpecialCasesShareable(typeofValue, property))
            {
                sharedValue = null;
                return false;
            }

            if (!IsTypeShareable(xamlReader.Type.UnderlyingType))
            {
                sharedValue = null;
                return false;
            }

            // Keep track of the number of SOs and EOs
            // Perf note: This stack may be sharable if this gets hit multiple times per TemplateContent.
            StackOfFrames frames = new();
            frames.Push(xamlReader.Type, null);

            var insideTemplate = false;
            var insideStyle = false;

            // We don't care about named elements inside of Templates or Styles.  We allow it to just work.
            if (typeof(FrameworkTemplate).IsAssignableFrom(xamlReader.Type.UnderlyingType))
            {
                insideTemplate = true;
                Stack = frames;
            }
            else if (typeof(Style).IsAssignableFrom(xamlReader.Type.UnderlyingType))
            {
                insideStyle = true;
                Stack = frames;
            }

            try
            {
                //Setup ObjectWriter to be able to create the right values
                var writer = TemplateLoadData.ObjectWriter;
                writer.Clear();
                WriteNamespaces(writer, previousNamespaces, localNamespaces);
                writer.WriteNode(xamlReader);

                var done = false;
                while (!done && xamlReader.Read())
                {
                    SkipFreeze(xamlReader);
                    writer.WriteNode(xamlReader);
                    switch (xamlReader.NodeType)
                    {
                        case XamlNodeType.StartObject:
                            if (typeof(StaticResourceExtension).IsAssignableFrom(xamlReader.Type.UnderlyingType))
                            {
                                sharedValue = null;
                                return false;
                            }

                            frames.Push(xamlReader.Type, null);
                            break;

                        case XamlNodeType.GetObject:
                            var type = frames.CurrentFrame.Property.Type;
                            frames.Push(type, null);
                            break;

                        case XamlNodeType.EndObject:
                            if (frames.Depth == 1)
                                return TrySharingValue(property, writer.Result, parentName,
                                    xamlReader, true, out sharedValue);
                            frames.PopScope();
                            break;

                        case XamlNodeType.StartMember:
                            // Anything that is named cannot be shared
                            if (!(insideStyle || insideTemplate) &&
                                FrameworkTemplate.IsNameProperty(xamlReader.Member, frames.CurrentFrame.Type))
                            {
                                done = true;
                                break;
                            }

                            frames.CurrentFrame.Property = xamlReader.Member;
                            break;

                        case XamlNodeType.Value:
                            if (xamlReader.Value != null &&
                                typeof(StaticResourceExtension).IsAssignableFrom(xamlReader.Value.GetType()))
                            {
                                sharedValue = null;
                                return false;
                            }

                            // We want to wire EventSetters for Styles but not wire
                            // events inside of a FramewokrTemplate
                            if (!insideTemplate && frames.CurrentFrame.Property == XamlLanguage.ConnectionId)
                                OwnerTemplate.StyleConnector?.Connect((int)xamlReader.Value,
                                    frames.CurrentFrame.Instance);
                            break;
                    }
                }

                // We've broken out of the while loop and haven't returned
                // The property is NOT shareable.
                sharedValue = null;
                return false;
            }
            finally
            {
                Stack = null;
            }
        }

        if (xamlReader.NodeType == XamlNodeType.GetObject)
        {
            sharedValue = null;
            return false;
        }

        // Should never happen
        throw new XamlParseException(SR.ParserUnexpectedEndEle);
    }

    private static bool CheckSpecialCasesShareable(Type typeofValue, DependencyProperty property)
    {
        if (typeofValue != typeof(DynamicResourceExtension)
            && typeofValue != typeof(TemplateBindingExtension)
            && typeofValue != typeof(TypeExtension)
            && typeofValue != typeof(StaticExtension))
        {
            // Do not share in the case property type <: IList, Array, IDictionary to maintain compat with v3
            // They wrapped with BamlCollectionHolder in these 3 cases so the value isn't shared.
            if (typeof(IList).IsAssignableFrom(property.PropertyType)) return false;
            if (property.PropertyType.IsArray) return false;
            if (typeof(IDictionary).IsAssignableFrom(property.PropertyType)) return false;
        }

        return true;
    }

    private static bool IsFreezableDirective(XamlReader reader)
    {
        var nodeType = reader.NodeType;
        if (nodeType == XamlNodeType.StartMember)
        {
            var member = reader.Member;
            return member.IsUnknown && member.IsDirective && member.Name == "Freeze";
        }

        return false;
    }

    private static void SkipFreeze(XamlReader reader)
    {
        if (IsFreezableDirective(reader))
        {
            reader.Read(); // V
            reader.Read(); // EM
            reader.Read(); // Next
        }
    }

    private bool TrySharingValue(DependencyProperty property,
        object value,
        string parentName,
        XamlReader xamlReader,
        bool allowRecursive,
        out PropertyValue? sharedValue)
    {
        sharedValue = null;

        // Null is sharable.
        if (value != null && !IsTypeShareable(value.GetType())) return false;

        var isValueShareable = true;

        if (value is Freezable)
        {
            // Check if it's a freezable and we can freeze it
            if (value is Freezable freezable)
            {
                if (freezable.CanFreeze)
                    freezable.Freeze();
                else
                    // Object is not freezable, which means its
                    // not shareable.
                    isValueShareable = false;
            }
        }
        else if (value is CollectionViewSource)
        {
            if (value is CollectionViewSource viewSource) isValueShareable = viewSource.IsShareableInTemplate();
        }
        else if (value is MarkupExtension)
        {
            // Share the actual ME directly for these 3.
            if (value is BindingBase or
                TemplateBindingExtension or
                DynamicResourceExtension)
            {
                isValueShareable = true;
            }
            else if (value is StaticResourceExtension or StaticResourceHolder)
            {
                isValueShareable = false;
            }
            else
            {
                TemplateLoadData.ServiceProviderWrapper.SetData(_sharedDpInstance, property);
                value = (value as MarkupExtension).ProvideValue(TemplateLoadData.ServiceProviderWrapper);
                TemplateLoadData.ServiceProviderWrapper.Clear();

                if (allowRecursive)
                    // Terminate recursive checking of provided value to prevent infinite loop
                    return TrySharingValue(property, value, parentName, xamlReader, false, out sharedValue);

                isValueShareable = true;
            }
        }

        if (isValueShareable)
        {
            // If we're here, that means the property can be shared
            PropertyValue propertyValue = new()
            {
                Property = property,
                ChildName = parentName,
                ValueInternal = value,
                ValueType = PropertyValueType.Set
            };

            sharedValue = propertyValue;

            // Read the EndProperty so it's not going to be read by the outer reader
            xamlReader.Read();
            Debug.Assert(xamlReader.NodeType == XamlNodeType.EndMember);
        }

        return isValueShareable;
    }

    private bool IsTypeShareable(Type type)
    {
        if ( // We handle Freezables on an per-instance basis.
            typeof(Freezable).IsAssignableFrom(type)
            ||
            // Well-known immutable CLR types
            type == typeof(string) || type == typeof(Uri) || type == typeof(Type)
            ||
            // We assume MEs are shareable; the host object is responsible
            // for ensuring immutability.  The exception is static resource
            // references, for which we have special support in templates.
            (typeof(MarkupExtension).IsAssignableFrom(type)
             &&
             !typeof(StaticResourceExtension).IsAssignableFrom(type))
            ||
            // Styles & Templates are mostly shareable
            typeof(Style).IsAssignableFrom(type)
            ||
            typeof(FrameworkTemplate).IsAssignableFrom(type)
            ||
            // CVS might be shareable, wait for the instance check
            typeof(CollectionViewSource).IsAssignableFrom(type)
            ||
            // Value types are immutable by nature
            (type != null && type.IsValueType))
            return true;

        return false;
    }

    private void WriteNamespaces(XamlWriter writer,
        FrugalObjectList<NamespaceDeclaration> previousNamespaces,
        FrugalObjectList<NamespaceDeclaration> localNamespaces)
    {
        if (previousNamespaces != null)
            for (var idx = 0; idx < previousNamespaces.Count; idx++)
                writer.WriteNamespace(previousNamespaces[idx]);

        if (localNamespaces != null)
            for (var idx = 0; idx < localNamespaces.Count; idx++)
                writer.WriteNamespace(localNamespaces[idx]);
    }


    private static void AutoAliasContentPresenter(
        Type targetType,
        string contentSource,
        string templateChildName,
        ref FrugalStructList<ChildRecord> childRecordFromChildIndex,
        ref FrugalStructList<ItemStructMap<TriggerSourceRecord>> triggerSourceRecordFromChildIndex,
        ref FrugalStructList<ChildPropertyDependent> resourceDependents,
        ref HybridDictionary dataTriggerRecordFromBinding,
        ref bool hasInstanceValues,
        HybridDictionary childIndexFromChildName,
        bool isContentPropertyDefined,
        bool isContentSourceSet,
        bool isContentTemplatePropertyDefined,
        bool isContentTemplateSelectorPropertyDefined,
        bool isContentStringFormatPropertyDefined
    )
    {
        if (string.IsNullOrEmpty(contentSource) && !isContentSourceSet)
            contentSource = "Content";

        if (!string.IsNullOrEmpty(contentSource) && !isContentPropertyDefined)
        {
            Debug.Assert(templateChildName != null);

            var dpContent = DependencyProperty.FromName(contentSource, targetType);
            var dpContentTemplate = DependencyProperty.FromName($"{contentSource}Template", targetType);
            var dpContentTemplateSelector = DependencyProperty.FromName(
                $"{contentSource}TemplateSelector", targetType);
            var dpContentStringFormat = DependencyProperty.FromName($"{contentSource}StringFormat", targetType);

            if (dpContent == null && isContentSourceSet)
                throw new InvalidOperationException(SR.Format(SR.MissingContentSource, contentSource, targetType));

            if (dpContent != null)
            {
                PropertyValue pv = new()
                {
                    ValueType = PropertyValueType.TemplateBinding,
                    ChildName = templateChildName,
                    ValueInternal = new TemplateBindingExtension(dpContent),
                    Property = ContentPresenter.ContentProperty
                };

                StyleHelper.UpdateTables(ref pv, ref childRecordFromChildIndex,
                    ref triggerSourceRecordFromChildIndex,
                    ref resourceDependents,
                    ref dataTriggerRecordFromBinding,
                    childIndexFromChildName,
                    ref hasInstanceValues);
            }

            if (!isContentTemplatePropertyDefined &&
                !isContentTemplateSelectorPropertyDefined &&
                !isContentStringFormatPropertyDefined)
            {
                if (dpContentTemplate != null)
                {
                    PropertyValue pv = new()
                    {
                        ValueType = PropertyValueType.TemplateBinding,
                        ChildName = templateChildName,
                        ValueInternal = new TemplateBindingExtension(dpContentTemplate),
                        Property = ContentPresenter.ContentTemplateProperty
                    };

                    StyleHelper.UpdateTables(ref pv, ref childRecordFromChildIndex,
                        ref triggerSourceRecordFromChildIndex,
                        ref resourceDependents,
                        ref dataTriggerRecordFromBinding,
                        childIndexFromChildName,
                        ref hasInstanceValues);
                }

                if (dpContentTemplateSelector != null)
                {
                    PropertyValue pv = new()
                    {
                        ValueType = PropertyValueType.TemplateBinding,
                        ChildName = templateChildName,
                        ValueInternal = new TemplateBindingExtension(dpContentTemplateSelector),
                        Property = ContentPresenter.ContentTemplateSelectorProperty
                    };

                    StyleHelper.UpdateTables(ref pv, ref childRecordFromChildIndex,
                        ref triggerSourceRecordFromChildIndex,
                        ref resourceDependents,
                        ref dataTriggerRecordFromBinding,
                        childIndexFromChildName,
                        ref hasInstanceValues);
                }

                if (dpContentStringFormat != null)
                {
                    PropertyValue pv = new()
                    {
                        ValueType = PropertyValueType.TemplateBinding,
                        ChildName = templateChildName,
                        ValueInternal = new TemplateBindingExtension(dpContentStringFormat),
                        Property = ContentPresenter.ContentStringFormatProperty
                    };


                    StyleHelper.UpdateTables(ref pv, ref childRecordFromChildIndex,
                        ref triggerSourceRecordFromChildIndex,
                        ref resourceDependents,
                        ref dataTriggerRecordFromBinding,
                        childIndexFromChildName,
                        ref hasInstanceValues);
                }
            }
        }
    }


    private static void AutoAliasGridViewRowPresenter(
        Type targetType,
        string contentSource,
        string childName,
        ref FrugalStructList<ChildRecord> childRecordFromChildIndex,
        ref FrugalStructList<ItemStructMap<TriggerSourceRecord>> triggerSourceRecordFromChildIndex,
        ref FrugalStructList<ChildPropertyDependent> resourceDependents,
        ref HybridDictionary dataTriggerRecordFromBinding,
        ref bool hasInstanceValues,
        HybridDictionary childIndexFromChildID,
        bool isContentPropertyDefined,
        bool isColumnsPropertyDefined
    )
    {
        // <GridViewRowPresenter Content="{TemplateBinding Property=Content}" .../>
        if (!isContentPropertyDefined)
        {
            var dpContent = DependencyProperty.FromName("Content", targetType);

            if (dpContent != null)
            {
                PropertyValue propertyValue = new()
                {
                    ValueType = PropertyValueType.TemplateBinding,
                    ChildName = childName,
                    ValueInternal = new TemplateBindingExtension(dpContent),
                    Property = GridViewRowPresenter.ContentProperty
                };

                StyleHelper.UpdateTables(ref propertyValue,
                    ref childRecordFromChildIndex,
                    ref triggerSourceRecordFromChildIndex,
                    ref resourceDependents,
                    ref dataTriggerRecordFromBinding,
                    childIndexFromChildID,
                    ref hasInstanceValues);
            }
        }

        // <GridViewRowPresenter Columns="{TemplateBinding Property=GridView.ColumnCollection}" .../>
        if (!isColumnsPropertyDefined)
        {
            PropertyValue propertyValue = new()
            {
                ValueType = PropertyValueType.TemplateBinding,
                ChildName = childName,
                ValueInternal = new TemplateBindingExtension(GridView.ColumnCollectionProperty),
                Property = GridViewRowPresenter.ColumnsProperty
            };

            StyleHelper.UpdateTables(ref propertyValue,
                ref childRecordFromChildIndex,
                ref triggerSourceRecordFromChildIndex,
                ref resourceDependents,
                ref dataTriggerRecordFromBinding,
                childIndexFromChildID,
                ref hasInstanceValues);
        }
    }

    internal XamlType GetTypeForName(string name)
    {
        return TemplateLoadData.NamedTypes[name];
    }

    internal class Frame : XamlFrame
    {
        private FrugalObjectList<NamespaceDeclaration> _namespaces;
        private XamlType _xamlType;

        public XamlType Type
        {
            get => _xamlType;
            set
            {
                // can't change the type (except from null)
                Debug.Assert(_xamlType == null);

                _xamlType = value;
            }
        }

        public XamlMember Property { get; set; }
        public string Name { get; set; }
        public bool NameSet { get; set; }
        public bool IsInNameScope { get; set; }
        public bool IsInStyleOrTemplate { get; set; }
        public object Instance { get; set; }

        //ContentPresenter
        public bool ContentSet { get; set; }
        public bool ContentSourceSet { get; set; }
        public string ContentSource { get; set; }
        public bool ContentTemplateSet { get; set; }
        public bool ContentTemplateSelectorSet { get; set; }
        public bool ContentStringFormatSet { get; set; }

        //GridViewRowPresenter
        public bool ColumnsSet { get; set; }

        public FrugalObjectList<NamespaceDeclaration> Namespaces
        {
            get
            {
                _namespaces ??= new FrugalObjectList<NamespaceDeclaration>();
                return _namespaces;
            }
        }

        public bool HasNamespaces => _namespaces != null && _namespaces.Count > 0;

        public override void Reset()
        {
            _xamlType = null;
            Property = null;
            Name = null;
            NameSet = false;
            IsInNameScope = false;
            Instance = null;
            ContentSet = false;
            ContentSourceSet = false;
            ContentSource = null;
            ContentTemplateSet = false;
            ContentTemplateSelectorSet = false;
            ContentStringFormatSet = false;
            IsInNameScope = false;
            if (HasNamespaces) _namespaces = null;
        }

        public override string ToString()
        {
            var type = Type == null ? string.Empty : Type.Name;
            var prop = Property == null ? "-" : Property.Name;
            var inst = Instance == null ? "-" : "*";
            var res = $"{type}.{prop} inst={inst}";
            return res;
        }
    }

    internal class StackOfFrames : XamlContextStack<Frame>
    {
        public StackOfFrames() : base(() => new Frame())
        {
        }

        public FrugalObjectList<NamespaceDeclaration> InScopeNamespaces
        {
            get
            {
                FrugalObjectList<NamespaceDeclaration> allNamespaces = null;
                var iteratorFrame = CurrentFrame;

                while (iteratorFrame != null)
                {
                    if (iteratorFrame.HasNamespaces)
                    {
                        allNamespaces ??= new FrugalObjectList<NamespaceDeclaration>();
                        for (var idx = 0; idx < iteratorFrame.Namespaces.Count; idx++)
                            allNamespaces.Add(iteratorFrame.Namespaces[idx]);
                    }

                    iteratorFrame = (Frame)iteratorFrame.Previous;
                }

                return allNamespaces;
            }
        }

        public void Push(XamlType xamlType, string name)
        {
            var isInNameScope = false;
            var isInStyleOrTemplate = false;

            if (Depth > 0)
            {
                isInNameScope = CurrentFrame.IsInNameScope ||
                                (CurrentFrame.Type != null && FrameworkTemplate.IsNameScope(CurrentFrame.Type));
                isInStyleOrTemplate = CurrentFrame.IsInStyleOrTemplate ||
                                      (CurrentFrame.Type != null &&
                                       (typeof(FrameworkTemplate).IsAssignableFrom(CurrentFrame.Type.UnderlyingType) ||
                                        typeof(Style).IsAssignableFrom(CurrentFrame.Type.UnderlyingType)));
            }

            if (Depth == 0 || CurrentFrame.Type != null) PushScope();

            CurrentFrame.Type = xamlType;
            CurrentFrame.Name = name;
            CurrentFrame.IsInNameScope = isInNameScope;
            CurrentFrame.IsInStyleOrTemplate = isInStyleOrTemplate;
        }

        public void AddNamespace(NamespaceDeclaration nsd)
        {
            var isInNameScope = false;
            var isInStyleOrTemplate = false;

            if (Depth > 0)
            {
                isInNameScope = CurrentFrame.IsInNameScope ||
                                (CurrentFrame.Type != null && FrameworkTemplate.IsNameScope(CurrentFrame.Type));
                isInStyleOrTemplate = CurrentFrame.IsInStyleOrTemplate ||
                                      (CurrentFrame.Type != null &&
                                       (typeof(FrameworkTemplate).IsAssignableFrom(CurrentFrame.Type.UnderlyingType) ||
                                        typeof(Style).IsAssignableFrom(CurrentFrame.Type.UnderlyingType)));
            }

            if (Depth == 0 || CurrentFrame.Type != null) PushScope();

            CurrentFrame.Namespaces.Add(nsd);
            CurrentFrame.IsInNameScope = isInNameScope;
            CurrentFrame.IsInStyleOrTemplate = isInStyleOrTemplate;
        }
    }

    internal class ServiceProviderWrapper : ITypeDescriptorContext, IXamlTypeResolver, IXamlNamespaceResolver,
        IProvideValueTarget
    {
        private readonly XamlSchemaContext _schemaContext;
        private readonly IServiceProvider _services;
        private object _targetObject;
        private object _targetProperty;

        public ServiceProviderWrapper(IServiceProvider services, XamlSchemaContext schemaContext)
        {
            _services = services;
            _schemaContext = schemaContext;
        }

        internal StackOfFrames Frames { get; set; }
        object IProvideValueTarget.TargetObject => _targetObject;
        object IProvideValueTarget.TargetProperty => _targetProperty;

        object IServiceProvider.GetService(Type serviceType)
        {
            if (serviceType == typeof(IXamlTypeResolver)) return this;

            if (serviceType == typeof(IProvideValueTarget)) return this;

            return _services.GetService(serviceType);
        }


        IContainer ITypeDescriptorContext.Container => null;

        object ITypeDescriptorContext.Instance => null;

        void ITypeDescriptorContext.OnComponentChanged()
        {
        }

        bool ITypeDescriptorContext.OnComponentChanging()
        {
            return false;
        }

        PropertyDescriptor ITypeDescriptorContext.PropertyDescriptor => null;


        string IXamlNamespaceResolver.GetNamespace(string prefix)
        {
            var namespaces = Frames.InScopeNamespaces;
            if (namespaces != null)
                for (var idx = 0; idx < namespaces.Count; idx++)
                    if (namespaces[idx].Prefix == prefix)
                        return namespaces[idx].Namespace;

            return ((IXamlNamespaceResolver)_services.GetService(typeof(IXamlNamespaceResolver))).GetNamespace(prefix);
        }

        IEnumerable<NamespaceDeclaration> IXamlNamespaceResolver.GetNamespacePrefixes()
        {
            throw new NotImplementedException();
        }


        Type IXamlTypeResolver.Resolve(string qualifiedTypeName)
        {
            return _schemaContext.GetXamlType(XamlTypeName.Parse(qualifiedTypeName, this)).UnderlyingType;
        }


        public void SetData(object targetObject, object targetProperty)
        {
            _targetObject = targetObject;
            _targetProperty = targetProperty;
        }

        public void Clear()
        {
            _targetObject = null;
            _targetProperty = null;
        }
    }
}

//This class is meant to hold any data that a TemplateContent needs during TemplateLoad
// that isn't needed by a FrameworkTemplate during TemplateApply.
internal class TemplateLoadData
{
    internal Dictionary<string, XamlType> _namedTypes;
    internal TemplateContent.StackOfFrames Stack { get; set; }

    internal Dictionary<string, XamlType> NamedTypes
    {
        get
        {
            _namedTypes ??= new Dictionary<string, XamlType>();
            return _namedTypes;
        }
    }

    internal XamlReader Reader { get; set; }

    internal string RootName { get; set; }
    internal object RootObject { get; set; }
    internal TemplateContent.ServiceProviderWrapper ServiceProviderWrapper { get; set; }
    internal XamlObjectWriter ObjectWriter { get; set; }
}