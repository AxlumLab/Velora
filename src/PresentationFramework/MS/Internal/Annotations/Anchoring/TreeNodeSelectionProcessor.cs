// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//     TreeNodeSelectionProcessor is a selection processor 
//     that can handle Logical Tree Nodes as selections.
//     Spec: Anchoring Namespace Spec.doc
//

using System.Windows;
using System.Windows.Annotations;
using System.Windows.Media;
using System.Xml;

namespace MS.Internal.Annotations.Anchoring;

internal sealed class TreeNodeSelectionProcessor : SelectionProcessor
{
    // ContentLocatorPart types understood by this processor
    private static readonly XmlQualifiedName[] LocatorPartTypeNames = [];

    public override bool MergeSelections(object selection1, object selection2, out object newSelection)
    {
        ArgumentNullException.ThrowIfNull(selection1);
        ArgumentNullException.ThrowIfNull(selection2);

        newSelection = null;
        return false;
    }

    public override IList<DependencyObject> GetSelectedNodes(object selection)
    {
        return new DependencyObject[] { GetParent(selection) };
    }

    public override UIElement GetParent(object selection)
    {
        ArgumentNullException.ThrowIfNull(selection);

        if (selection is not UIElement element) throw new ArgumentException(SR.WrongSelectionType, nameof(selection));

        return element;
    }

    public override Point GetAnchorPoint(object selection)
    {
        ArgumentNullException.ThrowIfNull(selection);


        if (selection is not Visual element)
            throw new ArgumentException(SR.WrongSelectionType, nameof(selection));

        // get the Visual's bounding rectangle's let, top and store them in a point
        var rect = element.VisualContentBounds;

        return new Point(rect.Left, rect.Top);
    }

    public override IList<ContentLocatorPart> GenerateLocatorParts(object selection, DependencyObject startNode)
    {
        ArgumentNullException.ThrowIfNull(startNode);
        ArgumentNullException.ThrowIfNull(selection);

        return new List<ContentLocatorPart>(0);
    }

    public override object ResolveLocatorPart(ContentLocatorPart locatorPart, DependencyObject startNode,
        out AttachmentLevel attachmentLevel)
    {
        ArgumentNullException.ThrowIfNull(startNode);
        ArgumentNullException.ThrowIfNull(locatorPart);

        attachmentLevel = AttachmentLevel.Full;

        return startNode;
    }

    public override XmlQualifiedName[] GetLocatorPartTypes()
    {
        return (XmlQualifiedName[])LocatorPartTypeNames.Clone();
    }
}