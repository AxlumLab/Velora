// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//     The AnnotationStore.StoreContentChanged event is generated when any
//     changes are made to an annotation in an AnnotationStore.  
//
//     File contains the StoreContentChangedEventArgs class, the 
//     AnnotationStoreEnum and the StoreContentChangedEventHandler delegate.
//     Spec: CAF%20Storage%20Spec.doc
//

namespace System.Windows.Annotations.Storage;

public delegate void StoreContentChangedEventHandler(object sender, StoreContentChangedEventArgs e);

public enum StoreContentAction
{
    Added,
    Deleted
}

public class StoreContentChangedEventArgs : EventArgs
{
    public StoreContentChangedEventArgs(StoreContentAction action, Annotation annotation)
    {
        ArgumentNullException.ThrowIfNull(annotation);

        Action = action;
        Annotation = annotation;
    }


    public Annotation Annotation { get; }

    public StoreContentAction Action { get; }
}