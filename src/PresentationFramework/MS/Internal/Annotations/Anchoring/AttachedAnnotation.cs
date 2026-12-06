// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//     AttachedAnnotation represents an annotation which has been loaded for a
//     specific logical tree and has a runtime anchor in that tree.  The same 
//     annotation may be loaded in a different logical tree and get a different 
//     anchor - thereby creating a different AttachedAnnotation.
//    
//     Spec: Annotation Service Spec.doc
//

using System.Windows;
using System.Windows.Annotations;
using System.Windows.Annotations.Storage;

namespace MS.Internal.Annotations.Anchoring;

internal class AttachedAnnotation : IAttachedAnnotation
{
    // The specific anchor that has been resolved into the element tree


    // The Annotation that is being attached to the element tree

    // the locatormanager that created this attached annotation
    private readonly LocatorManager _locatorManager;

    // The part of the Avalon element tree that this attached annotation is anchored to

    // The level of attachment of the annotation to its attached anchor

    // cached anchor point - used if the selection processor returns Infinity
    private Point _cachedPoint;

    // The fully resolved anchor, if different from _attachedAnchor
    private object _fullyAttachedAnchor;

    // Parent object of the attached anchor.  This shouldn't change without
    // the anchor actually changing.

    // // The selectionprocessor capable of handling this _attachedanchor
    private SelectionProcessor _selectionProcessor;


    internal AttachedAnnotation(LocatorManager manager, Annotation annotation, AnnotationResource anchor,
        object attachedAnchor, AttachmentLevel attachmentLevel)
        : this(manager, annotation, anchor, attachedAnchor, attachmentLevel, null)
    {
    }

    internal AttachedAnnotation(LocatorManager manager, Annotation annotation, AnnotationResource anchor,
        object attachedAnchor, AttachmentLevel attachmentLevel, DependencyObject parent)
    {
        Debug.Assert(manager != null, "LocatorManager can not be null");
        Debug.Assert(annotation != null, "Annotation can not be null");
        Debug.Assert(anchor != null, "Anchor can not be null");
        Debug.Assert(attachedAnchor != null, "AttachedAnchor can not be null");

        Annotation = annotation;
        Anchor = anchor;
        _locatorManager = manager;
        Update(attachedAnchor, attachmentLevel, parent);
    }


    public bool IsAnchorEqual(object o)
    {
        //return _selectionProcessor.AnchorEquals(_attachedAnchor, o);
        return false;
    }


    public Annotation Annotation { get; }

    public AnnotationResource Anchor { get; }

    public object AttachedAnchor { get; private set; }

    public object ResolvedAnchor => FullyAttachedAnchor;

    public object FullyAttachedAnchor
    {
        get
        {
            if (AttachmentLevel == AttachmentLevel.Full)
                return AttachedAnchor;
            return _fullyAttachedAnchor;
        }
    }

    public AttachmentLevel AttachmentLevel { get; private set; }

    public DependencyObject Parent { get; private set; }

    public Point AnchorPoint
    {
        get
        {
            var pt = _selectionProcessor.GetAnchorPoint(AttachedAnchor);

            if (!double.IsInfinity(pt.X) && !double.IsInfinity(pt.Y)) _cachedPoint = pt;

            return _cachedPoint;
        }
    }

    public AnnotationStore Store => GetStore();


    internal void Update(object attachedAnchor, AttachmentLevel attachmentLevel, DependencyObject parent)
    {
        Debug.Assert(attachedAnchor != null, "AttachedAnchor can not be null");
        Debug.Assert(attachmentLevel is > AttachmentLevel.Unresolved and <= AttachmentLevel.Incomplete,
            "Undefined attachment level");

        AttachedAnchor = attachedAnchor;
        AttachmentLevel = attachmentLevel;
        _selectionProcessor = _locatorManager.GetSelectionProcessor(attachedAnchor.GetType());
        // Use optional parent if available
        if (parent != null)
            Parent = parent;
        else
            Parent = _selectionProcessor.GetParent(AttachedAnchor);
        Debug.Assert(_selectionProcessor != null, SR.Format(SR.NoProcessorForSelectionType, attachedAnchor.GetType()));
    }


    internal void SetFullyAttachedAnchor(object fullyAttachedAnchor)
    {
        Debug.Assert(AttachmentLevel != AttachmentLevel.Full,
            "Should only set fully resolved anchor if attachment level is not full.");

        _fullyAttachedAnchor = fullyAttachedAnchor;
    }


    private AnnotationStore GetStore()
    {
        // indirect via the parent element & DP
        if (Parent != null)
        {
            var service = AnnotationService.GetService(Parent);
            if (service != null)
                return service.Store;
        }

        return null;
    }
}