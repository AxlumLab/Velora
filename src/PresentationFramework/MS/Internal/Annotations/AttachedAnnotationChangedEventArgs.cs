// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      AttachedAnnotationChangedEventArgs Is the event argument class
//      for the AttachedAnnotationChanged event fired by the AnnotationService
//

namespace MS.Internal.Annotations;

internal enum AttachedAnnotationAction
{
    Loaded,

    Unloaded,

    AnchorModified,

    Added,

    Deleted
}

internal class AttachedAnnotationChangedEventArgs : EventArgs
{
    internal AttachedAnnotationChangedEventArgs(AttachedAnnotationAction action, IAttachedAnnotation attachedAnnotation,
        object previousAttachedAnchor, AttachmentLevel previousAttachmentLevel)
    {
        Invariant.Assert(attachedAnnotation != null);

        Action = action;
        AttachedAnnotation = attachedAnnotation;
        PreviousAttachedAnchor = previousAttachedAnchor;
        PreviousAttachmentLevel = previousAttachmentLevel;
    }


    public AttachedAnnotationAction Action { get; }

    public IAttachedAnnotation AttachedAnnotation { get; }

    public object PreviousAttachedAnchor { get; }


    public AttachmentLevel PreviousAttachmentLevel { get; }


    internal static AttachedAnnotationChangedEventArgs Added(IAttachedAnnotation attachedAnnotation)
    {
        Invariant.Assert(attachedAnnotation != null);

        return new AttachedAnnotationChangedEventArgs(AttachedAnnotationAction.Added, attachedAnnotation, null,
            AttachmentLevel.Unresolved);
    }

    internal static AttachedAnnotationChangedEventArgs Loaded(IAttachedAnnotation attachedAnnotation)
    {
        Invariant.Assert(attachedAnnotation != null);

        return new AttachedAnnotationChangedEventArgs(AttachedAnnotationAction.Loaded, attachedAnnotation, null,
            AttachmentLevel.Unresolved);
    }

    internal static AttachedAnnotationChangedEventArgs Deleted(IAttachedAnnotation attachedAnnotation)
    {
        Invariant.Assert(attachedAnnotation != null);

        return new AttachedAnnotationChangedEventArgs(AttachedAnnotationAction.Deleted, attachedAnnotation, null,
            AttachmentLevel.Unresolved);
    }

    internal static AttachedAnnotationChangedEventArgs Unloaded(IAttachedAnnotation attachedAnnotation)
    {
        Invariant.Assert(attachedAnnotation != null);

        return new AttachedAnnotationChangedEventArgs(AttachedAnnotationAction.Unloaded, attachedAnnotation, null,
            AttachmentLevel.Unresolved);
    }

    internal static AttachedAnnotationChangedEventArgs Modified(IAttachedAnnotation attachedAnnotation,
        object previousAttachedAnchor, AttachmentLevel previousAttachmentLevel)
    {
        Invariant.Assert(attachedAnnotation != null && previousAttachedAnchor != null);

        return new AttachedAnnotationChangedEventArgs(AttachedAnnotationAction.AnchorModified, attachedAnnotation,
            previousAttachedAnchor, previousAttachmentLevel);
    }
}

internal delegate void AttachedAnnotationChangedEventHandler(object sender, AttachedAnnotationChangedEventArgs e);