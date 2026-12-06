// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//     AnnotationResourceChangedEvents are fired by an Annotation when a 
//     AnnotationResource it contains has been added, removed or modified in 
//     some way.  The event includes the annotation, the AnnotationResource, 
//     and what action was taken on the resoure.
//
//     Spec: Simplifying Store Cache Model.doc
//

using System.ComponentModel;

namespace System.Windows.Annotations;

public delegate void AnnotationResourceChangedEventHandler(object sender, AnnotationResourceChangedEventArgs e);

public sealed class AnnotationResourceChangedEventArgs : EventArgs
{
    public AnnotationResourceChangedEventArgs(Annotation annotation, AnnotationAction action,
        AnnotationResource resource)
    {
        // The resource parameter can be null here - it is possible to add a null to
        // the list of resources and we must fire an event signalling a change in the collection.

        ArgumentNullException.ThrowIfNull(annotation);
        if (action is < AnnotationAction.Added or > AnnotationAction.Modified)
            throw new InvalidEnumArgumentException("action", (int)action, typeof(AnnotationAction));

        Annotation = annotation;
        Resource = resource;
        Action = action;
    }


    public Annotation Annotation { get; }

    public AnnotationResource Resource { get; }

    public AnnotationAction Action { get; }
}