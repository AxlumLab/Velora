// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//     SubTreeProcessor is an abstract class defining the API for 
//     processing an element tree (walking the tree and loading 
//     annotations), generating locators, and generating query
//     fragments for locator parts.  
//     Spec: Anchoring Namespace Spec.doc
//

using System.Windows;
using System.Windows.Annotations;
using System.Xml;

namespace MS.Internal.Annotations.Anchoring;

internal abstract class SubTreeProcessor
{
    // LocatorProcessingManager that created this subtree processor


    protected SubTreeProcessor(LocatorManager manager)
    {
        ArgumentNullException.ThrowIfNull(manager);

        Manager = manager;
    }


    protected LocatorManager Manager { get; }


    public abstract IList<IAttachedAnnotation> PreProcessNode(DependencyObject node, out bool calledProcessAnnotations);

    public virtual IList<IAttachedAnnotation> PostProcessNode(DependencyObject node,
        bool childrenCalledProcessAnnotations, out bool calledProcessAnnotations)
    {
        ArgumentNullException.ThrowIfNull(node);

        calledProcessAnnotations = false;

        // do nothing here
        return null;
    }

    public abstract ContentLocator GenerateLocator(PathNode node, out bool continueGenerating);

    public abstract DependencyObject ResolveLocatorPart(ContentLocatorPart locatorPart, DependencyObject startNode,
        out bool continueResolving);

    public abstract XmlQualifiedName[] GetLocatorPartTypes();
}