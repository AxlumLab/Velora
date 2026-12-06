// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//     SelectionProcessor is an abstract class defining the API for
//     creating and processing selections in the annotation framework.  
//     SelectionProcessors are responsible for creating locator parts representing
//     a selection and for creating selections based on a locator part.
//     Spec: Anchoring Namespace Spec.doc
//

using System.Windows;
using System.Windows.Annotations;
using System.Xml;

namespace MS.Internal.Annotations.Anchoring;

internal abstract class SelectionProcessor
{
    public abstract bool MergeSelections(object selection1, object selection2, out object newSelection);

    public abstract IList<DependencyObject> GetSelectedNodes(object selection);

    public abstract UIElement GetParent(object selection);

    public abstract Point GetAnchorPoint(object selection);

    public abstract IList<ContentLocatorPart> GenerateLocatorParts(object selection, DependencyObject startNode);

    public abstract object ResolveLocatorPart(ContentLocatorPart locatorPart, DependencyObject startNode,
        out AttachmentLevel attachmentLevel);

    public abstract XmlQualifiedName[] GetLocatorPartTypes();
}