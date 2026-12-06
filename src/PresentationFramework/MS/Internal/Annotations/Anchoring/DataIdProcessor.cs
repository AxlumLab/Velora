// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Windows;
using System.Windows.Annotations;
using System.Xml;

namespace MS.Internal.Annotations.Anchoring;

internal sealed class DataIdProcessor : SubTreeProcessor
{
    public const string Id = "Id";

    //the name of the value attribute
    private const string ValueAttributeName = "Value";

    public static readonly DependencyProperty DataIdProperty =
        DependencyProperty.RegisterAttached(
            "DataId",
            typeof(string),
            typeof(DataIdProcessor),
            new PropertyMetadata(
                null,
                OnDataIdPropertyChanged,
                CoerceDataId));

    public static readonly DependencyProperty FetchAnnotationsAsBatchProperty = DependencyProperty.RegisterAttached(
        "FetchAnnotationsAsBatch",
        typeof(bool),
        typeof(DataIdProcessor),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));


    private static readonly XmlQualifiedName DataIdElementName =
        new("DataId", AnnotationXmlConstants.Namespaces.BaseSchemaNamespace);

    // ContentLocatorPart types understood by this processor
    private static readonly XmlQualifiedName[] LocatorPartTypeNames =
    [
        DataIdElementName
    ];


    public DataIdProcessor(LocatorManager manager) : base(manager)
    {
    }


    public override IList<IAttachedAnnotation> PreProcessNode(DependencyObject node, out bool calledProcessAnnotations)
    {
        ArgumentNullException.ThrowIfNull(node);

        // We get the local value so we can distinguish between the property
        // being set or not.  We don't want to rely on null or String.Empty because
        // those might have been the values set.
        var dataId = node.ReadLocalValue(DataIdProperty);
        var fetchAsBatch = (bool)node.GetValue(FetchAnnotationsAsBatchProperty);

        // If the current node has an ID set on it and FetchAnnotationsAsBatch is
        // set to true, we process this node immediately and return.  All its children
        // will be processed indirectly.
        if (fetchAsBatch && dataId != DependencyProperty.UnsetValue)
        {
            calledProcessAnnotations = true;
            return Manager.ProcessAnnotations(node);
        }

        calledProcessAnnotations = false;
        return null;
    }

    public override IList<IAttachedAnnotation> PostProcessNode(DependencyObject node,
        bool childrenCalledProcessAnnotations, out bool calledProcessAnnotations)
    {
        ArgumentNullException.ThrowIfNull(node);

        // We get the local value so we can distinguish between the property
        // being set or not.  We don't want to rely on null or String.Empty because
        // those might have been the values set.
        var dataId = node.ReadLocalValue(DataIdProperty);
        var fetchAsBatch = (bool)node.GetValue(FetchAnnotationsAsBatchProperty);

        // If no children were processed, we try and process this node
        if (!fetchAsBatch && !childrenCalledProcessAnnotations && dataId != DependencyProperty.UnsetValue)
        {
            FrameworkElement nodeParent = null;
            if (node is FrameworkElement feNode) nodeParent = feNode.Parent as FrameworkElement;
            var service = AnnotationService.GetService(node);
            if (service != null &&
                (service.Root == node ||
                 (nodeParent != null && service.Root == nodeParent.TemplatedParent)))
            {
                calledProcessAnnotations = true;
                return Manager.ProcessAnnotations(node);
            }
        }

        calledProcessAnnotations = false;
        return null;
    }

    public override ContentLocator GenerateLocator(PathNode node, out bool continueGenerating)
    {
        ArgumentNullException.ThrowIfNull(node);

        continueGenerating = true;

        ContentLocator locator = null;
        var newLocatorPart = CreateLocatorPart(node.Node);
        if (newLocatorPart != null)
        {
            locator = new ContentLocator();
            locator.Parts.Add(newLocatorPart);
        }

        return locator;
    }

    public override DependencyObject ResolveLocatorPart(ContentLocatorPart locatorPart, DependencyObject startNode,
        out bool continueResolving)
    {
        ArgumentNullException.ThrowIfNull(locatorPart);
        ArgumentNullException.ThrowIfNull(startNode);

        if (DataIdElementName != locatorPart.PartType)
            throw new ArgumentException(
                SR.Format(SR.IncorrectLocatorPartType, $"{locatorPart.PartType.Namespace}:{locatorPart.PartType.Name}"),
                nameof(locatorPart));

        // Initial value
        continueResolving = true;

        // Get the values from the locator part...
        var id = locatorPart.NameValuePairs[ValueAttributeName];
        if (id == null)
            throw new ArgumentException(
                SR.Format(SR.IncorrectLocatorPartType, $"{locatorPart.PartType.Namespace}:{locatorPart.PartType.Name}"),
                nameof(locatorPart));

        // and from the node to examine.
        var nodeId = GetNodeId(startNode);

        if (nodeId != null)
        {
            if (nodeId.Equals(id)) return startNode;

            // If there was a value and it didn't match,
            // we shouldn't bother checking the subtree
            continueResolving = false;
        }

        return null;
    }

    public override XmlQualifiedName[] GetLocatorPartTypes()
    {
        return (XmlQualifiedName[])LocatorPartTypeNames.Clone();
    }

    public static void SetDataId(DependencyObject d, string id)
    {
        ArgumentNullException.ThrowIfNull(d);

        d.SetValue(DataIdProperty, id);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public static string GetDataId(DependencyObject d)
    {
        ArgumentNullException.ThrowIfNull(d);

        return d.GetValue(DataIdProperty) as string;
    }

    public static void SetFetchAnnotationsAsBatch(DependencyObject d, bool id)
    {
        ArgumentNullException.ThrowIfNull(d);

        d.SetValue(FetchAnnotationsAsBatchProperty, id);
    }


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public static bool GetFetchAnnotationsAsBatch(DependencyObject d)
    {
        ArgumentNullException.ThrowIfNull(d);

        return (bool)d.GetValue(FetchAnnotationsAsBatchProperty);
    }


    private static void OnDataIdPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var oldValue = (string)e.OldValue;
        var newValue = (string)e.NewValue;

        if (!string.Equals(oldValue, newValue))
        {
            // If we get here the value has changed so we reload annotations
            var service = AnnotationService.GetService(d);
            if (service != null && service.IsEnabled)
            {
                service.UnloadAnnotations(d);
                service.LoadAnnotations(d);
            }
        }
    }

    private static object CoerceDataId(DependencyObject d, object value)
    {
        var newValue = (string)value;

        return newValue != null && newValue.Length == 0 ? null : value;
    }


    private ContentLocatorPart CreateLocatorPart(DependencyObject node)
    {
        Debug.Assert(node != null, "DependencyObject can not be null");

        // Get values from the node
        var nodeId = GetNodeId(node);
        if (nodeId == null || nodeId.Length == 0)
            return null;

        ContentLocatorPart part = new(DataIdElementName);

        part.NameValuePairs.Add(ValueAttributeName, nodeId);
        return part;
    }

    internal string GetNodeId(DependencyObject d)
    {
        Debug.Assert(d != null, "DependencyObject can not be null");

        var id = d.GetValue(DataIdProperty) as string;

        // Return null if the string is empty
        if (string.IsNullOrEmpty(id)) id = null;

        return id;
    }
}