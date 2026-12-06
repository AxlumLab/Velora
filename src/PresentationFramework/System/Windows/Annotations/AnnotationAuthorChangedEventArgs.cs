// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//     AnnotationAuthorChangedEvents are fired by an Annotation when an author
//     it contains has been added, removed or modified in some way.  The
//     event includes the annotation, the author, and what action was
//     taken on the author
//
//     Spec: Simplifying Store Cache Model.doc
//

using System.ComponentModel;

namespace System.Windows.Annotations;

public delegate void AnnotationAuthorChangedEventHandler(object sender, AnnotationAuthorChangedEventArgs e);

public sealed class AnnotationAuthorChangedEventArgs : EventArgs
{
    public AnnotationAuthorChangedEventArgs(Annotation annotation, AnnotationAction action, object author)
    {
        // The author parameter can be null here - it is possible to add a null to
        // the list of authors and we must fire an event signalling a change in the collection.

        ArgumentNullException.ThrowIfNull(annotation);
        if (action is < AnnotationAction.Added or > AnnotationAction.Modified)
            throw new InvalidEnumArgumentException("action", (int)action, typeof(AnnotationAction));

        Annotation = annotation;
        Author = author;
        Action = action;
    }


    public Annotation Annotation { get; }

    public object Author { get; }

    public AnnotationAction Action { get; }
}